using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Liczby strojenia straganu (Docs/Plan/MODEL_STRAGANU.md). Jedno miejsce balansu sprzedaży:
/// ilu klientów mieści kolejka przy straganie (miejsca według poziomu domu), ile sztuk kupuje jeden klient i co ile minut dochodzi następny.
/// </summary>
public sealed class GardenStallTuning
{
    public readonly string name;
    // Miejsca przy straganie według poziomu domu L1–L4 (house.js stallSlots, arch §8.2: 2/4/6/10).
    readonly int[] places;
    // Jeden klient kupuje jedną partię: jeden gatunek i jedną jakość, najwyżej tyle sztuk…
    public readonly int lotSize;
    // …i najwyżej za tyle monet (cena z cennika × sztuki). Jedną sztukę droższą od budżetu klient i tak weźmie.
    public readonly int budget;
    // Co ile minut dochodzi kolejny klient, gdy w kolejce jest wolne miejsce (także offline, ale tylko do pełnej kolejki).
    public readonly double arrivalMinutes;

    public GardenStallTuning(string name, int[] places, int lotSize, double arrivalMinutes) : this(name, places, lotSize, arrivalMinutes, int.MaxValue) { }

    public GardenStallTuning(string name, int[] places, int lotSize, double arrivalMinutes, int budget)
    {
        if (budget < 1) throw new ArgumentOutOfRangeException(nameof(budget));
        if (places == null || places.Length == 0) throw new ArgumentException("Stragan potrzebuje co najmniej jednego miejsca.", nameof(places));
        foreach (int count in places) if (count < 1) throw new ArgumentOutOfRangeException(nameof(places));
        if (lotSize < 1) throw new ArgumentOutOfRangeException(nameof(lotSize));
        if (!(arrivalMinutes >= 1) || double.IsInfinity(arrivalMinutes)) throw new ArgumentOutOfRangeException(nameof(arrivalMinutes));
        this.name = name; this.places = (int[])places.Clone(); this.lotSize = lotSize; this.arrivalMinutes = arrivalMinutes; this.budget = budget;
    }

    /// <summary>Ile sztuk z partii o tej cenie weźmie jeden klient (limit sztuk i budżetu; co najmniej jedna).</summary>
    public int Take(int unit, int available)
    {
        if (available < 1 || unit < 1) return 0;
        int byBudget = budget == int.MaxValue ? int.MaxValue : Math.Max(1, budget / unit);
        return Math.Min(available, Math.Min(lotSize, byBudget));
    }

    public int Places(int houseLevel) => places[Math.Max(1, Math.Min(places.Length, houseLevel)) - 1];
    public int[] PlacesByHouse => (int[])places.Clone();

    // Wybrane na danych symulacji 7 dni (Docs/Tests/SYMULACJA_STRAGAN.md): kolejka 2 klientów przy domu L1, 4 przy dworku L2 (house.js),
    // partia do 10 sztuk i do 60 monet, kolejny klient co 20 min (stall.js: 22 min przy 2 miejscach). Status: założenie do decyzji Kacpra.
    public static readonly GardenStallTuning Default = new GardenStallTuning("stragan 1.0: 2/4 miejsca, partia do 10 szt. i 60 monet, klient co 20 min", new[] { 2, 4, 6, 10 }, 10, 20, 60);
}

/// <summary>Wynik sprzedaży na straganie. Monety wypłaca wołający (NativeGarden.Reward), jak przy dawnym koszyku.</summary>
public readonly struct GardenStallSale
{
    public readonly bool sold, rejected;
    public readonly int coins, pieces, lots, buyersLeft, nextBuyerMinutes, leftover;
    public readonly string message;

    public GardenStallSale(bool sold, bool rejected, int coins, int pieces, int lots, int buyersLeft, int nextBuyerMinutes, int leftover, string message)
    {
        this.sold = sold; this.rejected = rejected; this.coins = coins; this.pieces = pieces; this.lots = lots;
        this.buyersLeft = buyersLeft; this.nextBuyerMinutes = nextBuyerMinutes; this.leftover = leftover; this.message = message;
    }
}

/// <summary>
/// Kolejka klientów przy straganie (strojenie straganu, Docs/Plan/MODEL_STRAGANU.md). Wcześniej przycisk „Sprzedaj” skupował
/// cały koszyk po cenie z cennika — rozsądny gracz sprzedawał plony za ok. 7800 monet w tygodniu i od dnia 3 tonął w monetach.
/// Teraz stragan sprzedaje każdemu klientowi w kolejce (Kacper 16.10 22:36): kolejka mieści tylu klientów, ile stragan ma miejsc
/// (dom L1 = 2, dworek L2 = 4), każdy klient kupuje z koszyka jedną partię (jeden gatunek i jakość, do lotSize sztuk) po cenie
/// z cennika. Kolejny klient dochodzi co arrivalMinutes — także offline, ale tylko do pełnej kolejki: po powrocie kolejka czeka,
/// a dochodu offline nie ma (arch §8, biblia r.3.4). Gra obsługuje kolejkę sama (ServeQueue), zostawiając plony na bieżącą
/// prośbę Haliny. Bez odblokowanego placu targowego (GardenMapUnlocks.StallId) klientów nie ma. Czysta logika bez UnityEngine.
/// </summary>
public static class GardenStallDemand
{
    public const double MinuteMs = 60000;

    /// <summary>Czy plac targowy jest odblokowany (wczesne odblokowanie z mapy, Kacper 16.10 22:39).</summary>
    public static bool Open(UnityGardenSave save) => save != null && GardenMapUnlocks.IsUnlocked(save, GardenMapUnlocks.StallId);

    /// <summary>Ile klientów mieści kolejka (0 = stragan zamknięty).</summary>
    public static int Places(UnityGardenSave save, GardenStallTuning tuning = null) =>
        Open(save) ? (tuning ?? GardenStallTuning.Default).Places(GardenMapUnlocks.HouseLevel(save)) : 0;

    public static string ClosedText => "Stragan jest jeszcze zamknięty. Odblokuj plac targowy na mapie (" + GardenTutorial.CoinPhrase(GardenMapUnlocks.StallCoins) + ").";

    // Stan kolejki na daną chwilę bez zapisu. Nowy albo starszy zapis (buyers < 0) = pełna kolejka (także zaraz po odblokowaniu placu).
    // Zegar cofnięty nie dokłada klientów i nie przesuwa licznika w przyszłość.
    static (int buyers, double atMs) Peek(UnityGardenSave save, double nowMs, GardenStallTuning tuning)
    {
        tuning ??= GardenStallTuning.Default;
        int places = Places(save, tuning);
        bool validNow = GardenCultivationClock.ValidTimestamp(nowMs);
        if (places == 0) return (0, validNow ? nowMs : 0);
        var stall = save?.stall;
        if (stall == null || stall.buyers < 0 || !GardenCultivationClock.ValidTimestamp(stall.buyersAtMs)) return (places, validNow ? nowMs : 0);
        int buyers = Math.Min(stall.buyers, places);
        double at = stall.buyersAtMs;
        if (!validNow) return (buyers, at);
        if (nowMs <= at) return (buyers, nowMs);
        if (buyers >= places) return (places, nowMs);
        double step = tuning.arrivalMinutes * MinuteMs;
        double arrived = Math.Floor((nowMs - at) / step);
        if (arrived < 1) return (buyers, at);
        if (buyers + arrived >= places) return (places, nowMs);
        return (buyers + (int)arrived, at + arrived * step);
    }

    /// <summary>Ilu klientów czeka teraz w kolejce.</summary>
    public static int Buyers(UnityGardenSave save, double nowMs, GardenStallTuning tuning = null) => Peek(save, nowMs, tuning).buyers;

    /// <summary>Za ile minut dojdzie kolejny klient (0 = kolejka pełna albo stragan zamknięty).</summary>
    public static int NextBuyerMinutes(UnityGardenSave save, double nowMs, GardenStallTuning tuning = null)
    {
        tuning ??= GardenStallTuning.Default;
        var (buyers, at) = Peek(save, nowMs, tuning);
        if (buyers >= Places(save, tuning)) return 0;
        return Math.Max(1, (int)Math.Ceiling((at + tuning.arrivalMinutes * MinuteMs - nowMs) / MinuteMs));
    }

    /// <summary>Zapisuje stan kolejki na tę chwilę (dojścia od ostatniego razu).</summary>
    public static void Settle(UnityGardenSave save, double nowMs, GardenStallTuning tuning = null)
    {
        GardenStall.Ensure(save);
        var (buyers, at) = Peek(save, nowMs, tuning);
        save.stall.buyers = buyers;
        save.stall.buyersAtMs = at;
    }

    /// <summary>Partia z panelu straganu: obsługuje jednego klienta z kolejki. Bez klienta nic się nie zmienia.</summary>
    public static bool TakeBuyer(UnityGardenSave save, double nowMs, GardenStallTuning tuning = null)
    {
        if (save == null || Buyers(save, nowMs, tuning) < 1) return false;
        Settle(save, nowMs, tuning);
        save.stall.buyers--;
        return true;
    }

    public static string NoBuyerText(UnityGardenSave save, double nowMs, GardenStallTuning tuning = null)
    {
        if (!Open(save)) return ClosedText;
        int minutes = NextBuyerMinutes(save, nowMs, tuning);
        return "W kolejce nie ma teraz klienta. Następny przyjdzie za ok. " + minutes.ToString(CultureInfo.InvariantCulture) + " min.";
    }

    public const string KeptText = "Ten plon jest odłożony. Wyłącz „Nie sprzedawaj”, aby go sprzedać.";
    public const string AllKeptText = "Wszystko w koszyku jest odłożone. Klienci poczekają.";

    /// <summary>Rezerwa „Nie sprzedawaj” (T14, Kacper 16.10 23:40 pkt 2): czy żaden klient nie kupi tego gatunku.</summary>
    public static bool IsKept(UnityGardenSave save, string species)
    {
        var keep = save?.stall?.keep;
        return keep != null && !string.IsNullOrEmpty(species) && Array.IndexOf(keep, species) >= 0;
    }

    /// <summary>Włącza albo wyłącza rezerwę gatunku (wszystkie jakości). Zwraca true, gdy zapis się zmienił.</summary>
    public static bool SetKept(UnityGardenSave save, string species, bool kept)
    {
        if (save == null || string.IsNullOrEmpty(species) || IsKept(save, species) == kept) return false;
        GardenStall.Ensure(save);
        var list = new List<string>(save.stall.keep ?? Array.Empty<string>());
        list.RemoveAll(item => string.IsNullOrEmpty(item) || item == species);
        if (kept) list.Add(species);
        save.stall.keep = list.ToArray();
        return true;
    }

    /// <summary>Licznik dla panelu straganu i HUD (T14): „W kolejce: N” albo „Stragan zamknięty”.</summary>
    public static string QueueText(UnityGardenSave save, double nowMs, GardenStallTuning tuning = null) =>
        Open(save) ? "W kolejce: " + Buyers(save, nowMs, tuning).ToString(CultureInfo.InvariantCulture) : "Stragan zamknięty";

    /// <summary>Panel straganu: partia dla klienta — najwyżej lotSize sztuk i tylko wtedy, gdy klient czeka (GardenStall.OpenLot).</summary>
    public static GardenStallResult OpenLot(UnityGardenSave save, PlantRule rule, string quality, string color, int count, double nowMs, GardenStallTuning tuning = null)
    {
        tuning ??= GardenStallTuning.Default;
        if (save == null) return GardenStallResult.Reject("Brak zapisu.");
        if (rule != null && IsKept(save, rule.id)) return GardenStallResult.Reject(KeptText);
        int unit = GardenStall.CatalogUnit(rule, quality);
        if (unit > 0 && count > tuning.Take(unit, int.MaxValue))
            return GardenStallResult.Reject("Klient weźmie najwyżej " + GardenStall.PieceAccusative(tuning.Take(unit, int.MaxValue)) + " naraz.");
        if (Buyers(save, nowMs, tuning) < 1) return GardenStallResult.Reject(NoBuyerText(save, nowMs, tuning));
        return GardenStall.OpenLot(save, rule, quality, color, count);
    }

    /// <summary>
    /// Panel straganu: potwierdzenie partii (GardenStall.ConfirmPending), które obsługuje jednego klienta z kolejki. Basia z samouczka
    /// jest swoją własną klientką — jej partia nie potrzebuje kolejki ani placu targowego. Bez klienta albo ponad limit partii nic się nie zmienia.
    /// </summary>
    public static GardenStallResult ConfirmLot(UnityGardenSave save, Func<string, PlantRule> ruleFor, double nowMs, GardenStallTuning tuning = null)
    {
        tuning ??= GardenStallTuning.Default;
        var stall = save?.stall;
        bool fresh = stall != null && !stall.pendingTutorial && !string.IsNullOrEmpty(stall.pendingOperationId) && !GardenStall.HasReceipt(save, stall.pendingOperationId);
        // Zła cena w zapisie (pendingUnit < 1) odrzuca dalej GardenStall.ConfirmPending („Cena z cennika się nie zgadza”).
        if (fresh && stall.pendingUnit > 0 && stall.pendingCount > tuning.Take(stall.pendingUnit, int.MaxValue))
            return GardenStallResult.Reject("Klient weźmie najwyżej " + GardenStall.PieceAccusative(tuning.Take(stall.pendingUnit, int.MaxValue)) + " naraz. Nic nie sprzedano.");
        if (fresh && IsKept(save, stall.pendingSpecies)) return GardenStallResult.Reject(KeptText + " Nic nie sprzedano.");
        if (fresh && Buyers(save, nowMs, tuning) < 1) return GardenStallResult.Reject(NoBuyerText(save, nowMs, tuning) + " Nic nie sprzedano.");
        var result = GardenStall.ConfirmPending(save, ruleFor, nowMs);
        if (fresh && result.committed) TakeBuyer(save, nowMs, tuning);
        return result;
    }

    sealed class Pick { public GardenStock stock; public GardenCropLot lot; public int unit, take, order; }

    /// <summary>
    /// Obsługa kolejki: każdy czekający klient kupuje z koszyka jedną partię — najcenniejszą (cena × sztuki do limitu).
    /// Albo zmienia koszyk i kolejkę, albo nic (pusty koszyk, pusta kolejka, stragan zamknięty, limit monet). Monet nie dodaje: wypłaca wołający.
    /// keepSpecies/keep: plony odłożone dla Haliny (najtańsze sztuki tego gatunku zostają w koszyku).
    /// Gatunki z rezerwą „Nie sprzedawaj” (GardenStallSave.keep) zostają w koszyku w całości.
    /// </summary>
    public static GardenStallSale SellBasket(UnityGardenSave save, Func<string, PlantRule> ruleFor, double nowMs, GardenStallTuning tuning = null,
        string keepSpecies = null, int keep = 0)
    {
        tuning ??= GardenStallTuning.Default;
        if (save == null || ruleFor == null) return new GardenStallSale(false, true, 0, 0, 0, 0, 0, 0, "Brak zapisu.");
        if (!GardenCultivationClock.ValidTimestamp(nowMs)) return new GardenStallSale(false, true, 0, 0, 0, 0, 0, 0, "Zegar gry jest niepoprawny. Spróbuj ponownie.");
        if (!Open(save)) return new GardenStallSale(false, false, 0, 0, 0, 0, 0, 0, ClosedText);
        var (buyers, at) = Peek(save, nowMs, tuning);
        // Ile sztuk każdej partii można sprzedać (po odłożeniu dla Haliny najtańszych sztuk).
        var left = new Dictionary<GardenCropLot, int>();
        var candidates = new List<Pick>();
        int order = 0, inventory = 0, held = 0;
        foreach (var stock in save.stock ?? Array.Empty<GardenStock>())
        {
            if (stock == null || stock.lots == null) continue;
            var rule = ruleFor(stock.species);
            if (rule == null) continue;
            if (IsKept(save, stock.species))
            {
                foreach (var lot in stock.lots) if (lot != null && lot.count > 0) { inventory += lot.count; held += lot.count; }
                continue;
            }
            var lots = new List<GardenCropLot>(stock.lots);
            lots.Sort((a, b) => GardenCropInventory.UnitPrice(rule, a).CompareTo(GardenCropInventory.UnitPrice(rule, b)));
            int reserve = stock.species == keepSpecies ? Math.Max(0, keep) : 0;
            foreach (var lot in lots)
            {
                if (lot == null || lot.count < 1) continue;
                inventory += lot.count;
                int kept = Math.Min(reserve, lot.count); reserve -= kept;
                left[lot] = lot.count - kept;
                candidates.Add(new Pick { stock = stock, lot = lot, unit = GardenCropInventory.UnitPrice(rule, lot), order = order++ });
            }
        }
        var plan = new List<Pick>();
        long total = 0; int pieces = 0;
        for (int buyer = 0; buyer < buyers; buyer++)
        {
            Pick best = null; long bestValue = 0;
            foreach (var c in candidates)
            {
                int take = tuning.Take(c.unit, left[c.lot]);
                if (take < 1) continue;
                long value = (long)c.unit * take;
                // Najcenniejsza partia; przy równej kwocie ta z większą liczbą sztuk (szybciej opróżnia koszyk).
                if (best == null || value > bestValue || value == bestValue && take > tuning.Take(best.unit, left[best.lot])) { best = c; bestValue = value; }
            }
            if (best == null) break;
            int count = tuning.Take(best.unit, left[best.lot]);
            left[best.lot] -= count;
            plan.Add(new Pick { stock = best.stock, lot = best.lot, unit = best.unit, take = count, order = best.order });
            total += bestValue; pieces += count;
        }
        int next = buyers >= Places(save, tuning) ? 0 : Math.Max(1, (int)Math.Ceiling((at + tuning.arrivalMinutes * MinuteMs - nowMs) / MinuteMs));
        if (plan.Count == 0)
        {
            string empty = inventory == 0 ? "Koszyk jest pusty. Najpierw zbierz dojrzałe kwiaty."
                : buyers < 1 ? "W kolejce nie ma teraz klientów. Następny przyjdzie za ok. " + next.ToString(CultureInfo.InvariantCulture) + " min."
                : held == inventory ? AllKeptText
                : "W koszyku nie ma nic do sprzedania.";
            return new GardenStallSale(false, false, 0, 0, 0, buyers, next, inventory, empty);
        }
        if (total > int.MaxValue - Math.Max(0, save.coins))
            return new GardenStallSale(false, true, 0, 0, 0, buyers, next, inventory, "Ta sprzedaż przekracza limit monet.");
        GardenStall.Ensure(save);
        foreach (var p in plan)
            if (!GardenCropInventory.Take(p.stock, p.lot.quality, p.lot.color, p.take)) throw new InvalidOperationException("Partia zniknęła w trakcie sprzedaży.");
        int remaining = buyers - plan.Count;
        save.stall.buyers = remaining;
        save.stall.buyersAtMs = at;
        int coins = (int)total, rest = inventory - pieces;
        int nextAfter = remaining >= Places(save, tuning) ? 0 : NextBuyerMinutes(save, nowMs, tuning);
        string text = "Klienci kupili " + GardenStall.PieceAccusative(pieces) + " za " + GardenTutorial.CoinAccusative(coins) + ".";
        if (rest > 0) text += " W koszyku zostało: " + rest.ToString(CultureInfo.InvariantCulture) + " szt.";
        if (remaining < 1) text += " Następny klient za ok. " + nextAfter.ToString(CultureInfo.InvariantCulture) + " min.";
        return new GardenStallSale(true, false, coins, pieces, plan.Count, remaining, nextAfter, rest, text);
    }

    /// <summary>
    /// Kolejka obsługiwana automatycznie (T14, Kacper 16.10 22:36): każdy klient w kolejce kupuje z koszyka, ale plony na bieżącą
    /// prośbę Haliny zostają (najtańsze sztuki jej gatunku). Gra woła to sama co chwilę i z przycisku „Sprzedaj”.
    /// </summary>
    public static GardenStallSale ServeQueue(UnityGardenSave save, Func<string, PlantRule> ruleFor, double nowMs, GardenStallTuning tuning = null)
    {
        var order = save?.neighborOrders?.current;
        bool reserve = order != null && !string.IsNullOrEmpty(order.itemId) && order.count > 0;
        return SellBasket(save, ruleFor, nowMs, tuning, reserve ? order.itemId : null, reserve ? order.count : 0);
    }
}
