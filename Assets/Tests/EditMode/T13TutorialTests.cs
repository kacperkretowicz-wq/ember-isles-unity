using System;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;

// EditMode cannot reference Assembly-CSharp. Garden types are reached through that assembly.
public class T13TutorialTests
{
    const double Now = 1_700_000_000_000d;
    const BindingFlags Stat = BindingFlags.Public | BindingFlags.Static;
    const BindingFlags Inst = BindingFlags.Public | BindingFlags.Instance;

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
    static object StatField(string type, string name) => T(type).GetField(name, Stat).GetValue(null);

    static object Plant(string species, bool planted, float growth, float moisture, bool gift)
    {
        var plant = Activator.CreateInstance(T("GardenPlantState"));
        Set(plant, "species", species);
        Set(plant, "planted", planted);
        Set(plant, "growth", growth);
        Set(plant, "moisture", moisture);
        Set(plant, "gift", gift);
        Set(plant, "plantedAtMs", 0d);
        return plant;
    }

    static object Six(bool planted = true)
    {
        var save = Activator.CreateInstance(T("UnityGardenSave"));
        Set(save, "coins", 120);
        var plants = Array.CreateInstance(T("GardenPlantState"), 6);
        for (int i = 0; i < 6; i++) plants.SetValue(Plant("daisy", planted, planted ? .5f : 0f, 40f, false), i);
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

    static object Reload(object save) => JsonUtility.FromJson(JsonUtility.ToJson(save), T("UnityGardenSave"));

    static object PlantAt(object save, int index) => ((Array)F(save, "plants")).GetValue(index);
    static object Tutorial(object save) => F(save, "tutorial");
    static string Step(object save) => (string)F(Tutorial(save), "step");

    static bool TryProgress(object save, out object progress)
    {
        object[] args = { save, Activator.CreateInstance(T("GardenTutorialProgress")) };
        bool ok = (bool)T("GardenTutorial").GetMethod("TryProgress", Stat).Invoke(null, args);
        progress = args[1];
        return ok;
    }

    static object Care(string id, string reason, int bed) =>
        Activator.CreateInstance(T("GardenCareCallback"), id, reason, bed, true, Now);

    static string HashFile(string path)
    {
        if (!File.Exists(path)) return "missing";
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }

    [Test]
    public void FourStagesAdvanceOnlyFromTheCurrentStepAndSurviveReload()
    {
        var save = Fresh();
        Assert.That(TryProgress(save, out var welcome), Is.True);
        Assert.That(F(welcome, "title"), Is.EqualTo("Posadź"));
        Assert.That(F(welcome, "label"), Is.EqualTo("Krok 1 z 4: Posadź"));
        Assert.That(S("GardenTutorial", "Advance", save, "water", Now), Is.False);
        Assert.That(Step(save), Is.EqualTo("welcome"));
        Assert.That(S("GardenTutorial", "Advance", save, "welcome", Now + 1), Is.True);
        Assert.That(Step(save), Is.EqualTo("plant"));
        Assert.That(S("GardenTutorial", "Advance", save, "welcome", Now + 2), Is.False);
        // „market” (otwórz plac targowy za 10 monet) to pierwszy krok etapu „Sprzedaj” (Kacper 16.10 23:40 pkt 7).
        string[] steps = { "plant", "water", "wait", "harvest", "market", "sell" };
        string[] titles = { "Posadź", "Podlej", "Zbierz", "Zbierz", "Sprzedaj", "Sprzedaj" };
        int[] numbers = { 1, 2, 3, 3, 4, 4 };
        for (int i = 0; i < steps.Length; i++)
        {
            Set(Tutorial(save), "step", steps[i]);
            Assert.That(TryProgress(save, out var progress), Is.True, steps[i]);
            Assert.That(F(progress, "title"), Is.EqualTo(titles[i]));
            Assert.That(F(progress, "number"), Is.EqualTo(numbers[i]));
            Assert.That(F(progress, "total"), Is.EqualTo(4));
            Assert.That(F(progress, "label"), Is.EqualTo("Krok " + numbers[i] + " z 4: " + titles[i]));
            Assert.That(Step(Reload(save)), Is.EqualTo(steps[i]));
            Assert.That(F(Reload(save), "tutorialProfile"), Is.EqualTo(StatField("GardenTutorial", "ProfileNew")));
        }
        string dir = Path.Combine(Path.GetTempPath(), "t13-edit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "tutorial.json");
        try
        {
            Set(Tutorial(save), "step", "water");
            Set(Tutorial(save), "idleDismissals", 1);
            var repo = Activator.CreateInstance(T("GardenSaveRepository"), file, null);
            repo.GetType().GetMethod("Write", Inst).Invoke(repo, new[] { save });
            var loaded = repo.GetType().GetMethod("Load", Inst).Invoke(repo, null);
            Assert.That(Step(loaded), Is.EqualTo("water"));
            Assert.That(F(Tutorial(loaded), "idleDismissals"), Is.EqualTo(1));
            Assert.That(F(loaded, "tutorialProfile"), Is.EqualTo(1));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Test]
    public void SkippingAHintLeavesWateringOpenAndStaysSkipped()
    {
        var save = Fresh();
        int coins = (int)F(save, "coins");
        S("GardenTutorial", "Skip", save, Now);
        Assert.That(S("GardenTutorial", "Active", save), Is.False);
        Assert.That(S("GardenTutorial", "AllowsActions", save), Is.True);
        Assert.That(F(Tutorial(save), "skipped"), Is.True);
        var plant = PlantAt(save, 0);
        Set(plant, "planted", true);
        Set(plant, "moisture", 40f);
        var watered = S("GardenActionCommit", "Accept", save, plant, Daisy(), Care("t13-skip-water", "water", 0));
        Assert.That(F(watered, "committed"), Is.True);
        Assert.That(Step(save), Is.EqualTo("done"));
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        var back = Reload(save);
        Assert.That(F(Tutorial(back), "skipped"), Is.True);
        Assert.That(Step(back), Is.EqualTo("done"));
        var legacy = Activator.CreateInstance(T("UnityGardenSave"));
        S("GardenTutorial", "Skip", legacy, Now);
        Assert.That(F(legacy, "tutorialProfile"), Is.EqualTo(0));
        Assert.That(F(legacy, "tutorial"), Is.Null);
    }

    [Test]
    public void GiftDaisyFinishesNearTwentyFiveSecondsAndANormalDaisyKeepsFifteenMinutes()
    {
        Assert.That(S("GardenCultivationRules", "GrowMinutes", 15d, false), Is.EqualTo(15d));
        Assert.That(S("GardenCultivationRules", "GrowMinutes", 15d, true), Is.EqualTo(StatField("GardenCultivationRules", "GiftGrowMinutes")));
        Assert.That(StatField("GardenCultivationRules", "GiftGrowMinutes"), Is.EqualTo(0.42d).Within(0.0001d));
        string catalog = File.ReadAllText(Path.Combine(Application.dataPath, "Data/GardenRulesSource.json"));
        int daisy = catalog.IndexOf("\"id\": \"daisy\"", StringComparison.Ordinal);
        Assert.That(daisy, Is.GreaterThanOrEqualTo(0));
        int grow = catalog.IndexOf("\"growMinutes\": 15", daisy, StringComparison.Ordinal);
        Assert.That(grow, Is.GreaterThan(daisy));
        Assert.That(grow, Is.LessThan(daisy + 400));
        var save = Six();
        Set(PlantAt(save, 0), "growth", 0f);
        Set(PlantAt(save, 0), "moisture", 50f);
        Set(PlantAt(save, 0), "gift", true);
        Set(PlantAt(save, 1), "growth", 0f);
        Set(PlantAt(save, 1), "moisture", 50f);
        Set(PlantAt(save, 1), "gift", false);
        S("GardenCultivationClock", "Ensure", save, Now);
        var clock = F(save, "clock");
        Set(clock, "lastSimAtMs", Now);
        Set(clock, "lastSeenAtMs", Now);
        var rules = DaisyRule();
        S("GardenCultivationClock", "Advance", save, rules, Now + 20_000d, null);
        Assert.That((float)F(PlantAt(save, 0), "growth"), Is.LessThan(1f));
        Assert.That((float)F(PlantAt(save, 1), "growth"), Is.LessThan(0.1f));
        S("GardenCultivationClock", "Advance", save, rules, Now + 25_000d, null);
        Assert.That((float)F(PlantAt(save, 0), "growth"), Is.LessThan(1f));
        S("GardenCultivationClock", "Advance", save, rules, Now + 30_000d, null);
        Assert.That((float)F(PlantAt(save, 0), "growth"), Is.EqualTo(1f));
        Assert.That((float)F(PlantAt(save, 1), "growth"), Is.LessThan(0.1f));
        Assert.That(F(PlantAt(save, 1), "gift"), Is.False);
    }

    [Test]
    public void GiftIsClaimedOnceAndHarvestRestoresTheFifteenMinuteDaisy()
    {
        var save = Fresh();
        Assert.That(F(PlantAt(save, 0), "planted"), Is.True);
        Assert.That(S("GardenTutorial", "NotePlotChosen", save, 0, Now), Is.True);
        Assert.That(S("GardenTutorial", "ClaimGiftPlant", save, 0), Is.True);
        Set(PlantAt(save, 0), "gift", true);
        var stored = Reload(save);
        Assert.That(F(Tutorial(stored), "giftUsed"), Is.True);
        Assert.That(F(PlantAt(stored, 0), "gift"), Is.True);
        Assert.That(S("GardenTutorial", "ClaimGiftPlant", stored, 0), Is.False);
        Set(PlantAt(stored, 0), "growth", 1f);
        Set(PlantAt(stored, 0), "planted", true);
        int coins = (int)F(stored, "coins");
        var harvested = S("GardenActionCommit", "Accept", stored, PlantAt(stored, 0), Daisy(), Care("t13-gift-harvest", "harvest", 0));
        Assert.That(F(harvested, "committed"), Is.True);
        Assert.That(F(PlantAt(stored, 0), "gift"), Is.False);
        Assert.That(F(Tutorial(stored), "giftUsed"), Is.True);
        Assert.That(F(stored, "coins"), Is.EqualTo(coins));
        Assert.That(S("GardenCultivationRules", "GrowMinutes", 15d, false), Is.EqualTo(15d));
        var emptied = Fresh();
        S("GardenTutorial", "PrepareEmptyStart", emptied, Now);
        Assert.That(F(PlantAt(emptied, 0), "planted"), Is.False);
        Assert.That(F(PlantAt(emptied, 0), "species"), Is.EqualTo("daisy"));
        Assert.That(F(PlantAt(emptied, 0), "gift"), Is.False);
        Assert.That(Step(emptied), Is.EqualTo("welcome"));
    }

    [Test]
    public void IdleHelpAppearsOnceAndStopsAfterTwoDismissals()
    {
        var save = Fresh();
        double start = (double)F(Tutorial(save), "stepAtMs");
        Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 19_000d), Is.False);
        Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 20_000d), Is.True);
        for (int i = 0; i < 40; i++) Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 60_000d), Is.True);
        Assert.That(F(Tutorial(save), "idleDismissals"), Is.EqualTo(0));
        Assert.That(F(Tutorial(save), "helpAsked"), Is.False);
        Assert.That(S("GardenTutorial", "DismissIdle", save, start + 60_000d), Is.True);
        Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 60_000d), Is.False);
        Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 80_000d), Is.True);
        Assert.That(S("GardenTutorial", "DismissIdle", save, start + 80_000d), Is.True);
        Assert.That(F(Tutorial(save), "idleDismissals"), Is.EqualTo(2));
        Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 180_000d), Is.False);
        Assert.That(S("GardenTutorial", "AskHelp", save), Is.True);
        Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 180_000d), Is.True);
        Assert.That(S("GardenTutorial", "AskHelp", save), Is.False);
        Assert.That(S("GardenTutorial", "DismissIdle", save, start + 180_000d), Is.True);
        Assert.That(F(Tutorial(save), "idleDismissals"), Is.EqualTo(2));
        Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 200_000d), Is.False);
        Assert.That(S("GardenTutorial", "AskHelp", save), Is.True);
        Assert.That(S("GardenTutorial", "IdleArrowVisible", save, start + 200_000d), Is.True);
        string before = JsonUtility.ToJson(Tutorial(save));
        Assert.That(S("GardenTutorial", "NotifyWater", save, (int)F(Tutorial(save), "giftPlot"), start), Is.False);
        Assert.That(JsonUtility.ToJson(Tutorial(save)), Is.EqualTo(before));
    }

    [Test]
    public void ExistingProfileStaysUntouchedAndBasiaDoesNotCompleteTheSale()
    {
        var old = JsonUtility.FromJson("{\"schema\":5,\"coins\":77}", T("UnityGardenSave"));
        Assert.That(F(old, "tutorialProfile"), Is.EqualTo(0));
        Assert.That(S("GardenTutorial", "IsNewProfile", old), Is.False);
        Assert.That(S("GardenTutorial", "MigrateLoaded", old, Now, DaisyRule()), Is.False);
        Assert.That(S("GardenTutorial", "Active", old), Is.False);
        Assert.That(S("GardenFirstDay", "Reveal", old, new DateTime(2026, 10, 16)), Is.False);
        var legacy = Fresh();
        Set(Tutorial(legacy), "step", "chicken");
        Assert.That(S("GardenTutorial", "MigrateLoaded", legacy, Now, DaisyRule()), Is.True);
        Assert.That(Step(legacy), Is.EqualTo("done"));
        var empty = Fresh();
        Set(Tutorial(empty), "step", "sell");
        Assert.That(S("GardenTutorial", "MigrateLoaded", empty, Now, DaisyRule()), Is.True);
        Assert.That(Step(empty), Is.EqualTo("done"));
        Assert.That(F(Tutorial(empty), "customerWaiting"), Is.False);
        var sale = Fresh();
        Set(Tutorial(sale), "step", "sell");
        T("GardenCropInventory").GetMethod("Ensure", Stat, null, new[] { T("UnityGardenSave") }, null).Invoke(null, new[] { sale });
        var stock = ((Array)F(sale, "stock")).GetValue(0);
        Assert.That(S("GardenCropInventory", "Add", stock, 4, "plain", null, Now), Is.True);
        int coins = (int)F(sale, "coins");
        string lots = JsonUtility.ToJson((Array)F(sale, "stock"));
        var rules = DaisyRule();
        Assert.That(S("GardenTutorial", "PrepareCustomer", sale, rules, Now), Is.True);
        Assert.That(S("GardenTutorial", "PrepareCustomer", sale, rules, Now + 1d), Is.False);
        var preview = S("GardenTutorial", "Preview", sale);
        Assert.That(F(preview, "ready"), Is.True);
        Assert.That(F(preview, "customerName"), Is.EqualTo("Basia zza płotu"));
        Assert.That(F(preview, "line"), Is.EqualTo(StatField("GardenTutorial", "CustomerLine")));
        Assert.That(F(preview, "count"), Is.EqualTo(1));
        Assert.That(F(preview, "unitCoins"), Is.EqualTo(2));
        Assert.That(F(preview, "totalCoins"), Is.EqualTo(2));
        Assert.That(F(sale, "coins"), Is.EqualTo(coins));
        Assert.That(Step(sale), Is.EqualTo("sell"));
        Assert.That(JsonUtility.ToJson((Array)F(sale, "stock")), Is.EqualTo(lots));
        Set(Tutorial(sale), "step", "wait");
        Set(Tutorial(sale), "customerWaiting", false);
        // Po zbiorze samouczek prosi o plac targowy (10 monet) — Basia czeka, dopóki plac nie jest otwarty.
        Assert.That(S("GardenTutorial", "NotifyHarvest", sale, (int)F(Tutorial(sale), "giftPlot"), Now, rules), Is.True);
        Assert.That(Step(sale), Is.EqualTo("market"));
        Assert.That(F(Tutorial(sale), "customerWaiting"), Is.False);
        Assert.That(S("GardenTutorial", "StepText", "market"), Is.EqualTo("Sąsiadka chce kupić Twój pierwszy plon. Otwórz plac targowy za 10 monet — dotknij tabliczki z kłódką."));
        Assert.That(S("GardenTutorial", "SettleMarket", sale, Now, rules), Is.False, "plac zamknięty, a na niego stać: krok czeka");
        Assert.That(S("GardenTutorial", "NotifyMarketOpened", sale, Now, rules), Is.False, "bez zakupu nic się nie zmienia");
        var bought = S("GardenMapUnlocks", "TryBuy", sale, "stragan", StatField("GardenMapBuild", "Today"), Now + 1d);
        Assert.That(F(bought, "ok"), Is.True);
        Assert.That(F(sale, "coins"), Is.EqualTo(coins - 10));
        Assert.That(S("GardenTutorial", "NotifyMarketOpened", sale, Now + 1d, rules), Is.True);
        Assert.That(Step(sale), Is.EqualTo("sell"));
        Assert.That(F(Tutorial(sale), "customerWaiting"), Is.True);
        // Gracza nie stać na plac (wydał monety na nasiona): samouczek nie utyka, Basia kupuje przy furtce, plac zostaje pierwszym celem.
        var poor = Fresh();
        Set(poor, "coins", 9);
        T("GardenCropInventory").GetMethod("Ensure", Stat, null, new[] { T("UnityGardenSave") }, null).Invoke(null, new[] { poor });
        Assert.That(S("GardenCropInventory", "Add", ((Array)F(poor, "stock")).GetValue(0), 1, "plain", null, Now), Is.True);
        Set(Tutorial(poor), "step", "harvest");
        Assert.That(S("GardenTutorial", "NotifyHarvest", poor, (int)F(Tutorial(poor), "giftPlot"), Now, rules), Is.True);
        // Krotka musi mieć te same typy co oczekiwana: NUnit w Unity porównuje krotki przez Equals, a (string, object, object) ≠ (string, bool, int).
        Assert.That((Step(poor), (bool)F(Tutorial(poor), "customerWaiting"), (int)F(poor, "coins")), Is.EqualTo(("sell", true, 9)));
        // Zapis zostawiony na kroku „market” z placem już otwartym przechodzi do sprzedaży po wczytaniu.
        var saved = Fresh();
        T("GardenCropInventory").GetMethod("Ensure", Stat, null, new[] { T("UnityGardenSave") }, null).Invoke(null, new[] { saved });
        Assert.That(S("GardenCropInventory", "Add", ((Array)F(saved, "stock")).GetValue(0), 1, "plain", null, Now), Is.True);
        Set(Tutorial(saved), "step", "market");
        Assert.That(F(S("GardenMapUnlocks", "TryBuy", saved, "stragan", StatField("GardenMapBuild", "Today"), Now), "ok"), Is.True);
        Assert.That(S("GardenTutorial", "MigrateLoaded", Reload(saved), Now, rules), Is.True);
        Assert.That(S("GardenTutorial", "CoinPhrase", 1), Is.EqualTo("1 moneta"));
        Assert.That(S("GardenTutorial", "CoinPhrase", 2), Is.EqualTo("2 monety"));
        Assert.That(S("GardenTutorial", "CoinPhrase", 5), Is.EqualTo("5 monet"));
        Assert.That(S("GardenTutorial", "CoinPhrase", 12), Is.EqualTo("12 monet"));
        Assert.That(S("GardenTutorial", "CoinPhrase", 22), Is.EqualTo("22 monety"));
        // 21, 31… biorą dopełniacz liczby mnogiej jak 5 („21 monet”); „21 moneta” było błędem odmiany (poprawione przy T14).
        Assert.That(S("GardenTutorial", "CoinPhrase", 21), Is.EqualTo("21 monet"));
        Assert.That(S("GardenTutorial", "CoinPhrase", 31), Is.EqualTo("31 monet"));
    }

    [Test]
    public void FirstDayParcelOpensOnceOnTheNextLocalMorning()
    {
        var playing = Fresh();
        Assert.That(S("GardenFirstDay", "Reveal", playing, new DateTime(2026, 10, 15, 8, 0, 0)), Is.False);
        Assert.That(F(S("GardenFirstDay", "Status", playing, new DateTime(2026, 10, 16)), "visible"), Is.False);
        S("GardenTutorial", "Skip", playing, Now);
        Assert.That(S("GardenFirstDay", "Reveal", playing, new DateTime(2026, 10, 15, 8, 0, 0)), Is.True);
        var sameEvening = S("GardenFirstDay", "Status", playing, new DateTime(2026, 10, 15, 23, 0, 0));
        Assert.That(F(sameEvening, "visible"), Is.True);
        Assert.That(F(sameEvening, "ready"), Is.False);
        Assert.That(S("GardenFirstDay", "CardBody", sameEvening), Does.Contain("16.10.2026"));
        var nextMorning = S("GardenFirstDay", "Status", playing, new DateTime(2026, 10, 16, 0, 30, 0));
        Assert.That(F(nextMorning, "ready"), Is.True);
        Assert.That(S("GardenFirstDay", "Open", playing, new DateTime(2026, 10, 16, 0, 30, 0)), Is.True);
        int seeds = DaisySeeds(playing);
        Assert.That(seeds, Is.EqualTo(3));
        Assert.That(S("GardenFirstDay", "Open", playing, new DateTime(2026, 10, 17)), Is.False);
        var reloaded = Reload(playing);
        Assert.That(S("GardenFirstDay", "Open", reloaded, new DateTime(2026, 10, 17)), Is.False);
        Assert.That(DaisySeeds(reloaded), Is.EqualTo(3));
        var leap = Fresh();
        Set(Tutorial(leap), "step", "done");
        Assert.That(S("GardenFirstDay", "Reveal", leap, new DateTime(2024, 2, 28, 10, 0, 0)), Is.True);
        Assert.That(F(S("GardenFirstDay", "Status", leap, new DateTime(2024, 2, 29, 1, 0, 0)), "ready"), Is.True);
        var year = Fresh();
        Set(Tutorial(year), "step", "done");
        S("GardenFirstDay", "Reveal", year, new DateTime(2026, 12, 31, 18, 0, 0));
        Assert.That(F(S("GardenFirstDay", "Status", year, new DateTime(2026, 12, 31, 23, 0, 0)), "ready"), Is.False);
        Assert.That(F(S("GardenFirstDay", "Status", year, new DateTime(2027, 1, 1, 0, 5, 0)), "ready"), Is.True);
        Assert.That(T("GardenFirstDay").GetProperty("CardTitle", Stat).GetValue(null), Is.EqualTo("Paczuszka od Pani Haliny"));
        var rolled = Fresh();
        Set(Tutorial(rolled), "step", "done");
        Set(Tutorial(rolled), "firstDayRevealed", "2026-10-16");
        Assert.That(F(S("GardenFirstDay", "Status", rolled, new DateTime(2026, 10, 15, 12, 0, 0)), "ready"), Is.False);
        Assert.That(S("GardenFirstDay", "Open", rolled, new DateTime(2026, 10, 15, 12, 0, 0)), Is.False);
        var invalid = Fresh();
        Set(Tutorial(invalid), "step", "done");
        Set(Tutorial(invalid), "firstDayRevealed", "2026-02-30");
        var status = S("GardenFirstDay", "Status", invalid, new DateTime(2026, 10, 16));
        Assert.That(F(status, "visible"), Is.False);
        Assert.That(F(Tutorial(invalid), "firstDayRevealed"), Is.EqualTo("2026-02-30"));
        Assert.That(S("GardenTutorial", "StepText", "done"), Is.EqualTo("Ogródek jest Twój! Sadź, podlewaj, zbieraj i sprzedawaj w swoim tempie."));
        Assert.That((string)S("GardenTutorial", "StepText", "done"), Does.Not.Contain("kurcz"));
        Assert.That((string)S("GardenTutorial", "StepText", "done"), Does.Not.Contain("ławk"));
    }

    static int DaisySeeds(object save)
    {
        int seeds = 0;
        foreach (var stock in (Array)F(save, "stock"))
            if ((string)F(stock, "species") == "daisy") seeds = (int)F(stock, "seeds");
        return seeds;
    }

    [Test]
    public void TutorialDoesNotSpawnAPlayerAndJustFinishedClosesAfterTwoMinutes()
    {
        Assert.That(StatField("GardenTutorial", "SpawnsPlayerAvatar"), Is.False);
        Assert.That(S("GardenTutorial", "AllowsActions", new object[] { null }), Is.True);
        var save = Fresh();
        Set(Tutorial(save), "step", "done");
        Set(Tutorial(save), "completedAtMs", Now);
        Assert.That(S("GardenTutorial", "JustFinished", Tutorial(save), Now + 119_000d), Is.True);
        Assert.That(S("GardenTutorial", "JustFinished", Tutorial(save), Now + 120_000d), Is.False);
        Assert.That(S("GardenTutorial", "JustFinished", Tutorial(save), Now - 1d), Is.False);
    }

    [Test]
    public void TutorialRepositoryWriteDoesNotTouchTheNormalProfile()
    {
        string profile = Path.Combine(Application.persistentDataPath, "moj-ogrodek-unity-prototype-v1.json");
        string before = HashFile(profile), beforeBak = HashFile(profile + ".bak"), beforeTmp = HashFile(profile + ".tmp");
        string dir = Path.Combine(Path.GetTempPath(), "t13-profile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var save = Fresh();
            Set(Tutorial(save), "step", "harvest");
            var repo = Activator.CreateInstance(T("GardenSaveRepository"), Path.Combine(dir, "isolated.json"), null);
            repo.GetType().GetMethod("Write", Inst).Invoke(repo, new[] { save });
            Assert.That(HashFile(profile), Is.EqualTo(before));
            Assert.That(HashFile(profile + ".bak"), Is.EqualTo(beforeBak));
            Assert.That(HashFile(profile + ".tmp"), Is.EqualTo(beforeTmp));
        }
        finally { Directory.Delete(dir, true); }
    }
}
