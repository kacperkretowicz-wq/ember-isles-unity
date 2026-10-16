using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// EditMode reaches garden types through Assembly-CSharp. The normal profile is only hashed.
public class T15SaveSafetyTests
{
    const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags Stat = BindingFlags.Public | BindingFlags.Static;
    const string Secret = "purchaseToken-SECRET-9f3a";
    const string StallOperation = "stall-op-88421";
    string profileBefore, bakBefore, tmpBefore;

    static Type T(string name)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new AssertionException("Brak typu " + name);
    }

    static object F(object target, string name)
    {
        var field = target.GetType().GetField(name, Inst);
        if (field == null) throw new AssertionException("Brak pola " + name);
        return field.GetValue(target);
    }

    static void Set(object target, string name, object value)
    {
        var field = target.GetType().GetField(name, Inst);
        if (field == null) throw new AssertionException("Brak pola " + name);
        field.SetValue(target, value);
    }

    static object Call(object target, string method, params object[] args)
    {
        var found = target.GetType().GetMethod(method, Inst);
        if (found == null) throw new AssertionException("Brak metody " + method);
        try { return found.Invoke(target, args == null || args.Length == 0 ? null : args); }
        catch (TargetInvocationException error) { if (error.InnerException != null) throw error.InnerException; throw; }
    }

    static string ProfilePath => Path.Combine(Application.persistentDataPath, "moj-ogrodek-unity-prototype-v1.json");

    static string Hash(string path)
    {
        if (!File.Exists(path)) return "missing";
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }

    [SetUp]
    public void RememberProfile()
    {
        profileBefore = Hash(ProfilePath);
        bakBefore = Hash(ProfilePath + ".bak");
        tmpBefore = Hash(ProfilePath + ".tmp");
    }

    [TearDown]
    public void ProfileStaysUntouched()
    {
        Assert.That(Hash(ProfilePath), Is.EqualTo(profileBefore));
        Assert.That(Hash(ProfilePath + ".bak"), Is.EqualTo(bakBefore));
        Assert.That(Hash(ProfilePath + ".tmp"), Is.EqualTo(tmpBefore));
    }

    static object Plant(string species)
    {
        var plant = Activator.CreateInstance(T("GardenPlantState"));
        Set(plant, "species", species);
        Set(plant, "planted", true);
        Set(plant, "growth", 0.5f);
        Set(plant, "moisture", 40f);
        Set(plant, "plantedAtMs", 0d);
        return plant;
    }

    static object SaveWith(int coins, int plots, string lastSpecies = "daisy")
    {
        var save = Activator.CreateInstance(T("UnityGardenSave"));
        Set(save, "coins", coins);
        Set(save, "schema", 5);
        var plants = Array.CreateInstance(T("GardenPlantState"), plots);
        for (int i = 0; i < plots; i++) plants.SetValue(Plant(i == plots - 1 ? lastSpecies : "daisy"), i);
        Set(save, "plants", plants);
        // Od T13 zapis schema 5 musi mieć zainicjalizowaną progresję.
        var progression = Activator.CreateInstance(T("GardenProgressionState"));
        Set(progression, "initialized", true);
        Set(progression, "celebrated", 1);
        Set(save, "progression", progression);
        return save;
    }

    static object Repo(string file, Predicate<string> known = null)
    {
        var ctor = T("GardenSaveRepository").GetConstructor(new[] { typeof(string), typeof(Predicate<string>) });
        if (ctor == null) throw new AssertionException("Brak konstruktora zapisu.");
        return ctor.Invoke(new object[] { file, known });
    }

    static void Interrupt(object repo, string stage) =>
        repo.GetType().GetField("InterruptAfter", Stat | Inst).SetValue(repo, stage);

    static object Prop(object target, string name)
    {
        var property = target.GetType().GetProperty(name, Inst);
        if (property == null) throw new AssertionException("Brak właściwości " + name);
        return property.GetValue(target);
    }

    static int Coins(object save) => (int)F(save, "coins");
    static int Schema(object save) => (int)F(save, "schema");
    // Bieżący schemat (od odblokowań mapy: 6); „nowszy zapis” to zawsze bieżący + 1.
    static int CurrentSchema => (int)T("GardenCultivationClock").GetField("SaveSchema", Stat).GetValue(null);

    static object DaisyStock(object save)
    {
        foreach (var stock in (Array)F(save, "stock"))
            if (stock != null && (string)F(stock, "species") == "daisy") return stock;
        return null;
    }

    static string Partial(string file) => file + (string)T("GardenSaveRepository").GetField("PartialSuffix", Stat).GetValue(null);

    static byte[] Bytes(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

    static void ExpectUnreadable(string label) =>
        LogAssert.Expect(LogType.Warning, new Regex("^Nie można odczytać zapisu Unity \\(" + label + ", [A-Za-z]+\\)\\.$"));

    sealed class Folder : IDisposable
    {
        public readonly string Dir;
        public readonly string File;
        public Folder()
        {
            Dir = Path.Combine(Path.GetTempPath(), "t15-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Dir);
            File = Path.Combine(Dir, "garden.json");
        }
        public void Dispose() { if (Directory.Exists(Dir)) Directory.Delete(Dir, true); }
    }

    [Test]
    public void CommittedFileMatchesItsSha256AndRoundTripsCoins()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(42, 6));
            byte[] file = File.ReadAllBytes(folder.File);
            Assert.That(file.Length, Is.GreaterThan(65));
            Assert.That(file[64], Is.EqualTo((byte)'\n'));
            var body = new byte[file.Length - 65];
            Buffer.BlockCopy(file, 65, body, 0, body.Length);
            string expected;
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(body);
                var chars = new char[hash.Length * 2];
                const string alphabet = "0123456789abcdef";
                for (int i = 0; i < hash.Length; i++) { chars[i * 2] = alphabet[hash[i] >> 4]; chars[i * 2 + 1] = alphabet[hash[i] & 15]; }
                expected = new string(chars);
            }
            Assert.That(Encoding.ASCII.GetString(file, 0, 64), Is.EqualTo(expected));
            Assert.That(File.Exists(folder.File + ".tmp"), Is.False);
            Assert.That(File.Exists(Partial(folder.File)), Is.False);
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(42));
        }
    }

    [Test]
    public void SecondWriteKeepsThePreviousGoodBackup()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(3, 6));
            Call(repo, "Write", SaveWith(4, 6));
            Assert.That(File.Exists(folder.File + ".bak"), Is.True);
            Assert.That(File.Exists(folder.File + ".tmp"), Is.False);
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(4));
            Assert.That(Coins(Call(Repo(folder.File + ".bak"), "Load")), Is.EqualTo(3));
        }
    }

    [Test]
    public void KillBeforeTheFileKeepsTheCommittedProfile()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(4, 6));
            byte[] primary = Bytes(folder.File);
            Interrupt(repo, "snapshot");
            var error = Assert.Throws<IOException>(() => Call(repo, "Write", SaveWith(5, 6)));
            Assert.That(error.Message, Does.Contain("przed plikiem"));
            Assert.That(Bytes(folder.File), Is.EqualTo(primary));
            Assert.That(File.Exists(Partial(folder.File)), Is.False);
            Assert.That(File.Exists(folder.File + ".tmp"), Is.False);
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(4));
        }
    }

    [Test]
    public void KillDuringThePartialFileKeepsTheCommittedProfile()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(4, 6));
            byte[] primary = Bytes(folder.File), backup = Bytes(folder.File + ".bak");
            Interrupt(repo, "temporary");
            var error = Assert.Throws<IOException>(() => Call(repo, "Write", SaveWith(5, 6)));
            Assert.That(error.Message, Does.Contain("tymczasowym"));
            Assert.That(Bytes(folder.File), Is.EqualTo(primary));
            Assert.That(Bytes(folder.File + ".bak"), Is.EqualTo(backup));
            Assert.That(File.Exists(Partial(folder.File)), Is.True);
            Assert.That(new FileInfo(Partial(folder.File)).Length, Is.LessThan(16));
            Assert.That(File.Exists(folder.File + ".tmp"), Is.False);
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(4));
        }
    }

    [Test]
    public void KillAfterValidatedTemporaryKeepsTheCommittedProfile()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(4, 6));
            byte[] primary = Bytes(folder.File), backup = Bytes(folder.File + ".bak");
            Interrupt(repo, "validated");
            var error = Assert.Throws<IOException>(() => Call(repo, "Write", SaveWith(5, 6)));
            Assert.That(error.Message, Does.Contain("sprawdzeniu"));
            Assert.That(Bytes(folder.File), Is.EqualTo(primary));
            Assert.That(Bytes(folder.File + ".bak"), Is.EqualTo(backup));
            Assert.That(File.Exists(Partial(folder.File)), Is.False);
            Assert.That(File.Exists(folder.File + ".tmp"), Is.True);
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(4));
            Assert.That(Coins(Call(Repo(folder.File + ".tmp"), "Load")), Is.EqualTo(5));
        }
    }

    [Test]
    public void ValidatedTemporaryIsUsedWhenThePrimaryIsMissing()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Interrupt(repo, "validated");
            Assert.Throws<IOException>(() => Call(repo, "Write", SaveWith(6, 6)));
            Assert.That(File.Exists(folder.File), Is.False);
            Assert.That(File.Exists(folder.File + ".bak"), Is.False);
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(6));
        }
    }

    [Test]
    public void DiskFullLeavesTheCommittedProfile()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(3, 6));
            Call(repo, "Write", SaveWith(4, 6));
            byte[] primary = Bytes(folder.File), backup = Bytes(folder.File + ".bak");
            Interrupt(repo, "disk");
            var error = Assert.Throws<IOException>(() => Call(repo, "Write", SaveWith(5, 6)));
            Assert.That(error.Message, Does.Contain("Brak miejsca"));
            Assert.That(Bytes(folder.File), Is.EqualTo(primary));
            Assert.That(Bytes(folder.File + ".bak"), Is.EqualTo(backup));
            Assert.That(File.Exists(folder.File + ".tmp"), Is.False);
            Assert.That(File.Exists(Partial(folder.File)), Is.False);
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(4));
        }
    }

    [Test]
    public void HashMismatchRecoversTheGoodBackupWithoutOverwritingIt()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(3, 6));
            Call(repo, "Write", SaveWith(4, 6));
            byte[] backup = Bytes(folder.File + ".bak");
            byte[] broken = Bytes(folder.File);
            broken[broken.Length - 1] ^= 0x1;
            File.WriteAllBytes(folder.File, broken);
            ExpectUnreadable("główny");
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(3));
            Assert.That(Bytes(folder.File), Is.EqualTo(broken));
            Assert.That(Bytes(folder.File + ".bak"), Is.EqualTo(backup));
        }
    }

    [Test]
    public void CorruptPrimaryDoesNotReplaceTheGoodBackupOrLogTheSecret()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(3, 6));
            Call(repo, "Write", SaveWith(4, 6));
            byte[] backup = Bytes(folder.File + ".bak");
            File.WriteAllText(folder.File, Secret + " " + StallOperation + " coins-777");
            var logs = new List<string>();
            Application.LogCallback capture = (condition, stack, type) => logs.Add(condition + "\n" + stack);
            Application.logMessageReceived += capture;
            try
            {
                ExpectUnreadable("główny");
                var loaded = Call(repo, "Load");
                Assert.That(Coins(loaded), Is.EqualTo(3));
                Assert.That(Bytes(folder.File + ".bak"), Is.EqualTo(backup));
                Set(loaded, "coins", 9);
                Call(repo, "Write", loaded);
            }
            finally { Application.logMessageReceived -= capture; }
            string text = string.Join("\n", logs);
            Assert.That(text, Does.Not.Contain(Secret));
            Assert.That(text, Does.Not.Contain(StallOperation));
            Assert.That(text, Does.Not.Contain("coins-777"));
            Assert.That(Bytes(folder.File + ".bak"), Is.EqualTo(backup));
            Assert.That(Coins(Call(repo, "Load")), Is.EqualTo(9));
            Assert.That(File.ReadAllText(folder.File), Does.Not.Contain(Secret));
        }
    }

    [Test]
    public void InconsistentLotTotalIsNotPublished()
    {
        using (var folder = new Folder())
        {
            var save = SaveWith(11, 6);
            var stock = Activator.CreateInstance(T("GardenStock"));
            Set(stock, "species", "daisy");
            Set(stock, "inventory", 1);
            Set(stock, "seeds", 0);
            Set(stock, "lotsInitialized", true);
            var lot = Activator.CreateInstance(T("GardenCropLot"));
            Set(lot, "quality", "plain");
            Set(lot, "count", 1);
            var lots = Array.CreateInstance(T("GardenCropLot"), 1);
            lots.SetValue(lot, 0);
            Set(stock, "lots", lots);
            var stocks = Array.CreateInstance(T("GardenStock"), 1);
            stocks.SetValue(stock, 0);
            Set(save, "stock", stocks);
            var repo = Repo(folder.File);
            Call(repo, "Write", save);
            byte[] primary = Bytes(folder.File);
            Set(stock, "inventory", 999);
            Assert.Throws<FormatException>(() => Call(repo, "Write", save));
            Assert.That(Bytes(folder.File), Is.EqualTo(primary));
            var loaded = Call(repo, "Load");
            Assert.That((int)F(DaisyStock(loaded), "inventory"), Is.EqualTo(1));
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void LegacySchemaMigratesPerBedStockWithoutResettingCoins(int schema)
    {
        using (var folder = new Folder())
        {
            var save = SaveWith(55, 6);
            var plants = (Array)F(save, "plants");
            Set(plants.GetValue(0), "inventory", 4);
            Set(plants.GetValue(0), "seeds", 2);
            Set(plants.GetValue(1), "inventory", 3);
            Set(plants.GetValue(1), "seeds", 5);
            string json = JsonUtility.ToJson(save, true);
            json = Regex.Replace(json, "\"schema\"\\s*:\\s*5", "\"schema\": " + schema);
            File.WriteAllText(folder.File, json);
            byte[] before = Bytes(folder.File);
            var loaded = Call(Repo(folder.File), "Load");
            Assert.That(Bytes(folder.File), Is.EqualTo(before));
            Assert.That(Schema(loaded), Is.EqualTo(schema));
            Assert.That(Coins(loaded), Is.EqualTo(55));
            Assert.That((int)F(DaisyStock(loaded), "inventory"), Is.EqualTo(7));
            Assert.That((int)F(DaisyStock(loaded), "seeds"), Is.EqualTo(7));
            Assert.That((int)F(((Array)F(loaded, "plants")).GetValue(0), "inventory"), Is.EqualTo(0));
            var repo = Repo(folder.File);
            Call(repo, "Write", loaded);
            var again = Call(repo, "Load");
            Assert.That(Schema(again), Is.EqualTo(CurrentSchema));
            Assert.That(Coins(again), Is.EqualTo(55));
            Assert.That((int)F(DaisyStock(again), "inventory"), Is.EqualTo(7));
            Assert.That((int)F(DaisyStock(again), "seeds"), Is.EqualTo(7));
        }
    }

    [Test]
    public void OmittedSchemaIsTreatedAsVersionOne()
    {
        using (var folder = new Folder())
        {
            var save = SaveWith(55, 6);
            var plants = (Array)F(save, "plants");
            Set(plants.GetValue(0), "inventory", 4);
            Set(plants.GetValue(0), "seeds", 2);
            Set(plants.GetValue(1), "inventory", 3);
            Set(plants.GetValue(1), "seeds", 5);
            string json = Regex.Replace(JsonUtility.ToJson(save, true), "\"schema\"\\s*:\\s*5", "\"legacyMarker\": 1");
            Assert.That(json, Does.Not.Contain("\"schema\""));
            File.WriteAllText(folder.File, json);
            var loaded = Call(Repo(folder.File), "Load");
            Assert.That(Schema(loaded), Is.EqualTo(1));
            Assert.That(Coins(loaded), Is.EqualTo(55));
            Assert.That((int)F(DaisyStock(loaded), "inventory"), Is.EqualTo(7));
        }
    }

    [Test]
    public void SchemaFourGainsProgressionWithoutResettingCoins()
    {
        using (var folder = new Folder())
        {
            var save = SaveWith(18, 6);
            Set(save, "schema", 4);
            Set(save, "progression", null);
            var stock = Activator.CreateInstance(T("GardenStock"));
            Set(stock, "species", "daisy");
            Set(stock, "inventory", 2);
            Set(stock, "seeds", 1);
            var stocks = Array.CreateInstance(T("GardenStock"), 1);
            stocks.SetValue(stock, 0);
            Set(save, "stock", stocks);
            // Zapis schema 4 ma już kanoniczne partie (T14); JsonUtility zamienia null na [].
            T("GardenCropInventory").GetMethod("Ensure", Stat, null, new[] { T("UnityGardenSave") }, null).Invoke(null, new[] { save });
            File.WriteAllText(folder.File, JsonUtility.ToJson(save, true));
            byte[] before = Bytes(folder.File);
            var loaded = Call(Repo(folder.File), "Load");
            Assert.That(Bytes(folder.File), Is.EqualTo(before));
            Assert.That(Schema(loaded), Is.EqualTo(4));
            Assert.That(Coins(loaded), Is.EqualTo(18));
            Assert.That((int)F(DaisyStock(loaded), "inventory"), Is.EqualTo(2));
            var progression = F(loaded, "progression");
            Assert.That(progression, Is.Not.Null);
            Assert.That((int)F(progression, "celebrated"), Is.GreaterThanOrEqualTo(1));
            var repo = Repo(folder.File);
            Call(repo, "Write", loaded);
            var again = Call(repo, "Load");
            Assert.That(Schema(again), Is.EqualTo(CurrentSchema));
            Assert.That(Coins(again), Is.EqualTo(18));
            Assert.That((int)F(DaisyStock(again), "inventory"), Is.EqualTo(2));
        }
    }

    [Test]
    public void PlotsBeyondThePremiereCapStayInTheHoldingZone()
    {
        using (var folder = new Folder())
        {
            var save = SaveWith(41, 26, "rose");
            File.WriteAllText(folder.File, JsonUtility.ToJson(save, true));
            byte[] before = Bytes(folder.File);
            var repo = Repo(folder.File, id => id == "daisy");
            var loaded = Call(repo, "Load");
            Assert.That(Bytes(folder.File), Is.EqualTo(before));
            Assert.That(Coins(loaded), Is.EqualTo(41));
            Assert.That(((Array)F(loaded, "plants")).Length, Is.EqualTo(24));
            var zone = (Array)F(loaded, "preservedPlots");
            Assert.That(zone, Is.Not.Null);
            Assert.That(zone.Length, Is.EqualTo(2));
            Assert.That(F(zone.GetValue(1), "species"), Is.EqualTo("rose"));
            Call(repo, "Write", loaded);
            var again = Call(repo, "Load");
            Assert.That(Coins(again), Is.EqualTo(41));
            Assert.That(((Array)F(again, "preservedPlots")).Length, Is.EqualTo(2));
            Assert.That(F(((Array)F(again, "preservedPlots")).GetValue(1), "species"), Is.EqualTo("rose"));
            Assert.That(Encoding.ASCII.GetString(File.ReadAllBytes(folder.File), 0, 64), Does.Match("^[0-9a-f]{64}$"));
        }
    }

    [Test]
    public void OddPlotCountStillRejectsThePrimary()
    {
        using (var folder = new Folder())
        {
            File.WriteAllText(folder.File, JsonUtility.ToJson(SaveWith(7, 7), true));
            byte[] before = Bytes(folder.File);
            ExpectUnreadable("główny");
            Assert.That(Call(Repo(folder.File), "Load"), Is.Null);
            Assert.That(Bytes(folder.File), Is.EqualTo(before));
        }
    }

    [Test]
    public void FutureSchemaThrowsAndLeavesBothFiles()
    {
        using (var folder = new Folder())
        {
            var repo = Repo(folder.File);
            Call(repo, "Write", SaveWith(4, 6));
            Call(repo, "Write", SaveWith(5, 6));
            File.WriteAllText(folder.File, "{\"schema\":" + (CurrentSchema + 1) + ",\"coins\":5}");
            byte[] primary = Bytes(folder.File), backup = Bytes(folder.File + ".bak");
            var error = Assert.Throws<NotSupportedException>(() => Call(repo, "Load"));
            Assert.That(error.Message, Does.Contain("nowszej wersji"));
            Assert.Throws<NotSupportedException>(() => Call(repo, "Write", SaveWith(8, 6)));
            Assert.That(Bytes(folder.File), Is.EqualTo(primary));
            Assert.That(Bytes(folder.File + ".bak"), Is.EqualTo(backup));
        }
    }

    [Test]
    public void ReloadKeepsCycleOperationAndClaimedSaleWithoutLoggingThem()
    {
        using (var folder = new Folder())
        {
            var save = SaveWith(122, 6);
            var plants = (Array)F(save, "plants");
            Set(plants.GetValue(0), "cycleId", 7L);
            Set(plants.GetValue(0), "careTracked", true);
            Set(plants.GetValue(0), "plantedAtMs", 10d);
            var action = Activator.CreateInstance(T("GardenAcceptedAction"));
            Set(action, "operationId", "care-7");
            Set(action, "sourceCycleId", 7L);
            Set(action, "reason", "harvest");
            Set(action, "committed", true);
            Set(action, "presentation", "finished");
            var actions = Array.CreateInstance(T("GardenAcceptedAction"), 1);
            actions.SetValue(action, 0);
            Set(save, "acceptedActions", actions);
            var receipt = Activator.CreateInstance(T("GardenStallReceipt"));
            Set(receipt, "operationId", StallOperation);
            Set(receipt, "outcome", "committed");
            Set(receipt, "coins", 2);
            Set(receipt, "count", 1);
            Set(receipt, "species", "daisy");
            Set(receipt, "quality", "plain");
            var receipts = Array.CreateInstance(T("GardenStallReceipt"), 1);
            receipts.SetValue(receipt, 0);
            var stall = Activator.CreateInstance(T("GardenStallSave"));
            Set(stall, "receipts", receipts);
            Set(stall, "nextOperation", 2);
            Set(save, "stall", stall);
            var tutorial = Activator.CreateInstance(T("GardenTutorialSave"));
            Set(tutorial, "saleClaimed", true);
            Set(save, "tutorial", tutorial);
            var repo = Repo(folder.File);
            var logs = new List<string>();
            Application.LogCallback capture = (condition, stack, type) => logs.Add(condition + "\n" + stack);
            Application.logMessageReceived += capture;
            object loaded;
            try
            {
                Call(repo, "Write", save);
                loaded = Call(repo, "Load");
            }
            finally { Application.logMessageReceived -= capture; }
            Assert.That(string.Join("\n", logs), Does.Not.Contain(StallOperation));
            Assert.That(Coins(loaded), Is.EqualTo(122));
            Assert.That(F(((Array)F(loaded, "plants")).GetValue(0), "cycleId"), Is.EqualTo(7L));
            Assert.That(F(((Array)F(loaded, "acceptedActions")).GetValue(0), "operationId"), Is.EqualTo("care-7"));
            Assert.That(F(((Array)F(F(loaded, "stall"), "receipts")).GetValue(0), "operationId"), Is.EqualTo(StallOperation));
            Assert.That(F(F(loaded, "tutorial"), "saleClaimed"), Is.True);
        }
    }

    [Test]
    public void PauseAndFocusLossSaveOneRevision()
    {
        var gate = Activator.CreateInstance(T("GardenBackgroundGate"));
        Assert.That(Call(gate, "NotePause", true), Is.True);
        Assert.That(Prop(gate, "Suspended"), Is.True);
        Assert.That(Call(gate, "NoteFocus", false), Is.False);
        Assert.That(Call(gate, "NotePause", true), Is.False);
        Assert.That(Prop(gate, "Suspended"), Is.True);
        Assert.That(Call(gate, "NoteFocus", true), Is.False);
        Assert.That(Call(gate, "NotePause", false), Is.True);
        Assert.That(Prop(gate, "Suspended"), Is.False);
    }

    [Test]
    public void FocusReturnWhilePausedDoesNotResume()
    {
        var gate = Activator.CreateInstance(T("GardenBackgroundGate"));
        Assert.That(Call(gate, "NoteFocus", false), Is.True);
        Assert.That(Call(gate, "NotePause", true), Is.False);
        Assert.That(Call(gate, "NoteFocus", true), Is.False);
        Assert.That(Prop(gate, "Suspended"), Is.True);
        Assert.That(Call(gate, "NotePause", false), Is.True);
        Assert.That(Prop(gate, "Suspended"), Is.False);
        Assert.That(Call(gate, "NotePause", false), Is.False);
    }

    [Test]
    public void PauseDoesNotReplayGrowthAndEditorFocusDoesNotSaveAgain()
    {
        using (var folder = new Folder())
        {
            var go = new GameObject("t15-pauza");
            go.SetActive(false);
            var garden = (Behaviour)go.AddComponent(T("NativeGarden"));
            try
            {
                const double sim = 1700000000000d;
                var save = SaveWith(15, 6);
                Set(((Array)F(save, "plants")).GetValue(0), "growth", 0.25f);
                var clock = Activator.CreateInstance(T("GardenClockState"));
                Set(clock, "lastSimAtMs", sim);
                Set(clock, "lastSeenAtMs", sim);
                Set(save, "clock", clock);
                Set(garden, "state", save);
                Set(garden, "saveRepository", Repo(folder.File));
                Call(garden, "OnApplicationPause", true);
                Call(garden, "OnApplicationFocus", false);
                Call(garden, "OnApplicationPause", true);
                Assert.That(F(garden, "interruptionSaves"), Is.EqualTo(1));
                Assert.That(F(((Array)F(save, "plants")).GetValue(0), "growth"), Is.EqualTo(0.25f));
                Assert.That(F(F(save, "clock"), "lastSimAtMs"), Is.EqualTo(sim));
                Assert.That((double)F(F(save, "clock"), "lastSeenAtMs"), Is.GreaterThan(sim));
                var loaded = Call(Repo(folder.File), "Load");
                Assert.That(F(((Array)F(loaded, "plants")).GetValue(0), "growth"), Is.EqualTo(0.25f));
                Assert.That(F(F(loaded, "clock"), "lastSimAtMs"), Is.EqualTo(sim));
                byte[] afterPause = Bytes(folder.File);
                Call(garden, "OnApplicationFocus", false);
                Assert.That(Bytes(folder.File), Is.EqualTo(afterPause));
                Assert.That(F(garden, "interruptionSaves"), Is.EqualTo(1));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }

    [Test]
    public void NewerSaveBlocksResetAndPause()
    {
        using (var folder = new Folder())
        {
            File.WriteAllText(folder.File, "{\"schema\":" + (CurrentSchema + 1) + ",\"coins\":99}");
            byte[] before = Bytes(folder.File);
            var go = new GameObject("t15-nowszy");
            go.SetActive(false);
            var garden = (Behaviour)go.AddComponent(T("NativeGarden"));
            try
            {
                var save = SaveWith(1, 6);
                Set(garden, "state", save);
                Set(garden, "saveRepository", Repo(folder.File));
                object[] args = { null };
                var method = garden.GetType().GetMethod("RestoreLoadedProfile", Inst);
                bool restored = (bool)method.Invoke(garden, args);
                Assert.That(restored, Is.False);
                Assert.That(Prop(garden, "BlockedByNewerSave"), Is.True);
                Assert.That(garden.enabled, Is.False);
                Assert.That((string)garden.GetType().GetProperty("LastStatus").GetValue(garden), Does.Contain("nie został skasowany"));
                Assert.That(Coins(F(garden, "state")), Is.EqualTo(1));
                Assert.That(Bytes(folder.File), Is.EqualTo(before));
                Call(garden, "OnApplicationPause", true);
                Assert.That(F(garden, "interruptionSaves"), Is.EqualTo(0));
                Assert.That(Bytes(folder.File), Is.EqualTo(before));
                Assert.That(File.Exists(folder.File + ".bak"), Is.False);
                Assert.That(File.Exists(folder.File + ".tmp"), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
