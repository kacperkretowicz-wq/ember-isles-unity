using System;
using System.Globalization;

/// <summary>
/// Parcel from firstDay.js. It appears the local day after a finished new-profile tutorial.
/// An existing profile without the tutorial marker never receives this parcel.
/// Opening it once adds three daisy seeds and does not repeat after a reload or a clock change.
/// </summary>
public readonly struct GardenFirstDayStatus
{
    public readonly bool visible, opened, ready;
    public readonly string opensDay;
    public readonly int seedCount;
    public GardenFirstDayStatus(bool visible, bool opened, bool ready, string opensDay, int seedCount)
    {
        this.visible = visible; this.opened = opened; this.ready = ready; this.opensDay = opensDay; this.seedCount = seedCount;
    }
}

public static class GardenFirstDay
{
    public const string SeedSpecies = "daisy";
    public const int SeedCount = 3;

    public static bool ValidDay(string value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)) return false;
        return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) == value;
    }

    public static string Day(DateTime local) => local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static bool Reveal(UnityGardenSave save, DateTime local)
    {
        if (!FinishedTutorial(save)) return false;
        var tutorial = save.tutorial;
        string today = Day(local);
        if (!ValidDay(today)) return false;
        if (ValidDay(tutorial.firstDayRevealed)) return false;
        tutorial.firstDayRevealed = today;
        tutorial.firstDayOpened = null;
        return true;
    }

    public static GardenFirstDayStatus Status(UnityGardenSave save, DateTime local)
    {
        if (!FinishedTutorial(save)) return new GardenFirstDayStatus(false, false, false, null, SeedCount);
        string revealed = ValidDay(save.tutorial.firstDayRevealed) ? save.tutorial.firstDayRevealed : null;
        if (revealed == null) return new GardenFirstDayStatus(false, false, false, null, SeedCount);
        string opened = ValidDay(save.tutorial.firstDayOpened) && string.CompareOrdinal(save.tutorial.firstDayOpened, revealed) > 0
            ? save.tutorial.firstDayOpened : null;
        var next = DateTime.ParseExact(revealed, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(1);
        string opens = next.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        bool isOpen = opened != null;
        bool ready = !isOpen && ValidDay(Day(local)) && string.CompareOrdinal(Day(local), revealed) > 0;
        return new GardenFirstDayStatus(true, isOpen, ready, opens, SeedCount);
    }

    public static bool Open(UnityGardenSave save, DateTime local)
    {
        var status = Status(save, local);
        if (!status.visible || status.opened || !status.ready) return false;
        save.tutorial.firstDayOpened = Day(local);
        AddSeeds(save, SeedSpecies, SeedCount);
        return true;
    }

    public static string CardTitle => "Paczuszka od Pani Haliny";

    public static string CardBody(GardenFirstDayStatus status)
    {
        if (!status.visible) return "";
        if (status.opened) return "Nasiona są już w Twojej sakiewce. Niech pięknie zakwitną! — Pani Halina";
        if (status.ready) return "Dzień dobry, kochana! Zostawiłam Ci trzy nasiona stokrotki. Paczuszka poczeka, aż znajdziesz chwilę. — Pani Halina";
        string date = string.IsNullOrEmpty(status.opensDay) ? "" : status.opensDay.Substring(8, 2) + "." + status.opensDay.Substring(5, 2) + "." + status.opensDay.Substring(0, 4);
        return "Na dziś już pięknie się spisałaś. Paczuszkę otworzysz jutro rano (" + date + "). W środku czekają trzy nasiona stokrotki. — Pani Halina";
    }

    static bool FinishedTutorial(UnityGardenSave save) =>
        GardenTutorial.IsNewProfile(save) && GardenTutorial.Done(save);

    static void AddSeeds(UnityGardenSave save, string species, int count)
    {
        GardenCropInventory.Ensure(save);
        GardenStock stock = null;
        foreach (var existing in save.stock) if (existing != null && existing.species == species) { stock = existing; break; }
        if (stock == null)
        {
            stock = new GardenStock { species = species, lots = Array.Empty<GardenCropLot>(), lotsInitialized = true };
            Array.Resize(ref save.stock, save.stock.Length + 1);
            save.stock[^1] = stock;
        }
        GardenCropInventory.Ensure(stock);
        stock.seeds = (int)Math.Min(int.MaxValue, (long)stock.seeds + count);
    }
}
