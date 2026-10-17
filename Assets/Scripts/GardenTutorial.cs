using System;

/// <summary>
/// Four visible stages from onboarding.js: plant, water, harvest, sell.
/// The one-time daisy gift uses GardenCultivationRules.GiftGrowMinutes (about 25 s).
/// A normal daisy keeps the catalog 15 minutes. GardenStall confirms the sale.
/// Etap „Sprzedaj” zaczyna się od kroku „market”: odblokuj plac targowy (GardenMapUnlocks.StallId, 10 monet), potem sprzedaż Basi
/// (Kacper 16.10 22:39 i 23:40 pkt 7). Gdy plac już jest albo gracza na niego nie stać, krok przechodzi sam do sprzedaży.
/// This type does not spawn a player character.
/// </summary>
[Serializable]
public sealed class GardenTutorialSave
{
    public string step = "welcome";
    public int welcomeLine;
    public bool skipped;
    public double completedAtMs;
    public int giftPlot;
    public bool giftUsed;
    public double stepAtMs;
    public int idleDismissals;
    public bool helpAsked;
    public bool customerWaiting;
    public bool saleClaimed;
    public string customerSpecies;
    public string customerQuality;
    public string customerColor;
    public int customerCount;
    public int customerUnit;
    public string firstDayRevealed;
    public string firstDayOpened;
}

public readonly struct GardenTutorialProgress
{
    public readonly int index, number, total;
    public readonly string step, stageId, title, label, hint;
    public GardenTutorialProgress(int index, int number, int total, string step, string stageId, string title, string label, string hint)
    {
        this.index = index; this.number = number; this.total = total; this.step = step;
        this.stageId = stageId; this.title = title; this.label = label; this.hint = hint;
    }
}

public readonly struct GardenSalePreview
{
    public readonly bool ready;
    public readonly string customerName, line, species, quality;
    public readonly int count, unitCoins, totalCoins;
    public readonly string unavailable;
    public GardenSalePreview(bool ready, string customerName, string line, string species, string quality, int count, int unitCoins, int totalCoins, string unavailable)
    {
        this.ready = ready; this.customerName = customerName; this.line = line; this.species = species; this.quality = quality;
        this.count = count; this.unitCoins = unitCoins; this.totalCoins = totalCoins; this.unavailable = unavailable;
    }
}

public static class GardenTutorial
{
    public const int ProfileNew = 1;
    public const double IdleSeconds = 20;
    public const int IdleDismissLimit = 2;
    public const string GiftSpecies = "daisy";
    public const string CustomerWho = "basia";
    public const string CustomerName = "Basia zza płotu";
    public const string CustomerLine = "Pierwszy kwiatek z nowego ogródka? Biorę z radością!";
    // The garden is played by touch. No girl avatar is part of this tutorial.
    public const bool SpawnsPlayerAvatar = false;

    public static readonly string[] LegacySteps = { "choose", "chicken", "feed", "pet", "bench" };
    public static readonly string[] WelcomeLines =
    {
        "Dzień dobry! Jestem Pani Halina, Twoja sąsiadka. Ty jesteś nową ogrodniczką w Słonecznej Przystani. Ten kawałek ziemi jest Twój!",
        "Sadź, pielęgnuj i sprzedawaj kwiaty. Rozwijaj ogród, zbieraj Mądrość i zostań mistrzynią ogrodnictwa. Zaczniemy razem, krok po kroku."
    };

    static readonly string[] StageIds = { "plant", "water", "harvest", "sell" };
    static readonly string[] StageTitles = { "Posadź", "Podlej", "Zbierz", "Sprzedaj" };
    static readonly string[][] StageSteps =
    {
        new[] { "welcome", "plant" },
        new[] { "water" },
        new[] { "wait", "harvest" },
        new[] { "market", "sell" }
    };

    public static bool IsLegacy(string step)
    {
        if (string.IsNullOrEmpty(step)) return false;
        for (int i = 0; i < LegacySteps.Length; i++) if (LegacySteps[i] == step) return true;
        return false;
    }

    public static bool IsNewProfile(UnityGardenSave save) =>
        save != null && save.tutorialProfile == ProfileNew && save.tutorial != null;

    public static bool Done(UnityGardenSave save)
    {
        if (!IsNewProfile(save)) return save == null || save.tutorialProfile != ProfileNew;
        string step = save.tutorial.step;
        return string.IsNullOrEmpty(step) || step == "done" || IsLegacy(step);
    }

    public static bool Active(UnityGardenSave save) => IsNewProfile(save) && !Done(save);

    // Skipping a hint never locks planting, watering, harvest or looking around.
    public static bool AllowsActions(UnityGardenSave save) => true;

    public static string StepText(string step) => step switch
    {
        "welcome" => "To Twój ogródek. Posadźmy pierwszy kwiat — dotknij podświetlonej rabatki.",
        "plant" => "Wybierz sadzonkę prezentową i dotknij „Posadź”.",
        "water" => "Sadzonka jest sucha. Dotknij „Podlej”.",
        "wait" => "Rośnie! Ta pierwsza sadzonka to prezent — zakwitnie za chwilę. Zwykłe rośliny potrzebują więcej czasu.",
        "harvest" => "Zakwitła. Dotknij rabatki i wybierz „Zbierz”.",
        "market" => "Sąsiadka chce kupić Twój pierwszy plon. Otwórz plac targowy za " + CoinAccusative(GardenMapUnlocks.StallCoins) + " — dotknij tabliczki z kłódką.",
        "sell" => "Przy furtce czeka sąsiadka. Dotknij „Stragan” i sprzedaj jej plon za monety.",
        "done" => "Ogródek jest Twój! Sadź, podlewaj, zbieraj i sprzedawaj w swoim tempie.",
        _ => ""
    };

    public static bool JustFinished(GardenTutorialSave tutorial, double nowMs)
    {
        if (tutorial == null || tutorial.completedAtMs <= 0 || !Finite(nowMs)) return false;
        double age = nowMs - tutorial.completedAtMs;
        return age >= 0 && age < 2 * 60 * 1000;
    }

    public static string CoinPhrase(int value)
    {
        int n = Math.Abs(value);
        int mod10 = n % 10, mod100 = n % 100;
        // Polska odmiana: tylko 1 → „moneta”; 2–4 (bez 12–14) → „monety”; reszta, także 21, 31… → „monet”.
        string word = n == 1 ? "moneta" : mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14) ? "monety" : "monet";
        return value.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + word;
    }

    /// <summary>Po „za” (biernik): „za 1 monetę”, poza tym jak CoinPhrase („za 2 monety”, „za 21 monet”).</summary>
    public static string CoinAccusative(int value) =>
        Math.Abs(value) == 1 ? value.ToString(System.Globalization.CultureInfo.InvariantCulture) + " monetę" : CoinPhrase(value);

    public static int FindGiftPlot(UnityGardenSave save)
    {
        if (save?.plants == null) return 0;
        for (int i = 0; i < save.plants.Length; i++)
            if (save.plants[i] != null && save.plants[i].species == GiftSpecies) return i;
        return 0;
    }

    // A missing save is a new profile. An existing file keeps tutorialProfile at 0 and is not restarted.
    public static void BeginNewProfile(UnityGardenSave save, double nowMs)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        if (!Finite(nowMs)) throw new ArgumentOutOfRangeException(nameof(nowMs));
        save.tutorialProfile = ProfileNew;
        save.tutorial = new GardenTutorialSave
        {
            step = "welcome",
            giftPlot = FindGiftPlot(save),
            stepAtMs = nowMs
        };
    }

    // Empties crops so the four stages can be played. The authored scene objects stay in the scene file.
    // ResetState does not call this: the prototype still shows its six planted beds for earlier cards.
    public static void PrepareEmptyStart(UnityGardenSave save, double nowMs)
    {
        BeginNewProfile(save, nowMs);
        if (save.plants == null) return;
        int plot = Math.Max(0, Math.Min(save.tutorial.giftPlot, save.plants.Length - 1));
        for (int i = 0; i < save.plants.Length; i++)
        {
            var plant = save.plants[i];
            if (plant == null) continue;
            plant.planted = false;
            plant.growth = 0;
            plant.gift = false;
            plant.moisture = (float)GardenCultivationRules.DefaultPlantMoisture;
            if (i == plot) plant.species = GiftSpecies;
        }
        save.tutorial.giftPlot = plot;
        save.tutorial.giftUsed = false;
        save.tutorial.step = "welcome";
        save.tutorial.stepAtMs = nowMs;
    }

    public static bool MigrateLoaded(UnityGardenSave save, double nowMs, Func<string, PlantRule> ruleFor)
    {
        if (!IsNewProfile(save)) return false;
        var tutorial = save.tutorial;
        if (IsLegacy(tutorial.step))
        {
            tutorial.step = "done";
            if (tutorial.completedAtMs <= 0) tutorial.completedAtMs = nowMs;
            return true;
        }
        if (tutorial.step == "market") return SettleMarket(save, nowMs, ruleFor);
        if (tutorial.step != "sell") return false;
        if (tutorial.saleClaimed)
        {
            tutorial.step = "done";
            if (tutorial.completedAtMs <= 0) tutorial.completedAtMs = nowMs;
            tutorial.customerWaiting = false;
            return true;
        }
        if (!HasCrop(save))
        {
            tutorial.step = "done";
            tutorial.completedAtMs = nowMs;
            tutorial.customerWaiting = false;
            return true;
        }
        if (tutorial.customerWaiting) return false;
        return PrepareCustomer(save, ruleFor, nowMs);
    }

    public static bool Advance(UnityGardenSave save, string fromStep, double nowMs)
    {
        if (!Active(save) || string.IsNullOrEmpty(fromStep) || save.tutorial.step != fromStep || IsLegacy(fromStep)) return false;
        if (Next(fromStep) == null) return false;
        save.tutorial.step = Next(fromStep);
        save.tutorial.stepAtMs = nowMs;
        save.tutorial.helpAsked = false;
        save.tutorial.completedAtMs = save.tutorial.step == "done" ? nowMs : 0;
        return true;
    }

    public static void Skip(UnityGardenSave save, double nowMs)
    {
        if (!IsNewProfile(save)) return;
        save.tutorial.step = "done";
        save.tutorial.skipped = true;
        save.tutorial.helpAsked = false;
        save.tutorial.completedAtMs = nowMs;
        save.tutorial.stepAtMs = nowMs;
    }

    public static bool TryProgress(UnityGardenSave save, out GardenTutorialProgress progress)
    {
        progress = default;
        if (!Active(save)) return false;
        string step = save.tutorial.step;
        for (int i = 0; i < StageSteps.Length; i++)
        {
            for (int s = 0; s < StageSteps[i].Length; s++)
            {
                if (StageSteps[i][s] != step) continue;
                string label = "Krok " + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " z " + StageSteps.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + StageTitles[i];
                progress = new GardenTutorialProgress(i, i + 1, StageSteps.Length, step, StageIds[i], StageTitles[i], label, StepText(step));
                return true;
            }
        }
        return false;
    }

    public static bool NotePlotChosen(UnityGardenSave save, int bed, double nowMs) =>
        Active(save) && bed == save.tutorial.giftPlot && Advance(save, "welcome", nowMs);

    public static bool ClaimGiftPlant(UnityGardenSave save, int bed)
    {
        if (!Active(save) || save.plants == null || bed < 0 || bed >= save.plants.Length) return false;
        var tutorial = save.tutorial;
        var plant = save.plants[bed];
        if (tutorial.giftUsed || tutorial.skipped || plant == null) return false;
        if (bed != tutorial.giftPlot || plant.species != GiftSpecies) return false;
        if (tutorial.step != "plant" && tutorial.step != "welcome") return false;
        tutorial.giftUsed = true;
        return true;
    }

    public static bool NotifyPlanted(UnityGardenSave save, int bed, double nowMs) =>
        Active(save) && bed == save.tutorial.giftPlot && Advance(save, "plant", nowMs);

    public static bool NotifyWater(UnityGardenSave save, int bed, double nowMs) =>
        Active(save) && bed == save.tutorial.giftPlot && Advance(save, "water", nowMs);

    public static bool NotifyGiftReady(UnityGardenSave save, double nowMs)
    {
        if (!Active(save) || save.tutorial.step != "wait" || save.plants == null) return false;
        int bed = save.tutorial.giftPlot;
        if (bed < 0 || bed >= save.plants.Length) return false;
        var plant = save.plants[bed];
        if (plant == null || !plant.gift || !plant.planted || plant.growth < 1f) return false;
        return Advance(save, "wait", nowMs);
    }

    public static bool NotifyHarvest(UnityGardenSave save, int bed, double nowMs, Func<string, PlantRule> ruleFor)
    {
        if (!Active(save) || save.tutorial.giftPlot != bed) return false;
        string step = save.tutorial.step;
        if (step == "wait")
        {
            if (!Advance(save, "wait", nowMs)) return false;
            Advance(save, "harvest", nowMs);
            SettleMarket(save, nowMs, ruleFor);
            return true;
        }
        if (step != "harvest") return false;
        if (!Advance(save, "harvest", nowMs)) return false;
        SettleMarket(save, nowMs, ruleFor);
        return true;
    }

    /// <summary>Krok „market”: czy samouczek czeka na odblokowanie placu targowego (tabliczka z kłódką, 10 monet).</summary>
    public static bool WaitsForMarket(UnityGardenSave save) => Active(save) && save.tutorial.step == "market";

    /// <summary>
    /// NativeGarden.BuyMapUnlock(StallId) po udanym zakupie placu: krok „market” przechodzi do sprzedaży Basi.
    /// Zwraca true, gdy samouczek się zmienił (trzeba zapisać).
    /// </summary>
    public static bool NotifyMarketOpened(UnityGardenSave save, double nowMs, Func<string, PlantRule> ruleFor) =>
        WaitsForMarket(save) && GardenMapUnlocks.IsUnlocked(save, GardenMapUnlocks.StallId) && SettleMarket(save, nowMs, ruleFor);

    /// <summary>
    /// Krok „market” bez czekania tam, gdzie czekać nie ma na co: plac już odblokowany (np. tabliczką na mapie albo w starszym zapisie)
    /// albo gracza na niego nie stać (wydał monety na nasiona) — wtedy Basia kupuje przy furtce jak dawniej, a plac zostaje pierwszym
    /// celem Haliny (GardenMapUnlocks.NextGoal). Samouczek nigdy nie utyka na monetach. Wołane po zbiorze, po zakupie i co klatkę w widoku.
    /// </summary>
    public static bool SettleMarket(UnityGardenSave save, double nowMs, Func<string, PlantRule> ruleFor)
    {
        if (!WaitsForMarket(save)) return false;
        bool open = GardenMapUnlocks.IsUnlocked(save, GardenMapUnlocks.StallId);
        if (!open && save.coins >= GardenMapUnlocks.StallCoins) return false;
        if (!Advance(save, "market", nowMs)) return false;
        PrepareCustomer(save, ruleFor, nowMs);
        return true;
    }

    public static bool IdleArrowVisible(UnityGardenSave save, double nowMs)
    {
        if (!Active(save) || !Finite(nowMs)) return false;
        var tutorial = save.tutorial;
        if (tutorial.helpAsked) return true;
        if (tutorial.idleDismissals >= IdleDismissLimit) return false;
        if (!Finite(tutorial.stepAtMs) || tutorial.stepAtMs <= 0 || nowMs < tutorial.stepAtMs) return false;
        return nowMs - tutorial.stepAtMs >= IdleSeconds * 1000d;
    }

    public static bool DismissIdle(UnityGardenSave save, double nowMs)
    {
        if (!Active(save) || (!IdleArrowVisible(save, nowMs) && !save.tutorial.helpAsked)) return false;
        var tutorial = save.tutorial;
        if (tutorial.helpAsked)
        {
            tutorial.helpAsked = false;
            tutorial.stepAtMs = nowMs;
            return true;
        }
        tutorial.idleDismissals = Math.Min(IdleDismissLimit, tutorial.idleDismissals + 1);
        tutorial.stepAtMs = nowMs;
        return true;
    }

    public static bool AskHelp(UnityGardenSave save)
    {
        if (!Active(save) || save.tutorial.helpAsked) return false;
        save.tutorial.helpAsked = true;
        return true;
    }

    public static bool PrepareCustomer(UnityGardenSave save, Func<string, PlantRule> ruleFor, double nowMs)
    {
        if (save?.tutorial == null || save.tutorial.step != "sell") return false;
        if (!FirstCrop(save, out string species, out string quality, out string color, out int have) || have < 1)
        {
            save.tutorial.step = "done";
            save.tutorial.completedAtMs = nowMs;
            save.tutorial.customerWaiting = false;
            return true;
        }
        if (save.tutorial.saleClaimed) return false;
        if (save.tutorial.customerWaiting) return false;
        var rule = ruleFor?.Invoke(species);
        if (rule == null || rule.productPrice < 0) return false;
        int unit = (int)GardenCultivationRules.ItemUnitPrice(rule.productPrice, quality);
        save.tutorial.customerWaiting = true;
        save.tutorial.customerSpecies = species;
        save.tutorial.customerQuality = quality;
        save.tutorial.customerColor = GardenCropSelection.EmptyColor(color);
        save.tutorial.customerCount = 1;
        save.tutorial.customerUnit = unit;
        return true;
    }

    public static GardenSalePreview Preview(UnityGardenSave save)
    {
        var tutorial = save?.tutorial;
        if (tutorial == null || !tutorial.customerWaiting || tutorial.customerCount < 1)
            return new GardenSalePreview(false, CustomerName, CustomerLine, null, null, 0, 0, 0, "Na straganie nie ma jeszcze klientki.");
        int total = tutorial.customerUnit > int.MaxValue / tutorial.customerCount ? int.MaxValue : tutorial.customerUnit * tutorial.customerCount;
        return new GardenSalePreview(true, CustomerName, CustomerLine, tutorial.customerSpecies, tutorial.customerQuality, tutorial.customerCount, tutorial.customerUnit, total, null);
    }

    static string Next(string step) => step switch
    {
        "welcome" => "plant",
        "plant" => "water",
        "water" => "wait",
        "wait" => "harvest",
        "harvest" => "market",
        "market" => "sell",
        "sell" => "done",
        _ => null
    };

    static bool HasCrop(UnityGardenSave save) => FirstCrop(save, out _, out _, out _, out int count) && count > 0;

    static bool FirstCrop(UnityGardenSave save, out string species, out string quality, out string color, out int count)
    {
        species = null; quality = "plain"; color = null; count = 0;
        if (save?.stock == null) return false;
        foreach (var stock in save.stock)
        {
            if (stock?.lots == null) continue;
            foreach (var lot in stock.lots)
            {
                if (lot == null || lot.count < 1) continue;
                species = stock.species;
                quality = string.IsNullOrEmpty(lot.quality) ? "plain" : lot.quality;
                color = GardenCropSelection.EmptyColor(lot.color);
                count = lot.count;
                return true;
            }
        }
        return false;
    }

    static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
