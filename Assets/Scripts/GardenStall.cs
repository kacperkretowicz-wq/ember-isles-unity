using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Basic stall for version 1.0: one chosen lot, catalog price, confirm or cancel.
/// Buyers at the stall (how many lots, how many pieces per lot) live in GardenStallDemand; the game opens and confirms
/// lots through GardenStallDemand.OpenLot/ConfirmLot. The customer premium, tips, stall looks, news and the bazaar stay later.
/// A plain daisy therefore pays the rule price (2 coins), never the board prices 150 or 300.
/// The tutorial sale is the quest. Its flag is stored once and is not paid again after reload.
/// This type does not spawn a player character.
/// </summary>
[Serializable]
public sealed class GardenStallSave
{
    public string pendingOperationId;
    public string pendingSpecies;
    public string pendingQuality;
    public string pendingColor;
    public int pendingCount;
    public int pendingUnit;
    public bool pendingTutorial;
    public int nextOperation = 1;
    public GardenStallReceipt[] receipts;
    // Kupcy przy straganie (GardenStallDemand): ilu czeka i od kiedy liczy się dojście następnego.
    // −1 = zapis sprzed strojenia straganu albo nowy profil: stragan pełny (tylu kupców, ile miejsc).
    public int buyers = -1;
    public double buyersAtMs;
    // Rezerwa „Nie sprzedawaj” z panelu straganu (T14): gatunki, których żaden klient nie kupi. Starszy zapis = brak rezerw.
    public string[] keep;
}

[Serializable]
public sealed class GardenStallReceipt
{
    public string operationId;
    public string outcome;
    public int coins;
    public int count;
    public string species;
    public string quality;
    public string color;
}

public readonly struct GardenStallResult
{
    public readonly bool ready, committed, duplicate, rejected, changed;
    public readonly int coins, count, unit;
    public readonly string operationId, message;

    public GardenStallResult(bool ready, bool committed, bool duplicate, bool rejected, bool changed,
        int coins, int count, int unit, string operationId, string message)
    {
        this.ready = ready; this.committed = committed; this.duplicate = duplicate; this.rejected = rejected;
        this.changed = changed; this.coins = coins; this.count = count; this.unit = unit;
        this.operationId = operationId; this.message = message;
    }

    public static GardenStallResult Reject(string message) =>
        new GardenStallResult(false, false, false, true, false, 0, 0, 0, null, message);
}

public static class GardenStall
{
    public const bool SpawnsPlayerAvatar = false;
    const int ReceiptLimit = 64;

    public static void Ensure(UnityGardenSave save)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        if (save.stall == null) save.stall = new GardenStallSave();
        if (save.stall.receipts == null) save.stall.receipts = Array.Empty<GardenStallReceipt>();
        if (save.stall.nextOperation < 1) save.stall.nextOperation = 1;
    }

    public static int CatalogUnit(PlantRule rule, string quality)
    {
        if (rule == null || rule.productPrice < 0 || !GardenCropInventory.KnownQuality(quality)) return 0;
        return (int)GardenCultivationRules.ItemUnitPrice(rule.productPrice, quality);
    }

    public static string PieceAccusative(int count)
    {
        int n = Math.Abs(count);
        int mod10 = n % 10, mod100 = n % 100;
        string word = n == 1 ? "sztukę"
            : mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14) ? "sztuki"
            : "sztuk";
        return count.ToString(CultureInfo.InvariantCulture) + " " + word;
    }

    public static GardenStallResult Quote(PlantRule rule, string quality, int count)
    {
        int unit = CatalogUnit(rule, quality);
        if (unit < 1 || count < 1) return GardenStallResult.Reject("Tej partii nie ma w cenniku.");
        if ((long)unit * count > int.MaxValue) return GardenStallResult.Reject("Ta sprzedaż przekracza limit monet.");
        int total = unit * count;
        return new GardenStallResult(true, false, false, false, false, total, count, unit, null,
            GardenTutorial.CoinPhrase(total));
    }

    public static GardenStallResult PrepareTutorialOffer(UnityGardenSave save, Func<string, PlantRule> ruleFor, double nowMs)
    {
        if (save?.tutorial == null || save.tutorial.saleClaimed || save.tutorial.step != "sell" || !save.tutorial.customerWaiting)
            return GardenStallResult.Reject("Na straganie nie ma jeszcze klientki.");
        Ensure(save);
        var preview = GardenTutorial.Preview(save);
        if (!preview.ready || preview.count < 1 || preview.unitCoins < 1)
            return GardenStallResult.Reject("Na straganie nie ma jeszcze klientki.");
        var rule = ruleFor?.Invoke(preview.species);
        int unit = CatalogUnit(rule, preview.quality);
        if (unit != preview.unitCoins) return GardenStallResult.Reject("Cena z cennika się nie zgadza. Nic nie sprzedano.");
        string color = GardenCropSelection.EmptyColor(save.tutorial.customerColor);
        var stall = save.stall;
        if (SameOffer(stall, preview.species, preview.quality, color, preview.count, unit, true))
            return new GardenStallResult(true, false, false, false, false, preview.totalCoins, preview.count, unit, stall.pendingOperationId, null);
        if (!string.IsNullOrEmpty(stall.pendingOperationId)) Remember(stall, stall.pendingOperationId, "cancelled", 0, stall.pendingCount, stall.pendingSpecies, stall.pendingQuality, stall.pendingColor);
        stall.pendingOperationId = Allocate(stall);
        stall.pendingSpecies = preview.species;
        stall.pendingQuality = preview.quality;
        stall.pendingColor = color;
        stall.pendingCount = preview.count;
        stall.pendingUnit = unit;
        stall.pendingTutorial = true;
        return new GardenStallResult(true, false, false, false, true, preview.totalCoins, preview.count, unit, stall.pendingOperationId, null);
    }

    public static GardenStallResult OpenLot(UnityGardenSave save, PlantRule rule, string quality, string color, int count)
    {
        if (save == null) return GardenStallResult.Reject("Brak zapisu.");
        Ensure(save);
        if (!string.IsNullOrEmpty(save.stall.pendingOperationId))
            return GardenStallResult.Reject("Dokończ albo anuluj otwartą sprzedaż.");
        var quote = Quote(rule, quality, count);
        if (quote.rejected) return quote;
        if (save.coins > int.MaxValue - quote.coins) return GardenStallResult.Reject("Ta sprzedaż przekracza limit monet.");
        color = GardenCropSelection.EmptyColor(color);
        var lot = GardenCropInventory.FindLot(FindStock(save, rule.id), new GardenCropSelection(rule.id, quality, color));
        if (lot == null || lot.count < count) return GardenStallResult.Reject("W koszyku nie ma już tej partii.");
        var stall = save.stall;
        stall.pendingOperationId = Allocate(stall);
        stall.pendingSpecies = rule.id;
        stall.pendingQuality = quality;
        stall.pendingColor = color;
        stall.pendingCount = count;
        stall.pendingUnit = quote.unit;
        stall.pendingTutorial = false;
        return new GardenStallResult(true, false, false, false, true, quote.coins, count, quote.unit, stall.pendingOperationId,
            "Ilość: " + count.ToString(CultureInfo.InvariantCulture) + "\nKwota: " + GardenTutorial.CoinPhrase(quote.coins));
    }

    public static GardenStallResult ConfirmPending(UnityGardenSave save, Func<string, PlantRule> ruleFor, double nowMs)
    {
        if (save == null) return GardenStallResult.Reject("Brak zapisu.");
        Ensure(save);
        var stall = save.stall;
        if (string.IsNullOrEmpty(stall.pendingOperationId))
            return GardenStallResult.Reject("Najpierw sprawdź ilość i kwotę. Nic nie sprzedano.");
        var prior = Find(stall, stall.pendingOperationId);
        if (prior != null && prior.outcome == "committed")
            return new GardenStallResult(false, false, true, false, false, 0, prior.count, 0, prior.operationId, "Ta sprzedaż jest już policzona.");
        if (prior != null)
            return GardenStallResult.Reject("Ta próba sprzedaży została anulowana. Nic nie sprzedano.");
        bool tutorial = stall.pendingTutorial;
        if (tutorial && save.tutorial != null && save.tutorial.saleClaimed)
        {
            Remember(stall, stall.pendingOperationId, "cancelled", 0, stall.pendingCount, stall.pendingSpecies, stall.pendingQuality, stall.pendingColor);
            ClearPending(stall);
            return new GardenStallResult(false, false, false, true, true, 0, 0, 0, null, "Ta nagroda jest już odebrana.");
        }
        var rule = ruleFor?.Invoke(stall.pendingSpecies);
        int unit = CatalogUnit(rule, stall.pendingQuality);
        if (unit < 1 || unit != stall.pendingUnit || stall.pendingCount < 1)
            return GardenStallResult.Reject("Cena z cennika się nie zgadza. Nic nie sprzedano.");
        long total = (long)stall.pendingUnit * stall.pendingCount;
        if (total < 1 || total > int.MaxValue || save.coins > int.MaxValue - total)
            return GardenStallResult.Reject("Ta sprzedaż przekracza limit monet.");
        var stock = FindStock(save, stall.pendingSpecies);
        if (stock == null || !GardenCropInventory.Take(stock, stall.pendingQuality, stall.pendingColor, stall.pendingCount))
            return GardenStallResult.Reject("W koszyku nie ma już tej partii.");
        int paid = (int)total;
        int sold = stall.pendingCount;
        string operationId = stall.pendingOperationId;
        string species = stall.pendingSpecies;
        string quality = stall.pendingQuality;
        string color = stall.pendingColor;
        save.coins += paid;
        Remember(stall, operationId, "committed", paid, sold, species, quality, color);
        ClearPending(stall);
        if (tutorial && save.tutorial != null)
        {
            save.tutorial.saleClaimed = true;
            save.tutorial.customerWaiting = false;
            if (!GardenTutorial.Advance(save, "sell", nowMs) && save.tutorial.step == "sell")
            {
                save.tutorial.step = "done";
                save.tutorial.completedAtMs = nowMs;
            }
        }
        return new GardenStallResult(false, true, false, false, true, paid, sold, unit, operationId, PaidMessage(tutorial, sold, paid));
    }

    public static GardenStallResult CancelPending(UnityGardenSave save)
    {
        if (save == null) return GardenStallResult.Reject("Brak zapisu.");
        Ensure(save);
        var stall = save.stall;
        if (string.IsNullOrEmpty(stall.pendingOperationId))
            return GardenStallResult.Reject("Nie ma otwartej sprzedaży.");
        if (Find(stall, stall.pendingOperationId) == null)
            Remember(stall, stall.pendingOperationId, "cancelled", 0, stall.pendingCount, stall.pendingSpecies, stall.pendingQuality, stall.pendingColor);
        ClearPending(stall);
        return new GardenStallResult(false, false, false, false, true, 0, 0, 0, null, "Sprzedaż anulowana. Plony zostały w koszyku.");
    }

    /// <summary>Czy ta operacja jest już rozliczona (sprzedana albo anulowana).</summary>
    public static bool HasReceipt(UnityGardenSave save, string operationId) => Find(save?.stall, operationId) != null;

    static bool SameOffer(GardenStallSave stall, string species, string quality, string color, int count, int unit, bool tutorial) =>
        !string.IsNullOrEmpty(stall.pendingOperationId) && stall.pendingTutorial == tutorial && stall.pendingSpecies == species
        && stall.pendingQuality == quality && GardenCropSelection.EmptyColor(stall.pendingColor) == color
        && stall.pendingCount == count && stall.pendingUnit == unit;

    static string PaidMessage(bool tutorial, int count, int coins)
    {
        string text = PieceAccusative(count) + " za " + GardenTutorial.CoinAccusative(coins) + ".";
        return tutorial ? "Basia zza płotu kupiła " + text : "Sprzedano " + text;
    }

    static GardenStock FindStock(UnityGardenSave save, string species)
    {
        if (save?.stock == null || string.IsNullOrEmpty(species)) return null;
        foreach (var stock in save.stock) if (stock != null && stock.species == species) return stock;
        return null;
    }

    static GardenStallReceipt Find(GardenStallSave stall, string operationId)
    {
        if (stall?.receipts == null || string.IsNullOrEmpty(operationId)) return null;
        foreach (var receipt in stall.receipts)
            if (receipt != null && receipt.operationId == operationId) return receipt;
        return null;
    }

    static void Remember(GardenStallSave stall, string operationId, string outcome, int coins, int count, string species, string quality, string color)
    {
        if (string.IsNullOrEmpty(operationId) || Find(stall, operationId) != null) return;
        var list = new List<GardenStallReceipt>(stall.receipts ?? Array.Empty<GardenStallReceipt>());
        list.Add(new GardenStallReceipt
        {
            operationId = operationId, outcome = outcome, coins = coins, count = count,
            species = species, quality = quality, color = color
        });
        while (list.Count > ReceiptLimit)
        {
            int cancelled = list.FindIndex(item => item != null && item.outcome == "cancelled");
            if (cancelled < 0) break;
            list.RemoveAt(cancelled);
        }
        stall.receipts = list.ToArray();
    }

    static void ClearPending(GardenStallSave stall)
    {
        stall.pendingOperationId = null;
        stall.pendingSpecies = null;
        stall.pendingQuality = null;
        stall.pendingColor = null;
        stall.pendingCount = 0;
        stall.pendingUnit = 0;
        stall.pendingTutorial = false;
    }

    static string Allocate(GardenStallSave stall)
    {
        if (stall.nextOperation < 1 || stall.nextOperation == int.MaxValue) stall.nextOperation = 1;
        int id = stall.nextOperation++;
        return "stall-" + id.ToString(CultureInfo.InvariantCulture);
    }
}
