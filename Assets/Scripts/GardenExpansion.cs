using System;
using UnityEngine;

/// <summary>
/// Original ground-bed expansion: six initial beds, pairs up to 24 on the first parcel.
/// NativeGarden owns scene creation and save state; this component owns offer and purchase rules.
/// </summary>
public sealed class GardenExpansion : MonoBehaviour
{
    public NativeGarden garden;
    public GardenLayoutData sourceSlots;
    public event Action Changed;

    bool expanding;
    public string LastResult { get; private set; } = string.Empty;
    public int Count => garden != null && garden.beds != null ? garden.beds.Length : 0;
    // Later-parcel positions are retained in the source asset, but are not granted without land purchase.
    public int Capacity => sourceSlots != null && sourceSlots.IsValid ? sourceSlots.plotMax : 0;
    public int Price => ExpansionPrice(Count);
    // T24: kolejna para od stopnia Mądrości (GardenEconomyModel.PlotPairLevel). Cena bez zmian.
    public int RequiredLevel => RequiredLevelFor(Count);
    public static int RequiredLevelFor(int currentCount) => GardenEconomyModel.PlotPairLevel(currentCount);

    public static int ExpansionPrice(int currentCount)
    {
        // Algebraically identical to 40 + max(0, currentCount - PLOT_START) / PLOT_STEP * 40.
        return (int)Math.Min(int.MaxValue, 40L + Math.Max(0L, (long)currentCount - 6) * 20L);
    }

    public bool CanExpand => FailureReason() == string.Empty;

    string FailureReason()
    {
        if (garden == null || garden.state == null || sourceSlots == null || !sourceSlots.IsValid)
            return "Rozbudowa nie ma poprawnego układu źródłowego.";
        if (expanding || garden.IsWorking) return "Poczekaj, aż pielęgnacja rabatki się zakończy.";
        if (Count < sourceSlots.plotStart || garden.state.plants == null || garden.state.plants.Length != Count)
            return "Stan ogrodu nie odpowiada rzeczywistym rabatkom.";
        if (Count + sourceSlots.plotStep > Capacity) return "Ta działka ma już wszystkie 24 rabatki.";
        if (garden.WisdomLevel < RequiredLevel) return "Kolejną parę rabatek przygotujesz na stopniu " + RequiredLevel + " Mądrości.";
        if (garden.state.coins < Price) return "Brakuje " + (Price - garden.state.coins) + " monet na dwie rabatki.";
        return string.Empty;
    }

    public bool TryGetNextSlots(out GardenPlotSlot[] slots)
    {
        slots = null;
        if (sourceSlots == null || !sourceSlots.IsValid || Count < sourceSlots.plotStart || Count + sourceSlots.plotStep > Capacity) return false;
        slots = new GardenPlotSlot[sourceSlots.plotStep];
        Array.Copy(sourceSlots.slots, Count, slots, 0, slots.Length);
        return true;
    }

    public bool Expand()
    {
        LastResult = FailureReason();
        if (LastResult.Length != 0 || !TryGetNextSlots(out var slots)) return false;
        int price = Price;
        expanding = true;
        try
        {
            // AddPlotPair must create both real beds and their plant states atomically.
            // Failed creation leaves currency and source story requirements untouched.
            if (!garden.AddPlotPair(slots))
            {
                LastResult = "Nie udało się przygotować nowych rabatek.";
                return false;
            }
            garden.state.coins -= price;
            garden.story?.Record("plots", slots.Length);
            garden.RefreshState();
            LastResult = "Dodano dwie puste rabatki za " + price + " monet. Ogród ma teraz " + Count + " rabatek.";
            Changed?.Invoke();
            return true;
        }
        finally { expanding = false; }
    }
}
