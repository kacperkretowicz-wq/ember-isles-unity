using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[Serializable]
public sealed class GardenNeighborOrder
{
    public int id;
    public string kind = "plant", itemId, wish;
    public int count, reward;
    public double createdAt;
}

[Serializable]
public sealed class GardenNeighborOrderState
{
    public GardenNeighborOrder current;
    public int done, seq;
    // Prezenty Haliny (historia). Od schema 7 każdy prezent jest też ozdobą w schowku „Urządź” (GardenDecor.AddGift / Ensure).
    public string[] giftIds = Array.Empty<string>();
    // Schema 6: po oddaniu prośby Halina odpoczywa do tej chwili (GardenNeighborOrderRules). 0 = prośba może przyjść od razu.
    public double restUntilMs;
}

/// <summary>
/// Original voluntary, timeless Halina order from core/garden/orders.js.
/// Currently supports the six migrated flower species. Rewards use source plain prices;
/// fulfillment accepts every quality and consumes the cheapest actual crop lots first.
/// No deadline, friendship bonus, or pretend decoration placement is added.
/// Change from the source (MODEL_ODBLOKOWAN.md §6): after a fulfilled order Halina rests
/// GardenNeighborOrderRules.RestMinutes before the next one; swapping stays free.
/// </summary>
public sealed class GardenNeighborOrders : MonoBehaviour
{
    public NativeGarden garden;
    public event Action Changed;
    public string LastGift { get; private set; }

    public const int GiftEvery = GardenNeighborOrderRules.GiftEvery;
    static readonly string[] Wishes = {
        "na stół dla wnuków", "do wazonu w kuchni", "dla koleżanki z klubu",
        "na parapet", "na niedzielę", "dla sąsiada z naprzeciwka"
    };
    // Source PLANT_IDS is Object.keys(PLANTS), not the Unity bed ordering.
    static readonly string[] SourceFlowerOrder = { "daisy", "pansy", "sunflower", "tulip", "lavender", "rose" };
    bool Ready => garden != null && garden.state != null && garden.state.plants != null && garden.beds != null;

    public GardenNeighborOrder Current
    {
        get { Ensure(); return Ready ? garden.state.neighborOrders.current : null; }
    }

    public GardenNeighborOrderState Orders
    {
        get { Ensure(); return Ready ? garden.state.neighborOrders : null; }
    }

    public void Ensure(double nowMs = -1)
    {
        if (!Ready) return;
        var orders = garden.state.neighborOrders ?? (garden.state.neighborOrders = new GardenNeighborOrderState());
        // Unity serialization has no null for classes: the scene and JsonUtility restore a missing order
        // as an empty one (id 0, no item). Reading it would create a stock without a species, which
        // GardenSaveRepository rejects on every later save. Treat it as no order.
        if (orders.current != null && (orders.current.id < 1 || string.IsNullOrEmpty(orders.current.itemId))) orders.current = null;
        orders.done = Math.Max(0, orders.done);
        orders.seq = Math.Max(orders.seq, orders.current?.id ?? 0);
        orders.seq = Math.Max(0, orders.seq);
        if (orders.giftIds == null) orders.giftIds = Array.Empty<string>();
        if (orders.current == null && !GardenNeighborOrderRules.Resting(orders, nowMs < 0 ? NowMs() : nowMs)) New(nowMs);
    }

    public bool Resting(double nowMs = -1) => Ready && garden.state.neighborOrders != null && garden.state.neighborOrders.current == null
        && GardenNeighborOrderRules.Resting(garden.state.neighborOrders, nowMs < 0 ? NowMs() : nowMs);
    public string RestText(double nowMs = -1) => Ready ? GardenNeighborOrderRules.RestText(garden.state.neighborOrders, nowMs < 0 ? NowMs() : nowMs) : "";

    public GardenNeighborOrder New(double nowMs = -1)
    {
        if (!Ready) return null;
        var orders = garden.state.neighborOrders ?? (garden.state.neighborOrders = new GardenNeighborOrderState());
        var pool = KnownFlowers();
        if (pool.Count == 0 || orders.seq == int.MaxValue) return null;
        orders.seq = Math.Max(0, orders.seq) + 1;
        string randomKey = garden.state.seed.ToString(CultureInfo.InvariantCulture) + ":order:" + orders.seq.ToString(CultureInfo.InvariantCulture);
        var rng = new EmberGardenRng(EmberGardenRng.HashString(randomKey));
        double remaining = rng.Next() * pool.Count * 3;
        PlantRule pick = pool[0];
        foreach (var flower in pool)
        {
            remaining -= 3;
            if (remaining <= 0) { pick = flower; break; }
        }
        int count = rng.Int(2, 3);
        int reward = GardenNeighborOrderRules.Reward(pick, count);
        orders.current = new GardenNeighborOrder {
            id = orders.seq, itemId = pick.id, count = count, reward = reward,
            wish = rng.Pick(Wishes), createdAt = nowMs < 0 ? NowMs() : nowMs
        };
        return orders.current;
    }

    List<PlantRule> KnownFlowers()
    {
        var pool = new List<PlantRule>();
        foreach (string id in SourceFlowerOrder)
        {
            bool known = garden.CanGrowSpecies(id);
            if (!known) continue;
            var rule=garden.RuleForSpecies(id);if(rule!=null)pool.Add(rule);
        }
        return pool;
    }

    public GardenNeighborOrder Swap(double nowMs = -1)
    {
        Ensure(nowMs);
        // W czasie odpoczynku nie ma prośby do wymiany — wymiana nie skraca odpoczynku.
        if (!Ready || garden.state.neighborOrders.current == null) { if (garden != null) garden.Status(RestText(nowMs)); return null; }
        var next = New(nowMs);
        if (next == null) return null;
        LastGift = null;
        garden.RefreshState();
        garden.Status("Nowa prośba Haliny. Możesz ją wymienić bez kosztu i kary.");
        Changed?.Invoke();
        return next;
    }

    public int Have()
    {
        var order = Current;
        if (order == null) return 0;
        return garden.InventoryCount(order.itemId);
    }

    public bool CanFulfill()
    {
        var order = Current;
        return order != null && order.kind == "plant" && order.count > 0 && Have() >= order.count;
    }

    public bool Fulfill(double nowMs = -1)
    {
        if (!CanFulfill())
        {
            if (garden != null) garden.Status("Zbierz kwiaty dla Haliny. Ta prośba nie ma terminu.");
            return false;
        }
        var orders = garden.state.neighborOrders;
        var finished = orders.current;
        if(!garden.ConsumeProducts(finished.itemId,finished.count))return false;
        orders.done++;
        garden.AddCarePoints(GardenEconomyModel.OrderWisdom(garden.RuleForSpecies(finished.itemId), finished.count));
        LastGift = GardenNeighborOrderRules.GiftFor(orders.done);
        if (LastGift != null)
        {
            var owned = new List<string>(orders.giftIds ?? Array.Empty<string>()) { LastGift };
            orders.giftIds = owned.ToArray();
            GardenDecor.Ensure(garden.state);
            GardenDecor.AddGift(garden.state, LastGift, nowMs < 0 ? NowMs() : nowMs);
        }
        orders.current = null;
        GardenNeighborOrderRules.BeginRest(orders, nowMs < 0 ? NowMs() : nowMs);
        garden.story?.Record("order", 1);
        // Save new order and consumed stock before starting visual coin flights.
        garden.RefreshState();
        garden.Reward(garden.halina != null ? garden.halina.position : garden.transform.position, finished.reward);
        garden.Status("Dziękuję! Halina zapłaciła " + finished.reward + " monet." +
            (LastGift == null ? "" : " Prezent czeka w schowku „Urządź”: " + GiftName(LastGift) + "."));
        Changed?.Invoke();
        return true;
    }

    public string ItemName()
    {
        var order = Current;
        return order == null ? "" : ProductName(order.itemId);
    }

    public string Text()
    {
        var order = Current;
        return order == null ? "" : order.count + " × " + ProductName(order.itemId).ToLowerInvariant() + " " + order.wish;
    }

    public static string ProductName(string id)
    {
        return id switch {
            "daisy" => "Bukiet stokrotek", "pansy" => "Bukiet bratków", "sunflower" => "Głowa słonecznika",
            "tulip" => "Bukiet tulipanów", "lavender" => "Wiązka lawendy", "rose" => "Płatki różane", _ => id
        };
    }

    public static string GiftName(string id)
    {
        return id switch { "can" => "konewka", "planter" => "donica", "lantern" => "latarenka", "feeder" => "karmnik", _ => id };
    }

    static double NowMs() => (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
}
