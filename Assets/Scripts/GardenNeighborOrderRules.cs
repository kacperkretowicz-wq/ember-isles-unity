using System;

/// <summary>
/// Rytm próśb Haliny (Docs/Plan/MODEL_ODBLOKOWAN.md §6). Sama prośba i nagroda jak w źródle orders.js:
/// round(cena × liczba × 1,6) + 2. Zmiana względem źródła: po oddaniu prośby Halina odpoczywa RestMinutes
/// (zegar ścienny — czas offline się liczy, prośba czeka na gracza po powrocie). Bez odpoczynku Halina była
/// nieograniczonym ujściem plonów po 1,6× ceny (SYMULACJA_TEMPO.md: 54% przychodu przy kolejce klientek).
/// Czysta logika — używa jej GardenNeighborOrders i symulator rdzenia.
/// </summary>
public static class GardenNeighborOrderRules
{
    // Założenie strojone symulacją 7 dni (Docs/Tests/SYMULACJA_ODBLOKOWANIA.md).
    public const double RestMinutes = 45;
    public const double MinuteMs = 60000;

    // JavaScript Math.round dla dodatnich kwot zaokrągla połówki w górę.
    public static int Reward(PlantRule rule, int count) =>
        (int)Math.Min(int.MaxValue, Math.Floor(Math.Max(1, rule?.productPrice ?? 1) * (double)Math.Max(0, count) * 1.6 + .5) + 2);

    /// <summary>Czy Halina jeszcze odpoczywa. Zegar cofnięty po oddaniu prośby nie wydłuża odpoczynku ponad jeden okres.</summary>
    public static bool Resting(GardenNeighborOrderState orders, double nowMs, double restMinutes = RestMinutes)
    {
        if (orders == null || !(orders.restUntilMs > nowMs)) return false;
        double longest = nowMs + Math.Max(0, restMinutes) * MinuteMs;
        if (orders.restUntilMs > longest) orders.restUntilMs = longest;
        return orders.restUntilMs > nowMs;
    }

    public static void BeginRest(GardenNeighborOrderState orders, double nowMs, double restMinutes = RestMinutes)
    {
        if (orders == null) return;
        orders.restUntilMs = restMinutes > 0 && GardenCultivationClock.ValidTimestamp(nowMs) ? Math.Min(GardenCultivationClock.MaxTimestampMs, nowMs + restMinutes * MinuteMs) : 0;
    }

    // Prezent co GiftEvery-tą prośbę (orders.js): konewka, donica, latarenka, karmnik — po kolei. Trafia do schowka „Urządź” (GardenDecor.AddGift).
    public const int GiftEvery = 3;
    public static readonly string[] Gifts = { "can", "planter", "lantern", "feeder" };
    public static string GiftFor(int done) => done > 0 && done % GiftEvery == 0 ? Gifts[(done / GiftEvery - 1) % Gifts.Length] : null;

    public static int RemainingMinutes(GardenNeighborOrderState orders, double nowMs) =>
        orders == null || !(orders.restUntilMs > nowMs) ? 0 : (int)Math.Ceiling((orders.restUntilMs - nowMs) / MinuteMs);

    public static string RestText(GardenNeighborOrderState orders, double nowMs)
    {
        int minutes = RemainingMinutes(orders, nowMs);
        return minutes <= 0 ? "Halina zaraz przyjdzie z nową prośbą." : "Halina odpoczywa. Nowa prośba za ok. " + minutes + " min.";
    }
}
