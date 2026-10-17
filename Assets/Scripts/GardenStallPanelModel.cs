using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>Sekcja panelu placu targowego (T14): sprzedawczyni sprzedaje graczce („Kup”) albo klienci kupują od graczki („Sprzedaż”).</summary>
public enum GardenStallPanelSection { Buy, Sell }

/// <summary>Zakładki sekcji „Kup”. Narzędzia i Dekoracje są w 1.0 widoczne, ale zablokowane (zasada Hay Day: system widać wcześniej).</summary>
public enum GardenStallPanelTab { Seeds, Tools, Decor }

/// <summary>Stan kafla nasion (Docs/Plan/SPEC_T14_PANEL_STRAGANU.md §4.2).</summary>
public enum GardenSeedTileState { Buyable, NoCoins, Locked, Queued, Greenhouse, Dew, Story }

public sealed class GardenStallTabInfo
{
    public GardenStallPanelTab tab;
    public string title, badge, message;
    public bool locked;
}

/// <summary>Kafel siatki nasion: ikona + pasek ceny (R04). Nazwa jest w karcie zakupu i w etykiecie dostępności.</summary>
public sealed class GardenSeedTile
{
    public string species, name, group, label, hint, accessibility;
    public GardenSeedTileState state;
    public int price, owned, missingCoins;
    public bool isNew;
    public bool CanBuy => state == GardenSeedTileState.Buyable;
}

/// <summary>Mini-karta zakupu nasion (§4.3): opis gatunku, ilość − / + i jeden przycisk „Kup za N monet”.</summary>
public sealed class GardenSeedCard
{
    public string species, name, group, growText, yieldText, payText, ownedText, buyText, hint;
    public int price, count, maxCount, total;
    public bool canBuy;
}

/// <summary>Wiersz koszyka w sekcji „Sprzedaż”: jedna partia (gatunek, jakość, kolor) z rezerwą i przyciskiem „Sprzedaj partię”.</summary>
public sealed class GardenStallRow
{
    public string species, name, quality, color, title, detail, halinaText;
    public int count, unit, forHalina, sellable, maxLot;
    public bool kept, canSell;
}

/// <summary>Otwarta partia z panelu (GardenStall pending, poza samouczkiem): „Ilość: N · Kwota: M monet”.</summary>
public sealed class GardenStallLotPreview
{
    public string species, name, quality, color, text;
    public int count, unit, coins, maxCount;
}

/// <summary>Migawka panelu na jedną chwilę — wszystko, co rysuje widok. Bez UnityEngine.</summary>
public sealed class GardenStallPanelSnapshot
{
    public const string Title = "Plac targowy";
    public GardenStallPanelSection section;
    public bool marketOpen, tutorialActive, tutorialMarket, canOpenMarket, canServe;
    public int coins, marketPrice, marketMissing, buyers, places, nextBuyerMinutes;
    public string marketSign, marketButton, marketHint, closedText, sellToggle, queueText, placesText, nextText, ruleText, emptyText, note;
    public GardenStallTabInfo[] tabs;
    public GardenSeedTile[] tiles;
    public GardenStallRow[] rows;
    public GardenStallLotPreview lot;
}

/// <summary>
/// Panel placu targowego (T14, Docs/Plan/SPEC_T14_PANEL_STRAGANU.md): stoisko ze sprzedawczynią u góry, na dole sekcja „Kup”
/// (siatka nasion z ceną jak R04) albo „Sprzedaż” (kolejka klientów, koszyk, rezerwa „Nie sprzedawaj”). Czysta logika:
/// stany kafli, teksty i liczby. Monety i koszyk zmieniają tylko jawne operacje (GardenStallPanelHost), migawka niczego nie zapisuje.
/// </summary>
public static class GardenStallPanelModel
{
    public const int MaxSeedPurchase = 99;
    // „Max 2 gatunki naraz” (Kacper 16.10 23:40 pkt 6): najwyżej dwa znaczki „Nowość” jednocześnie.
    public const int MaxNewBadges = 2;
    public const string ToolsMessage = "Narzędzia pojawią się na straganie w dalszej części gry.";
    public const string DecorMessage = "Dekoracje pojawią się na straganie w dalszej części gry.";
    public const string QueuedHint = "Ten gatunek już czeka w kolejce odkryć · pojawi się za kilka minut.";
    public const string EmptyBasketText = "Koszyk jest pusty. Zbierz dojrzałe plony — klienci kupią je sami.";
    public const string TutorialNote = "Najpierw sprzedaj pierwszy plon Basi zza płotu. Kolejka klientów ruszy po samouczku.";

    /// <summary>Gatunki odkryte od startu (GardenProgressionRules.Ensure). Nie dostają znaczka „Nowość”.</summary>
    public static readonly string[] StartSpecies = { "rose", "daisy", "sunflower", "lavender", "pansy", "tulip" };

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Polska odmiana liczebnika: 1 → one, 2–4 (bez 12–14) → few, reszta → many (21 monet, 22 monety).</summary>
    public static string Plural(int n, string one, string few, string many)
    {
        int a = Math.Abs(n), d = a % 10, h = a % 100;
        return a == 1 ? one : d >= 2 && d <= 4 && (h < 12 || h > 14) ? few : many;
    }

    /// <summary>„Brakuje 1 monety.” / „Brakuje 5 monet.” — dopełniacz po „brakuje”, jak GardenMapUnlocks.Status.</summary>
    public static string MissingText(long missing) => "Brakuje " + missing.ToString(Inv) + (missing == 1 ? " monety" : " monet") + ".";

    public static string GroupName(string group) => group switch
    {
        "flower" => "Kwiat",
        "veg" => "Warzywo",
        "fruit" => "Owoc",
        "herb" => "Zioło",
        _ => "Roślina"
    };

    /// <summary>„około 15 min” / „około 1,5 h” (zaokrąglenie do pół godziny).</summary>
    public static string GrowText(float minutes)
    {
        if (!(minutes > 0) || float.IsInfinity(minutes)) return "";
        if (minutes < 59.5f) return "około " + Math.Max(1, (int)Math.Round(minutes)).ToString(Inv) + " min";
        double hours = Math.Round(minutes / 60.0 * 2, MidpointRounding.AwayFromZero) / 2;
        string text = hours % 1 == 0 ? ((long)hours).ToString(Inv) : hours.ToString("0.0", Inv).Replace('.', ',');
        return "około " + text + " h";
    }

    public static string YieldText(PlantRule rule)
    {
        if (rule == null) return "";
        int min = Math.Max(0, rule.yieldMin), max = Math.Max(min, rule.yieldMax);
        return (min == max ? min.ToString(Inv) : min.ToString(Inv) + "–" + max.ToString(Inv)) + " szt.";
    }

    public static string ColorName(string color) => color switch
    {
        "white" => "biały", "pink" => "różowy", "red" => "czerwony", "yellow" => "żółty", "orange" => "pomarańczowy",
        "violet" => "fioletowy", "purple" => "purpurowy", "blue" => "niebieski", "bicolor" => "dwukolorowy", "cream" => "kremowy",
        _ => null
    };

    /// <summary>Czy gatunek da się posadzić w gruncie (NativeGarden.CanGrowSpecies bez sceny: wpis w katalogu podaje wołający).</summary>
    public static bool CanGrow(UnityGardenSave save, Func<string, PlantRule> ruleFor, string species)
    {
        var unlock = GardenProgressionRules.EffectiveSpecies(species);
        var unlocked = save?.unlockedSpecies;
        return unlock != null && unlock.supportedGround && !unlock.storyOnly && ruleFor?.Invoke(species) != null
            && unlocked != null && Array.IndexOf(unlocked, species) >= 0;
    }

    /// <summary>Plac otwarty: „Sprzedaż”, gdy ktoś czeka albo koszyk niepusty, inaczej „Kup”. Plac zamknięty: karta odblokowania w „Sprzedaży”.</summary>
    public static GardenStallPanelSection DefaultSection(UnityGardenSave save, double nowMs, GardenStallTuning tuning = null)
    {
        if (!GardenStallDemand.Open(save)) return GardenStallPanelSection.Sell;
        return GardenStallDemand.Buyers(save, nowMs, tuning) > 0 || BasketPieces(save) > 0 ? GardenStallPanelSection.Sell : GardenStallPanelSection.Buy;
    }

    public static int BasketPieces(UnityGardenSave save)
    {
        long total = 0;
        foreach (var stock in save?.stock ?? Array.Empty<GardenStock>())
            foreach (var lot in stock?.lots ?? Array.Empty<GardenCropLot>())
                if (lot != null && lot.count > 0) total += lot.count;
        return (int)Math.Min(int.MaxValue, total);
    }

    public static GardenStallTabInfo[] Tabs() => new[]
    {
        new GardenStallTabInfo { tab = GardenStallPanelTab.Seeds, title = "Nasiona" },
        new GardenStallTabInfo { tab = GardenStallPanelTab.Tools, title = "Narzędzia", locked = true, badge = "Wkrótce", message = ToolsMessage },
        new GardenStallTabInfo { tab = GardenStallPanelTab.Decor, title = "Dekoracje", locked = true, badge = "Wkrótce", message = DecorMessage }
    };

    /// <summary>Dwa ostatnio odkryte gatunki spoza startu, jeszcze nigdy niezebrane (znaczek „Nowość”).</summary>
    public static string[] NewSpecies(UnityGardenSave save)
    {
        var unlocked = save?.unlockedSpecies ?? Array.Empty<string>();
        var harvested = save?.progression?.harvestedSpecies ?? Array.Empty<string>();
        var list = new List<string>();
        for (int i = unlocked.Length - 1; i >= 0 && list.Count < MaxNewBadges; i--)
        {
            string id = unlocked[i];
            if (string.IsNullOrEmpty(id) || Array.IndexOf(StartSpecies, id) >= 0 || Array.IndexOf(harvested, id) >= 0 || list.Contains(id)) continue;
            list.Add(id);
        }
        return list.ToArray();
    }

    /// <summary>Warunek odkrycia jak NativeGarden.SpeciesUnlockHint (z poprawną odmianą „zbiór/zbiory/zbiorów”).</summary>
    public static string UnlockHint(UnityGardenSave save, string species)
    {
        var rule = GardenProgressionRules.EffectiveSpecies(species);
        if (rule == null) return "Tego gatunku nie ma w tej wersji ogrodu.";
        if (rule.storyOnly) return "Ten gatunek odkryjesz w opowieści ogrodu.";
        if (rule.greenhouse) return "Ta roślina wymaga szklarni. Nasiona pozostają w koszyku.";
        if (rule.dewPrice > 0) return "Ta uprawa wymaga Rosy · dostępna w dalszym rozwoju ogrodu.";
        var unlocked = save?.unlockedSpecies;
        if (unlocked != null && Array.IndexOf(unlocked, species) >= 0) return "Gatunek odkryty · można sadzić w gruncie.";
        int remaining = Math.Max(0, rule.harvests - (save?.harvests ?? 0));
        string text = "Jeszcze " + remaining.ToString(Inv) + " " + Plural(remaining, "zbiór", "zbiory", "zbiorów");
        return text + (rule.level > 1 ? " lub stopień " + rule.level.ToString(Inv) + " Mądrości" : "") + ".";
    }

    /// <summary>Jeden kafel nasion (null = gatunku nie pokazujemy: brak reguły albo nie rośnie w gruncie i nie ma osobnej ścieżki).</summary>
    public static GardenSeedTile Tile(UnityGardenSave save, Func<string, PlantRule> ruleFor, string species, Func<string, bool> canGrow = null, string[] fresh = null)
    {
        var unlock = GardenProgressionRules.EffectiveSpecies(species);
        var rule = ruleFor?.Invoke(species);
        if (unlock == null || rule == null) return null;
        int coins = Math.Max(0, save?.coins ?? 0);
        int price = Math.Max(0, rule.seedPrice);
        var tile = new GardenSeedTile
        {
            species = species, name = string.IsNullOrEmpty(rule.name) ? unlock.name : rule.name, group = GroupName(unlock.group),
            price = price, owned = SeedCount(save, species)
        };
        bool grows = canGrow != null ? canGrow(species) : CanGrow(save, ruleFor, species);
        int level = GardenProgressionRules.Wisdom(GardenProgressionRules.TotalPoints(save)).level;
        if (unlock.storyOnly) Lock(tile, GardenSeedTileState.Story, "Opowieść", UnlockHint(save, species));
        else if (unlock.greenhouse) Lock(tile, GardenSeedTileState.Greenhouse, "Szklarnia", UnlockHint(save, species));
        else if (unlock.dewPrice > 0) Lock(tile, GardenSeedTileState.Dew, "Rosa", UnlockHint(save, species));
        else if (!unlock.supportedGround) return null;
        else if (grows)
        {
            tile.state = coins >= price ? GardenSeedTileState.Buyable : GardenSeedTileState.NoCoins;
            tile.label = price == 0 ? "Za darmo" : price.ToString(Inv);
            tile.missingCoins = Math.Max(0, price - coins);
            tile.hint = tile.state == GardenSeedTileState.NoCoins ? MissingText(tile.missingCoins) : null;
            tile.isNew = Array.IndexOf(fresh ?? NewSpecies(save), species) >= 0;
        }
        else if (GardenProgressionRules.Eligible(unlock, save?.harvests ?? 0, level)) Lock(tile, GardenSeedTileState.Queued, "Wkrótce", QueuedHint);
        else
        {
            // Krótki podpis mieści się w pasku ceny (150 j., tekst ≥ 22 j.); pełny warunek w podpowiedzi.
            int remaining = Math.Max(0, unlock.harvests - (save?.harvests ?? 0));
            Lock(tile, GardenSeedTileState.Locked, unlock.level > 1 ? "Stopień " + unlock.level.ToString(Inv)
                : remaining.ToString(Inv) + " " + Plural(remaining, "zbiór", "zbiory", "zbiorów"), UnlockHint(save, species));
        }
        tile.accessibility = tile.name + ", nasiona, " + (tile.state == GardenSeedTileState.Buyable || tile.state == GardenSeedTileState.NoCoins
            ? (price == 0 ? "za darmo" : GardenTutorial.CoinPhrase(price)) + (tile.state == GardenSeedTileState.NoCoins ? ", brakuje " + tile.missingCoins.ToString(Inv) + (tile.missingCoins == 1 ? " monety" : " monet") : "")
            : "zablokowane, " + tile.hint.TrimEnd('.').ToLowerInvariant()) + (tile.isNew ? ", nowość" : "");
        return tile;
    }

    static void Lock(GardenSeedTile tile, GardenSeedTileState state, string label, string hint) { tile.state = state; tile.label = label; tile.hint = hint; }

    public static GardenSeedTile[] Tiles(UnityGardenSave save, Func<string, PlantRule> ruleFor, string[] species, Func<string, bool> canGrow = null)
    {
        var fresh = NewSpecies(save);
        var list = new List<GardenSeedTile>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in species ?? Array.Empty<string>())
        {
            if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
            var tile = Tile(save, ruleFor, id, canGrow, fresh);
            if (tile != null) list.Add(tile);
        }
        return list.ToArray();
    }

    public static int SeedCount(UnityGardenSave save, string species)
    {
        foreach (var stock in save?.stock ?? Array.Empty<GardenStock>()) if (stock != null && stock.species == species) return Math.Max(0, stock.seeds);
        return 0;
    }

    /// <summary>Mini-karta zakupu dla wybranej ilości (ilość przycinana do 1…maxCount).</summary>
    public static GardenSeedCard SeedCard(UnityGardenSave save, Func<string, PlantRule> ruleFor, string species, int count, Func<string, bool> canGrow = null)
    {
        var tile = Tile(save, ruleFor, species, canGrow);
        var rule = ruleFor?.Invoke(species);
        if (tile == null || rule == null) return null;
        int coins = Math.Max(0, save?.coins ?? 0);
        int max = !tile.CanBuy ? 0 : tile.price == 0 ? MaxSeedPurchase : Math.Min(MaxSeedPurchase, coins / tile.price);
        int n = Math.Max(1, Math.Min(Math.Max(1, max), count));
        int owned = tile.owned;
        int unit = GardenStall.CatalogUnit(rule, "plain");
        var card = new GardenSeedCard
        {
            species = species, name = tile.name, group = tile.group, growText = GrowText(rule.growMinutes), yieldText = "Plon: " + YieldText(rule),
            payText = unit > 0 ? "Klient płaci: " + GardenTutorial.CoinPhrase(unit) + "/szt." : "",
            ownedText = "Masz: " + owned.ToString(Inv) + " " + Plural(owned, "nasiono", "nasiona", "nasion"),
            price = tile.price, count = n, maxCount = max, total = tile.price * n, canBuy = tile.CanBuy && max >= 1
        };
        card.buyText = tile.price == 0 ? "Weź za darmo" : "Kup za " + GardenTutorial.CoinAccusative(card.total);
        card.hint = tile.CanBuy ? null : tile.hint;
        return card;
    }

    /// <summary>Zakup nasion z mini-karty: wszystko albo nic (cała kwota sprawdzona z góry). Brak monet niczego nie zmienia.</summary>
    public static bool TryBuySeeds(UnityGardenSave save, PlantRule rule, int count, bool canGrow, out string message)
    {
        if (save == null || rule == null || string.IsNullOrEmpty(rule.id)) { message = "Tych nasion nie ma w cenniku."; return false; }
        if (!canGrow) { message = UnlockHint(save, rule.id); return false; }
        if (count < 1 || count > MaxSeedPurchase) { message = "Wybierz od 1 do " + MaxSeedPurchase.ToString(Inv) + " paczek."; return false; }
        long total = (long)Math.Max(0, rule.seedPrice) * count;
        if (total > Math.Max(0, save.coins)) { message = MissingText(total - Math.Max(0, save.coins)); return false; }
        GardenCropInventory.Ensure(save);
        GardenStock stock = null;
        foreach (var item in save.stock) if (item != null && item.species == rule.id) { stock = item; break; }
        if (stock != null && stock.seeds > int.MaxValue - count) { message = "W koszyku nie zmieści się więcej tych nasion."; return false; }
        if (stock == null)
        {
            stock = new GardenStock { species = rule.id, lots = Array.Empty<GardenCropLot>(), lotsInitialized = true };
            Array.Resize(ref save.stock, save.stock.Length + 1);
            save.stock[save.stock.Length - 1] = stock;
        }
        save.coins -= (int)total;
        stock.seeds += count;
        message = "Kupiono nasiona: " + rule.name + (count > 1 ? " × " + count.ToString(Inv) : "") + ".";
        return true;
    }

    /// <summary>Wiersze koszyka: partie od najcenniejszej, rezerwa „Nie sprzedawaj” i plony odłożone na prośbę Haliny (najtańsze sztuki).</summary>
    public static GardenStallRow[] Rows(UnityGardenSave save, Func<string, PlantRule> ruleFor, double nowMs, GardenStallTuning tuning = null)
    {
        tuning ??= GardenStallTuning.Default;
        var rows = new List<GardenStallRow>();
        if (save?.stock == null || ruleFor == null) return rows.ToArray();
        var order = save.neighborOrders?.current;
        string halina = order != null && order.count > 0 && !string.IsNullOrEmpty(order.itemId) ? order.itemId : null;
        bool open = GardenStallDemand.Open(save), tutorial = GardenTutorial.Active(save), pending = HasLot(save);
        int buyers = GardenStallDemand.Buyers(save, nowMs, tuning);
        foreach (var stock in save.stock)
        {
            if (stock?.lots == null) continue;
            var rule = ruleFor(stock.species);
            if (rule == null) continue;
            var lots = new List<GardenCropLot>();
            foreach (var lot in stock.lots) if (lot != null && lot.count > 0) lots.Add(lot);
            // Rezerwa dla Haliny jak GardenStallDemand.ServeQueue: najtańsze sztuki jej gatunku.
            lots.Sort((a, b) => GardenCropInventory.UnitPrice(rule, a).CompareTo(GardenCropInventory.UnitPrice(rule, b)));
            int reserve = halina != null && stock.species == halina ? order.count : 0;
            bool kept = GardenStallDemand.IsKept(save, stock.species);
            var species = new List<GardenStallRow>();
            foreach (var lot in lots)
            {
                int unit = GardenCropInventory.UnitPrice(rule, lot);
                int forHalina = Math.Min(reserve, lot.count); reserve -= forHalina;
                int sellable = kept ? 0 : lot.count - forHalina;
                string colorName = ColorName(lot.color);
                var row = new GardenStallRow
                {
                    species = stock.species, name = rule.name, quality = lot.quality, color = GardenCropSelection.EmptyColor(lot.color),
                    count = lot.count, unit = unit, forHalina = forHalina, sellable = sellable, maxLot = tuning.Take(unit, sellable), kept = kept,
                    title = rule.name + " · " + GardenCropInventory.QualityName(lot.quality) + (colorName != null ? " · " + colorName : ""),
                    detail = lot.count.ToString(Inv) + " szt. · " + GardenTutorial.CoinPhrase(unit) + "/szt.",
                    halinaText = forHalina > 0 ? "Dla Pani Haliny: " + forHalina.ToString(Inv) : null
                };
                row.canSell = open && !tutorial && !pending && buyers > 0 && row.maxLot > 0;
                species.Add(row);
            }
            species.Reverse(); // od najcenniejszej partii: tę klienci kupią pierwszą
            rows.AddRange(species);
        }
        return rows.ToArray();
    }

    public static bool HasLot(UnityGardenSave save) => save?.stall != null && !save.stall.pendingTutorial && !string.IsNullOrEmpty(save.stall.pendingOperationId);

    public static GardenStallLotPreview Lot(UnityGardenSave save, Func<string, PlantRule> ruleFor, double nowMs, GardenStallTuning tuning = null)
    {
        tuning ??= GardenStallTuning.Default;
        if (!HasLot(save)) return null;
        var stall = save.stall;
        var rule = ruleFor?.Invoke(stall.pendingSpecies);
        int coins = (int)Math.Min(int.MaxValue, (long)stall.pendingUnit * stall.pendingCount);
        int available = 0;
        foreach (var row in Rows(save, ruleFor, nowMs, tuning))
            if (row.species == stall.pendingSpecies && row.quality == stall.pendingQuality && row.color == GardenCropSelection.EmptyColor(stall.pendingColor)) available = row.count - row.forHalina;
        return new GardenStallLotPreview
        {
            species = stall.pendingSpecies, name = rule?.name ?? stall.pendingSpecies, quality = stall.pendingQuality, color = GardenCropSelection.EmptyColor(stall.pendingColor),
            count = stall.pendingCount, unit = stall.pendingUnit, coins = coins, maxCount = Math.Max(stall.pendingCount, tuning.Take(stall.pendingUnit, available)),
            text = "Ilość: " + stall.pendingCount.ToString(Inv) + " · Kwota: " + GardenTutorial.CoinPhrase(coins)
        };
    }

    /// <summary>Cała migawka panelu.</summary>
    public static GardenStallPanelSnapshot Build(UnityGardenSave save, Func<string, PlantRule> ruleFor, string[] species, double nowMs,
        GardenStallPanelSection section, GardenMapBuild build = null, Func<string, bool> canGrow = null, GardenStallTuning tuning = null)
    {
        tuning ??= GardenStallTuning.Default;
        build ??= GardenMapBuild.Today;
        int coins = Math.Max(0, save?.coins ?? 0);
        bool open = GardenStallDemand.Open(save);
        var snap = new GardenStallPanelSnapshot
        {
            section = section, marketOpen = open, coins = coins, tutorialActive = save != null && GardenTutorial.Active(save),
            tutorialMarket = save != null && GardenTutorial.WaitsForMarket(save), marketPrice = GardenMapUnlocks.StallCoins,
            tabs = Tabs(), tiles = Tiles(save, ruleFor, species, canGrow), closedText = GardenStallDemand.ClosedText,
            marketSign = GardenStallPanelSnapshot.Title + " · " + GardenTutorial.CoinPhrase(GardenMapUnlocks.StallCoins)
        };
        snap.sellToggle = open ? "Sprzedaż" : "Sprzedaż · " + GardenTutorial.CoinPhrase(GardenMapUnlocks.StallCoins);
        if (!open && save != null)
        {
            var status = GardenMapUnlocks.Status(save, GardenMapUnlocks.StallId, build, nowMs);
            snap.marketMissing = Math.Max(0, status.missingCoins);
            snap.canOpenMarket = status.state == GardenMapUnlockState.Buyable && status.affordable;
            snap.marketButton = snap.canOpenMarket ? "Otwórz plac" : snap.marketMissing > 0 ? MissingText(snap.marketMissing).TrimEnd('.') : "Plac zamknięty";
            snap.marketHint = snap.canOpenMarket ? null : status.reason;
        }
        snap.places = GardenStallDemand.Places(save, tuning);
        snap.buyers = GardenStallDemand.Buyers(save, nowMs, tuning);
        snap.nextBuyerMinutes = GardenStallDemand.NextBuyerMinutes(save, nowMs, tuning);
        snap.queueText = GardenStallDemand.QueueText(save, nowMs, tuning);
        snap.placesText = open ? "Miejsca przy straganie: " + snap.places.ToString(Inv) : null;
        snap.nextText = open && snap.buyers < snap.places ? "Następny klient za ok. " + snap.nextBuyerMinutes.ToString(Inv) + " min" : null;
        snap.ruleText = "Każdy klient kupi jedną partię z koszyka: do " + GardenStall.PieceAccusative(tuning.lotSize)
            + (tuning.budget == int.MaxValue ? "" : " i " + GardenTutorial.CoinPhrase(tuning.budget)) + ".";
        snap.rows = Rows(save, ruleFor, nowMs, tuning);
        snap.lot = Lot(save, ruleFor, nowMs, tuning);
        bool anySellable = false, anyPieces = false, allKept = snap.rows.Length > 0;
        foreach (var row in snap.rows) { anySellable |= row.maxLot > 0; anyPieces |= row.count > 0; allKept &= row.kept; }
        snap.canServe = open && !snap.tutorialActive && snap.lot == null && snap.buyers > 0 && anySellable;
        snap.note = open && snap.tutorialActive ? TutorialNote : null;
        snap.emptyText = !open ? null : !anyPieces ? EmptyBasketText : allKept ? GardenStallDemand.AllKeptText
            : snap.buyers < 1 ? GardenStallDemand.NoBuyerText(save, nowMs, tuning) : null;
        return snap;
    }
}

/// <summary>
/// Operacje panelu straganu. Ta klasa działa na samym zapisie (testy, narzędzia); w grze NativeGarden podaje hosta, który
/// dodatkowo odświeża HUD, zapisuje profil, wypłaca monety z animacją i liczy fabułę (GardenStallPanelGardenHost).
/// Każda operacja jest jawna: migawka niczego nie zmienia, zamknięcie panelu anuluje tylko otwartą partię.
/// </summary>
public class GardenStallPanelHost
{
    readonly UnityGardenSave save;
    readonly Func<string, PlantRule> ruleFor;
    readonly string[] species;
    readonly List<string> recent = new List<string>();
    public double nowMs;
    public GardenMapBuild mapBuild = GardenMapBuild.Today;
    public string LastMessage { get; protected set; }

    public GardenStallPanelHost(UnityGardenSave save, Func<string, PlantRule> ruleFor, string[] species, double nowMs)
    {
        this.save = save; this.ruleFor = ruleFor; this.species = species; this.nowMs = nowMs;
    }

    protected GardenStallPanelHost() { }

    public virtual UnityGardenSave Save => save;
    public virtual double NowMs => nowMs;
    public virtual string[] Species => species ?? Array.Empty<string>();
    public virtual GardenMapBuild MapBuild => mapBuild ?? GardenMapBuild.Today;
    public virtual PlantRule Rule(string id) => ruleFor?.Invoke(id);
    public virtual bool CanGrow(string id) => GardenStallPanelModel.CanGrow(Save, Rule, id);
    /// <summary>Do 3 ostatnich sprzedaży z tej sesji (bez zapisu).</summary>
    public virtual IList<string> RecentSales => recent;

    protected void NoteSale(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        recent.Insert(0, message);
        while (recent.Count > 3) recent.RemoveAt(recent.Count - 1);
    }

    public GardenStallPanelSnapshot Snapshot(GardenStallPanelSection section) =>
        GardenStallPanelModel.Build(Save, Rule, Species, NowMs, section, MapBuild, CanGrow);

    public GardenSeedCard SeedCard(string id, int count) => GardenStallPanelModel.SeedCard(Save, Rule, id, count, CanGrow);

    public virtual bool BuySeeds(string id, int count)
    {
        bool ok = GardenStallPanelModel.TryBuySeeds(Save, Rule(id), count, CanGrow(id), out string message);
        LastMessage = message;
        return ok;
    }

    public virtual bool SetKeep(string id, bool keep)
    {
        bool changed = GardenStallDemand.SetKept(Save, id, keep);
        if (changed) LastMessage = KeepMessage(Rule(id)?.name ?? id, keep);
        return changed;
    }

    public static string KeepMessage(string name, bool keep) =>
        keep ? "Odłożone: " + name + ". Klienci tego nie kupią." : name + " wraca do sprzedaży.";

    public virtual GardenStallResult OpenLot(string id, string quality, string color, int count)
    {
        var result = GardenStallDemand.OpenLot(Save, Rule(id), quality, color, count, NowMs);
        LastMessage = result.message;
        return result;
    }

    /// <summary>Zmiana ilości w otwartej partii (− / +): anuluje starą próbę i otwiera nową z nowym numerem operacji.</summary>
    public GardenStallResult RequoteLot(int count)
    {
        var stall = Save?.stall;
        if (!GardenStallPanelModel.HasLot(Save)) return GardenStallResult.Reject("Nie ma otwartej sprzedaży.");
        string id = stall.pendingSpecies, quality = stall.pendingQuality, color = stall.pendingColor;
        int previous = stall.pendingCount;
        if (count == previous) return GardenStallResult.Reject(null);
        CancelLot();
        var result = OpenLot(id, quality, color, count);
        if (!result.ready) OpenLot(id, quality, color, previous);
        return result;
    }

    public virtual GardenStallResult ConfirmLot()
    {
        var result = GardenStallDemand.ConfirmLot(Save, Rule, NowMs);
        LastMessage = result.message;
        if (result.committed) NoteSale(result.message);
        return result;
    }

    public virtual GardenStallResult CancelLot()
    {
        if (!GardenStallPanelModel.HasLot(Save)) return GardenStallResult.Reject("Nie ma otwartej sprzedaży.");
        var result = GardenStall.CancelPending(Save);
        LastMessage = result.message;
        return result;
    }

    /// <summary>„Obsłuż kolejkę”: każdy klient kupuje partię z koszyka (jak „Sprzedaj” w HUD). Monety trafiają do zapisu.</summary>
    public virtual GardenStallSale ServeQueue()
    {
        if (GardenStallPanelModel.HasLot(Save)) { LastMessage = "Dokończ albo anuluj otwartą sprzedaż."; return new GardenStallSale(false, false, 0, 0, 0, 0, 0, 0, LastMessage); }
        var sale = GardenStallDemand.ServeQueue(Save, Rule, NowMs);
        if (sale.sold) { Save.coins += sale.coins; NoteSale(sale.message); }
        LastMessage = sale.message;
        return sale;
    }

    /// <summary>„Otwórz plac”: zakup placu targowego z katalogu mapy (10 monet), w samouczku krok „market” przechodzi do sprzedaży Basi.</summary>
    public virtual bool OpenMarket()
    {
        var result = GardenMapUnlocks.TryBuy(Save, GardenMapUnlocks.StallId, MapBuild, NowMs);
        if (result.ok) GardenTutorial.NotifyMarketOpened(Save, NowMs, Rule);
        LastMessage = result.message;
        return result.ok;
    }
}
