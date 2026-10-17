using System;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;

// EditMode reaches garden types through Assembly-CSharp. The normal profile is only hashed.
public class T14StallTests
{
    const double Now = 1_700_000_000_000d;
    const BindingFlags Stat = BindingFlags.Public | BindingFlags.Static;
    const BindingFlags Inst = BindingFlags.Public | BindingFlags.Instance;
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

    static object S(string type, string method, params object[] args)
    {
        var found = T(type).GetMethods(Stat).Where(item => item.Name == method && item.GetParameters().Length == args.Length).ToArray();
        if (found.Length != 1) throw new AssertionException(type + "." + method + " pasuje " + found.Length + " razy.");
        return found[0].Invoke(null, args);
    }

    static object F(object target, string name) => target.GetType().GetField(name, Inst | Stat).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Inst).SetValue(target, value);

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

    static object Plant(string species, bool planted, float growth, float moisture, bool gift)
    {
        var plant = Activator.CreateInstance(T("GardenPlantState"));
        Set(plant, "species", species);
        Set(plant, "planted", planted);
        Set(plant, "growth", growth);
        Set(plant, "moisture", moisture);
        Set(plant, "gift", gift);
        Set(plant, "plantedAtMs", 0d);
        Set(plant, "careTracked", false);
        Set(plant, "weak", false);
        return plant;
    }

    // Bieżący schemat zapisu (od odblokowań mapy: 6). Test sprawdza, że stragan go nie zmienia.
    static int CurrentSchema => (int)T("GardenCultivationClock").GetField("SaveSchema", BindingFlags.Public | BindingFlags.Static).GetValue(null);

    static object Six()
    {
        var save = Activator.CreateInstance(T("UnityGardenSave"));
        Set(save, "coins", 120);
        var plants = Array.CreateInstance(T("GardenPlantState"), 6);
        for (int i = 0; i < 6; i++) plants.SetValue(Plant("daisy", true, .5f, 40f, false), i);
        Set(save, "plants", plants);
        return save;
    }

    static object Daisy()
    {
        var rule = Activator.CreateInstance(T("PlantRule"));
        Set(rule, "id", "daisy");
        Set(rule, "name", "Stokrotka");
        Set(rule, "sun", "any");
        Set(rule, "family", "crop");
        Set(rule, "growMinutes", 15f);
        Set(rule, "dryRate", 6f);
        Set(rule, "moistureMin", 25f);
        Set(rule, "moistureMax", 75f);
        Set(rule, "seedPrice", 0);
        Set(rule, "productPrice", 2);
        Set(rule, "yieldMin", 1);
        Set(rule, "yieldMax", 2);
        Set(rule, "tolerance", 24f);
        Set(rule, "rarity", "common");
        return rule;
    }

    static Delegate DaisyRule()
    {
        var ruleType = T("PlantRule");
        var funcType = typeof(Func<,>).MakeGenericType(typeof(string), ruleType);
        var param = Expression.Parameter(typeof(string), "species");
        return Expression.Lambda(funcType, Expression.Constant(Daisy(), ruleType), param).Compile();
    }

    static object Fresh()
    {
        var save = Six();
        S("GardenTutorial", "BeginNewProfile", save, Now);
        return save;
    }

    static object Tutorial(object save) => F(save, "tutorial");
    static string Step(object save) => (string)F(Tutorial(save), "step");
    static object PlantAt(object save, int index) => ((Array)F(save, "plants")).GetValue(index);

    static object Care(string id, string reason, int bed) =>
        Activator.CreateInstance(T("GardenCareCallback"), id, reason, bed, true, Now);

    static void EnsureStock(object save) =>
        T("GardenCropInventory").GetMethod("Ensure", Stat, null, new[] { T("UnityGardenSave") }, null).Invoke(null, new[] { save });

    static object DaisyStock(object save)
    {
        EnsureStock(save);
        foreach (var stock in (Array)F(save, "stock"))
            if ((string)F(stock, "species") == "daisy") return stock;
        throw new AssertionException("Brak koszyka stokrotki.");
    }

    static void AssertQuietStall(object stall)
    {
        if (stall == null) return;
        Assert.That(F(stall, "pendingOperationId"), Is.Null.Or.Empty);
        Assert.That(F(stall, "pendingCount"), Is.EqualTo(0));
        Assert.That(F(stall, "pendingTutorial"), Is.False);
        var receipts = F(stall, "receipts");
        Assert.That(receipts == null || ((Array)receipts).Length == 0, Is.True);
    }

    static int LotCount(object save, string quality)
    {
        int count = 0;
        var stock = DaisyStock(save);
        foreach (var lot in (Array)F(stock, "lots"))
            if (lot != null && (string)F(lot, "quality") == quality) count += (int)F(lot, "count");
        return count;
    }

    static object Reload(object save)
    {
        string dir = Path.Combine(Path.GetTempPath(), "t14-edit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "stall.json");
        try
        {
            var repo = Activator.CreateInstance(T("GardenSaveRepository"), file, null);
            repo.GetType().GetMethod("Write", Inst).Invoke(repo, new[] { save });
            return repo.GetType().GetMethod("Load", Inst).Invoke(repo, null);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Test]
    public void CatalogPriceIsTheRuleAndTheBoardPricesStayOut()
    {
        Assert.That(T("GardenStall").GetField("SpawnsPlayerAvatar", Stat).GetValue(null), Is.False);
        Assert.That(T("GardenTutorial").GetField("SpawnsPlayerAvatar", Stat).GetValue(null), Is.False);
        Assert.That(S("GardenStall", "CatalogUnit", Daisy(), "plain"), Is.EqualTo(2));
        Assert.That(S("GardenStall", "CatalogUnit", Daisy(), "weak"), Is.EqualTo(1));
        Assert.That(S("GardenStall", "CatalogUnit", Daisy(), "fine"), Is.EqualTo(3));
        Assert.That(S("GardenStall", "CatalogUnit", Daisy(), "grand"), Is.EqualTo(3));
        var quote = S("GardenStall", "Quote", Daisy(), "plain", 1);
        Assert.That(F(quote, "ready"), Is.True);
        Assert.That(F(quote, "changed"), Is.False);
        Assert.That(F(quote, "coins"), Is.EqualTo(2));
        Assert.That(F(quote, "message").ToString(), Does.Not.Contain("150"));
        Assert.That(F(quote, "message").ToString(), Does.Not.Contain("300"));
        Assert.That(S("GardenStall", "PieceAccusative", 1), Is.EqualTo("1 sztukę"));
        Assert.That(S("GardenStall", "PieceAccusative", 2), Is.EqualTo("2 sztuki"));
        Assert.That(S("GardenStall", "PieceAccusative", 5), Is.EqualTo("5 sztuk"));
        Assert.That(S("GardenStall", "PieceAccusative", 12), Is.EqualTo("12 sztuk"));
        Assert.That(S("GardenStall", "PieceAccusative", 22), Is.EqualTo("22 sztuki"));
        var save = Six();
        int coins = (int)F(save, "coins");
        S("GardenCropInventory", "Add", DaisyStock(save), 4, "plain", null, Now);
        var opened = S("GardenStall", "OpenLot", save, Daisy(), "plain", null, 4);
        Assert.That(F(opened, "ready"), Is.True);
        Assert.That(F(opened, "coins"), Is.EqualTo(8));
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        Assert.That(F(save, "schema"), Is.EqualTo(CurrentSchema));
    }

    [Test]
    public void SelectedLotPaysOnceAndLeavesOtherLotsAndSeeds()
    {
        var save = Six();
        var stock = DaisyStock(save);
        S("GardenCropInventory", "Add", stock, 4, "plain", null, Now);
        S("GardenCropInventory", "Add", stock, 2, "fine", null, Now);
        Set(stock, "seeds", 4);
        int coins = (int)F(save, "coins");
        var opened = S("GardenStall", "OpenLot", save, Daisy(), "plain", null, 3);
        Assert.That(F(opened, "unit"), Is.EqualTo(2));
        Assert.That(F(opened, "coins"), Is.EqualTo(6));
        Assert.That((string)F(opened, "message"), Does.Contain("6 monet"));
        Assert.That((string)F(opened, "message"), Does.Not.Contain("150"));
        var blocked = S("GardenStall", "OpenLot", save, Daisy(), "fine", null, 1);
        Assert.That(F(blocked, "rejected"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        var paid = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now);
        Assert.That(F(paid, "committed"), Is.True);
        Assert.That(F(paid, "message"), Is.EqualTo("Sprzedano 3 sztuki za 6 monet."));
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 6));
        Assert.That(LotCount(save, "plain"), Is.EqualTo(1));
        Assert.That(LotCount(save, "fine"), Is.EqualTo(2));
        Assert.That(F(DaisyStock(save), "seeds"), Is.EqualTo(4));
        var again = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now + 1d);
        Assert.That(F(again, "committed"), Is.False);
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 6));
        var stall = F(save, "stall");
        var receipt = ((Array)F(stall, "receipts")).GetValue(0);
        Set(stall, "pendingOperationId", F(receipt, "operationId"));
        Set(stall, "pendingSpecies", "daisy");
        Set(stall, "pendingQuality", "plain");
        Set(stall, "pendingCount", 1);
        Set(stall, "pendingUnit", 2);
        var replay = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now + 2d);
        Assert.That(F(replay, "duplicate"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 6));
        Assert.That(LotCount(save, "plain"), Is.EqualTo(1));
        var reopened = S("GardenStall", "OpenLot", save, Daisy(), "plain", null, 1);
        Assert.That(F(reopened, "rejected"), Is.True);
        S("GardenStall", "CancelPending", save);
        S("GardenStall", "OpenLot", save, Daisy(), "plain", null, 1);
        Set(F(save, "stall"), "pendingUnit", 150);
        var tamper = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now + 3d);
        Assert.That(F(tamper, "rejected"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 6));
        Assert.That(LotCount(save, "plain"), Is.EqualTo(1));
        S("GardenStall", "CancelPending", save);
        S("GardenStall", "OpenLot", save, Daisy(), "plain", null, 1);
        var rest = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now + 4d);
        Assert.That(F(rest, "committed"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 8));
        Assert.That(LotCount(save, "plain"), Is.EqualTo(0));
        Assert.That(LotCount(save, "fine"), Is.EqualTo(2));
        Assert.That(F(DaisyStock(save), "seeds"), Is.EqualTo(4));
        Set(save, "coins", int.MaxValue - 1);
        S("GardenCropInventory", "Add", DaisyStock(save), 1, "plain", null, Now);
        var overflow = S("GardenStall", "OpenLot", save, Daisy(), "plain", null, 1);
        Assert.That(F(overflow, "rejected"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(int.MaxValue - 1));
        Assert.That(((Array)F(save, "plants")).Length, Is.EqualTo(6));
    }

    [Test]
    public void CancelAndACancelledAttemptDoNotSell()
    {
        var save = Six();
        S("GardenCropInventory", "Add", DaisyStock(save), 2, "plain", null, Now);
        int coins = (int)F(save, "coins");
        string lots = JsonUtility.ToJson((Array)F(save, "stock"));
        var opened = S("GardenStall", "OpenLot", save, Daisy(), "plain", null, 2);
        Assert.That(F(opened, "ready"), Is.True);
        var cancelled = S("GardenStall", "CancelPending", save);
        Assert.That(F(cancelled, "changed"), Is.True);
        Assert.That(F(cancelled, "committed"), Is.False);
        Assert.That((string)F(cancelled, "message"), Does.Contain("anulowana"));
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        Assert.That(JsonUtility.ToJson((Array)F(save, "stock")), Is.EqualTo(lots));
        var idle = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now);
        Assert.That(F(idle, "rejected"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        var stall = F(save, "stall");
        var receipt = ((Array)F(stall, "receipts")).GetValue(0);
        Assert.That(F(receipt, "outcome"), Is.EqualTo("cancelled"));
        Set(stall, "pendingOperationId", F(receipt, "operationId"));
        Set(stall, "pendingSpecies", "daisy");
        Set(stall, "pendingQuality", "plain");
        Set(stall, "pendingCount", 2);
        Set(stall, "pendingUnit", 2);
        var replay = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now);
        Assert.That(F(replay, "committed"), Is.False);
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        Assert.That(JsonUtility.ToJson((Array)F(save, "stock")), Is.EqualTo(lots));
        S("GardenStall", "CancelPending", save);
        S("GardenStall", "OpenLot", save, Daisy(), "plain", null, 1);
        var paid = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now + 5d);
        Assert.That(F(paid, "committed"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 2));
        Assert.That(LotCount(save, "plain"), Is.EqualTo(1));
        var second = S("GardenStall", "ConfirmPending", save, DaisyRule(), Now + 6d);
        Assert.That(F(second, "committed"), Is.False);
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 2));
    }

    [Test]
    public void PlantWaterHarvestSellReloadsToTheCoinAndTheQuestIsOnce()
    {
        var save = Fresh();
        Assert.That(((Array)F(save, "plants")).Length, Is.EqualTo(6));
        Assert.That(S("GardenTutorial", "NotePlotChosen", save, 0, Now), Is.True);
        Assert.That(Step(save), Is.EqualTo("plant"));
        Assert.That(S("GardenTutorial", "ClaimGiftPlant", save, 0), Is.True);
        Set(PlantAt(save, 0), "gift", true);
        Assert.That(S("GardenTutorial", "NotifyPlanted", save, 0, Now + 1d), Is.True);
        Assert.That(Step(save), Is.EqualTo("water"));
        int coins = (int)F(save, "coins");
        var watered = S("GardenActionCommit", "Accept", save, PlantAt(save, 0), Daisy(), Care("t14-water", "water", 0));
        Assert.That(F(watered, "committed"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        Assert.That(S("GardenTutorial", "NotifyWater", save, 0, Now + 2d), Is.True);
        Assert.That(Step(save), Is.EqualTo("wait"));
        Set(PlantAt(save, 0), "growth", 1f);
        Set(PlantAt(save, 0), "gift", true);
        Set(PlantAt(save, 0), "planted", true);
        Assert.That(S("GardenTutorial", "NotifyGiftReady", save, Now + 3d), Is.True);
        Assert.That(Step(save), Is.EqualTo("harvest"));
        var harvested = S("GardenActionCommit", "Accept", save, PlantAt(save, 0), Daisy(), Care("t14-harvest", "harvest", 0));
        Assert.That(F(harvested, "committed"), Is.True);
        Assert.That(F(harvested, "quality"), Is.EqualTo("plain"));
        int grown = (int)F(harvested, "itemDelta");
        Assert.That(grown, Is.GreaterThanOrEqualTo(1));
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        S("GardenCropInventory", "Add", DaisyStock(save), 2, "fine", null, Now);
        Set(DaisyStock(save), "seeds", 4);
        var rules = DaisyRule();
        Assert.That(S("GardenTutorial", "NotifyHarvest", save, 0, Now + 4d, rules), Is.True);
        // Przed sprzedażą Basi samouczek otwiera plac targowy za 10 monet (Kacper 16.10 22:39 i 23:40 pkt 7).
        Assert.That(Step(save), Is.EqualTo("market"));
        var today = T("GardenMapBuild").GetField("Today", Stat).GetValue(null);
        Assert.That(F(S("GardenMapUnlocks", "TryBuy", save, "stragan", today, Now + 4d), "ok"), Is.True);
        Assert.That(F(save, "coins"), Is.EqualTo(coins - 10), "plac targowy: 10 monet");
        Assert.That(S("GardenTutorial", "NotifyMarketOpened", save, Now + 4d, rules), Is.True);
        Assert.That(Step(save), Is.EqualTo("sell"));
        coins -= 10;
        var preview = S("GardenTutorial", "Preview", save);
        Assert.That(F(preview, "customerName"), Is.EqualTo("Basia zza płotu"));
        Assert.That(F(preview, "count"), Is.EqualTo(1));
        Assert.That(F(preview, "unitCoins"), Is.EqualTo(2));
        Assert.That(F(preview, "totalCoins"), Is.EqualTo(2));
        var prepared = S("GardenStall", "PrepareTutorialOffer", save, rules, Now + 5d);
        Assert.That(F(prepared, "ready"), Is.True);
        Assert.That(F(prepared, "changed"), Is.True);
        var same = S("GardenStall", "PrepareTutorialOffer", save, rules, Now + 6d);
        Assert.That(F(same, "changed"), Is.False);
        Assert.That(F(same, "operationId"), Is.EqualTo(F(prepared, "operationId")));
        var cancelled = S("GardenStall", "CancelPending", save);
        Assert.That(F(cancelled, "committed"), Is.False);
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        Assert.That(LotCount(save, "plain"), Is.EqualTo(grown));
        S("GardenStall", "PrepareTutorialOffer", save, rules, Now + 7d);
        var paid = S("GardenStall", "ConfirmPending", save, rules, Now + 8d);
        Assert.That(F(paid, "committed"), Is.True);
        Assert.That(F(paid, "message"), Is.EqualTo("Basia zza płotu kupiła 1 sztukę za 2 monety."));
        Assert.That((string)F(paid, "message"), Does.Not.Contain("150"));
        Assert.That((string)F(paid, "message"), Does.Not.Contain("300"));
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 2));
        Assert.That(Step(save), Is.EqualTo("done"));
        Assert.That(F(Tutorial(save), "saleClaimed"), Is.True);
        Assert.That(LotCount(save, "plain"), Is.EqualTo(grown - 1));
        Assert.That(LotCount(save, "fine"), Is.EqualTo(2));
        Assert.That(F(DaisyStock(save), "seeds"), Is.EqualTo(4));
        Assert.That(F(PlantAt(save, 1), "planted"), Is.True);
        var repeat = S("GardenStall", "ConfirmPending", save, rules, Now + 9d);
        Assert.That(F(repeat, "committed"), Is.False);
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 2));
        var loaded = Reload(save);
        Assert.That(F(loaded, "schema"), Is.EqualTo(CurrentSchema));
        Assert.That(F(loaded, "coins"), Is.EqualTo(coins + 2));
        Assert.That(Step(loaded), Is.EqualTo("done"));
        Assert.That(F(Tutorial(loaded), "saleClaimed"), Is.True);
        Assert.That(LotCount(loaded, "plain"), Is.EqualTo(grown - 1));
        Assert.That(LotCount(loaded, "fine"), Is.EqualTo(2));
        Assert.That(F(DaisyStock(loaded), "seeds"), Is.EqualTo(4));
        Assert.That(((Array)F(loaded, "plants")).Length, Is.EqualTo(6));
        Set(Tutorial(loaded), "step", "sell");
        Set(Tutorial(loaded), "customerWaiting", true);
        Set(Tutorial(loaded), "customerSpecies", "daisy");
        Set(Tutorial(loaded), "customerQuality", "plain");
        Set(Tutorial(loaded), "customerCount", 1);
        Set(Tutorial(loaded), "customerUnit", 2);
        var preparedAgain = S("GardenStall", "PrepareTutorialOffer", loaded, rules, Now + 10d);
        Assert.That(F(preparedAgain, "ready"), Is.False);
        Set(F(loaded, "stall"), "pendingOperationId", "stall-cheat");
        Set(F(loaded, "stall"), "pendingSpecies", "daisy");
        Set(F(loaded, "stall"), "pendingQuality", "plain");
        Set(F(loaded, "stall"), "pendingCount", 1);
        Set(F(loaded, "stall"), "pendingUnit", 2);
        Set(F(loaded, "stall"), "pendingTutorial", true);
        var cheated = S("GardenStall", "ConfirmPending", loaded, rules, Now + 11d);
        Assert.That(F(cheated, "committed"), Is.False);
        Assert.That((string)F(cheated, "message"), Does.Contain("już odebrana"));
        Assert.That(F(loaded, "coins"), Is.EqualTo(coins + 2));
        Assert.That(S("GardenTutorial", "MigrateLoaded", loaded, Now + 12d, rules), Is.True);
        Assert.That(Step(loaded), Is.EqualTo("done"));
        Assert.That(F(loaded, "coins"), Is.EqualTo(coins + 2));
    }

    [Test]
    public void OldSaveKeepsItsCoinsWhenTheStallFieldAppears()
    {
        var old = JsonUtility.FromJson("{\"schema\":5,\"coins\":41}", T("UnityGardenSave"));
        Assert.That(F(old, "tutorialProfile"), Is.EqualTo(0));
        Assert.That(F(old, "coins"), Is.EqualTo(41));
        Assert.That(F(old, "plants"), Is.Null);
        // JsonUtility materializes a missing serializable stall. It must not invent a sale.
        AssertQuietStall(F(old, "stall"));
        S("GardenStall", "Ensure", old);
        Assert.That(F(old, "stall"), Is.Not.Null);
        Assert.That(F(old, "coins"), Is.EqualTo(41));
        Assert.That(F(old, "plants"), Is.Null);
        Assert.That(((Array)F(F(old, "stall"), "receipts")).Length, Is.EqualTo(0));
        Assert.That(F(F(old, "stall"), "pendingOperationId"), Is.Null.Or.Empty);
        var claimed = Fresh();
        Set(claimed, "coins", 41);
        Set(Tutorial(claimed), "step", "sell");
        Set(Tutorial(claimed), "saleClaimed", true);
        Assert.That(S("GardenTutorial", "MigrateLoaded", claimed, Now, DaisyRule()), Is.True);
        Assert.That(Step(claimed), Is.EqualTo("done"));
        Assert.That(F(claimed, "coins"), Is.EqualTo(41));
        var round = Six();
        S("GardenCropInventory", "Add", DaisyStock(round), 3, "plain", null, Now);
        var loaded = Reload(round);
        Assert.That(F(loaded, "coins"), Is.EqualTo(120));
        Assert.That(LotCount(loaded, "plain"), Is.EqualTo(3));
        AssertQuietStall(F(loaded, "stall"));
        S("GardenStall", "Ensure", loaded);
        Assert.That(F(loaded, "coins"), Is.EqualTo(120));
        Assert.That(LotCount(loaded, "plain"), Is.EqualTo(3));
        Assert.That(((Array)F(loaded, "plants")).Length, Is.EqualTo(6));
    }
}
