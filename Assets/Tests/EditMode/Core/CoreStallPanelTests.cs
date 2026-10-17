using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // T14: panel placu targowego (Docs/Plan/SPEC_T14_PANEL_STRAGANU.md §11 „Logika”). Czysta logika panelu
    // (GardenStallPanelModel) i operacje na zapisie (GardenStallPanelHost) — te same ścieżki, których używa widok w grze.
    public class CoreStallPanelTests
    {
        const double Minute = 60000d;
        static object Today => G.StaticField("GardenMapBuild", "Today");

        // Gatunki gruntowe w kolejności katalogu sceny (jak NativeGarden.SupportedGroundSpecies).
        static string[] GroundSpecies => File.ReadAllLines(G.ProjectFile("Assets/Data/GardenSpeciesCatalog.asset"))
            .Where(line => line.StartsWith("      id: ", StringComparison.Ordinal)).Select(line => line.Trim().Substring(4).Trim())
            .Where(id => { var unlock = G.Call("GardenProgressionRules", "Species", id); return unlock != null && G.Get<bool>(unlock, "supportedGround"); })
            .ToArray();

        // Profil po samouczku z odkrytymi gatunkami startu.
        static object Played(int coins)
        {
            var save = Saves.EmptyStart();
            G.Call("GardenProgressionRules", "Ensure", save);
            G.Call("GardenTutorial", "Skip", save, Saves.Now);
            G.Set(save, "coins", coins);
            return save;
        }

        static void Own(object save, string id)
        {
            G.Call("GardenMapUnlocks", "Ensure", save);
            var purchase = G.New("GardenMapPurchase");
            G.Set(purchase, "id", id); G.Set(purchase, "atMs", Saves.Now - 1000 * Minute); G.Set(purchase, "coins", 0);
            var list = G.Items(G.Get(G.Get(save, "map"), "bought")).ToList(); list.Add(purchase);
            G.Set(G.Get(save, "map"), "bought", G.Arr("GardenMapPurchase", list.ToArray()));
        }

        static object Host(object save, string[] species = null, double at = Saves.Now) =>
            G.New("GardenStallPanelHost", save, Rules.Lookup(), species ?? GroundSpecies, at);

        static object Snap(object host, string section = "Sell") =>
            G.CallOn(host, "Snapshot", Enum.Parse(G.T("GardenStallPanelSection"), section));

        static object[] Tiles(object snap) => G.Items(G.Get(snap, "tiles"));
        static object Tile(object snap, string id) => Tiles(snap).Single(t => G.Get<string>(t, "species") == id);
        static string State(object tile) => G.Get(tile, "state").ToString();
        static object[] Rows(object snap) => G.Items(G.Get(snap, "rows"));
        static int Seeds(object save, string id) => (int)G.Call("GardenStallPanelModel", "SeedCount", save, id);
        static int Price(string id) => Rules.Int(id, "seedPrice");
        static string Last(object host) => G.Get<string>(host, "LastMessage");

        [Test]
        public void SeedTilesShowBuyableNoCoinsLockedQueuedAndSpecialStates()
        {
            var save = Played(3);
            string[] ids = { "daisy", "radish", "lettuce", "rose", "tulip", "mint", "orchid", "damask_rose", "sun_rose" };
            var snap = Snap(Host(save, ids), "Buy");
            Assert.That(Tiles(snap).Select(t => G.Get<string>(t, "species")), Is.EqualTo(ids), "kolejność katalogu, każdy gatunek raz");
            var daisy = Tile(snap, "daisy");
            Assert.That((State(daisy), G.Get<string>(daisy, "label"), G.Get<int>(daisy, "price")), Is.EqualTo(("Buyable", "Za darmo", 0)));
            // Rzodkiewka: próg spełniony (0 zbiorów), ale jeszcze nieodkryta — czeka w kolejce odkryć (tempo T24).
            var radish = Tile(snap, "radish");
            Assert.That((State(radish), G.Get<string>(radish, "label")), Is.EqualTo(("Queued", "Wkrótce")));
            Assert.That(G.Get<string>(radish, "hint"), Is.EqualTo("Ten gatunek już czeka w kolejce odkryć · pojawi się za kilka minut."));
            // Sałata: próg zbiorów nie spełniony (stopień 1) — kłódka i krótki podpis w pasku ceny, pełny warunek w podpowiedzi.
            var lettuce = Tile(snap, "lettuce");
            int need = G.Get<int>(G.Call("GardenProgressionRules", "EffectiveSpecies", "lettuce"), "harvests");
            Assert.That(State(lettuce), Is.EqualTo("Locked"));
            Assert.That(G.Get<string>(lettuce, "label"), Is.EqualTo(need + " " + (string)G.Call("GardenStallPanelModel", "Plural", need, "zbiór", "zbiory", "zbiorów")));
            Assert.That(G.Get<string>(lettuce, "hint"), Does.StartWith("Jeszcze " + need + " "));
            // Mięta wymaga stopnia: podpis „Stopień N”.
            int mintLevel = G.Get<int>(G.Call("GardenProgressionRules", "EffectiveSpecies", "mint"), "level");
            Assume.That(mintLevel, Is.GreaterThan(1));
            Assert.That((State(Tile(snap, "mint")), G.Get<string>(Tile(snap, "mint"), "label")), Is.EqualTo(("Locked", "Stopień " + mintLevel)));
            // Róża i tulipan odkryte od startu: przy 3 monetach brakuje monet (bez oferty płatnej).
            foreach (var id in new[] { "rose", "tulip" })
            {
                var tile = Tile(snap, id);
                Assert.That(State(tile), Is.EqualTo(Price(id) > 3 ? "NoCoins" : "Buyable"), id);
                if (Price(id) <= 3) continue;
                Assert.That(G.Get<string>(tile, "label"), Is.EqualTo(Price(id).ToString()), id + ": na pasku sama cena z cennika");
                int missing = Price(id) - 3;
                Assert.That(G.Get<string>(tile, "hint"), Is.EqualTo("Brakuje " + missing + (missing == 1 ? " monety." : " monet.")), id);
                Assert.That(G.Get<string>(tile, "accessibility"), Does.Contain("brakuje " + missing), id);
            }
            Assert.That((State(Tile(snap, "orchid")), G.Get<string>(Tile(snap, "orchid"), "label")), Is.EqualTo(("Greenhouse", "Szklarnia")));
            Assert.That((State(Tile(snap, "damask_rose")), G.Get<string>(Tile(snap, "damask_rose"), "label")), Is.EqualTo(("Dew", "Rosa")));
            Assert.That((State(Tile(snap, "sun_rose")), G.Get<string>(Tile(snap, "sun_rose"), "label")), Is.EqualTo(("Story", "Opowieść")));
            foreach (var tile in Tiles(snap))
                foreach (var text in new[] { "label", "hint", "accessibility" }.Select(f => G.Get<string>(tile, f) ?? ""))
                    Assert.That(text, Does.Not.Contain("150").And.Not.Contain("300"), "ceny z planszy nie trafiają do panelu (D11)");
            // Pełny katalog gruntowy: 30 gatunków, każdy ma stan, nikt bez nazwy.
            var all = Tiles(Snap(Host(save), "Buy"));
            Assert.That(all.Length, Is.EqualTo(GroundSpecies.Length));
            Assert.That(all.All(t => !string.IsNullOrEmpty(G.Get<string>(t, "name")) && !string.IsNullOrEmpty(G.Get<string>(t, "label"))), Is.True);
        }

        [Test]
        public void NewBadgeIsOnAtMostTwoTilesTheLastTwoDiscoveriesNotYetHarvested()
        {
            var save = Played(500);
            G.Set(save, "unlockedSpecies", new[] { "rose", "daisy", "sunflower", "lavender", "pansy", "tulip", "radish", "lettuce", "carrot", "chives" });
            G.Set(G.Get(save, "progression"), "harvestedSpecies", new[] { "daisy", "lettuce" });
            string[] Fresh() => Tiles(Snap(Host(save), "Buy")).Where(t => G.Get<bool>(t, "isNew")).Select(t => G.Get<string>(t, "species")).OrderBy(id => id).ToArray();
            Assert.That(Fresh(), Is.EqualTo(new[] { "carrot", "chives" }), "dwa ostatnio odkryte, jeszcze niezebrane");
            G.Set(G.Get(save, "progression"), "harvestedSpecies", new[] { "daisy", "lettuce", "chives" });
            Assert.That(Fresh(), Is.EqualTo(new[] { "carrot", "radish" }), "zebrany gatunek traci znaczek, wraca wcześniejsze odkrycie");
            G.Set(save, "unlockedSpecies", new[] { "rose", "daisy", "sunflower", "lavender", "pansy", "tulip" });
            Assert.That(Fresh(), Is.Empty, "gatunki startu nie są nowością");
        }

        [Test]
        public void ToolsAndDecorTabsAreVisibleButLockedSeedsAreTheDefault()
        {
            var tabs = G.Items(G.Get(Snap(Host(Played(50)), "Buy"), "tabs"));
            Assert.That(tabs.Select(t => G.Get<string>(t, "title")), Is.EqualTo(new[] { "Nasiona", "Narzędzia", "Dekoracje" }));
            Assert.That(tabs.Select(t => G.Get<bool>(t, "locked")), Is.EqualTo(new[] { false, true, true }));
            Assert.That(tabs.Skip(1).Select(t => G.Get<string>(t, "badge")), Is.EqualTo(new[] { "Wkrótce", "Wkrótce" }));
            Assert.That(G.Get<string>(tabs[1], "message"), Is.EqualTo("Narzędzia pojawią się na straganie w dalszej części gry."));
            Assert.That(G.Get<string>(tabs[2], "message"), Is.EqualTo("Dekoracje pojawią się na straganie w dalszej części gry."));
        }

        [Test]
        public void ClosedMarketShowsTheLockAndOpensForTenCoinsAlsoInTheTutorial()
        {
            var save = Played(12);
            var host = Host(save);
            var snap = Snap(host);
            Assert.That((G.Get<bool>(snap, "marketOpen"), G.Get<bool>(snap, "canOpenMarket")), Is.EqualTo((false, true)));
            Assert.That((G.Get<string>(snap, "sellToggle"), G.Get<string>(snap, "marketSign"), G.Get<string>(snap, "marketButton")),
                Is.EqualTo(("Sprzedaż · 10 monet", "Plac targowy · 10 monet", "Otwórz plac")));
            Assert.That(G.Get<string>(snap, "closedText"), Is.EqualTo("Stragan jest jeszcze zamknięty. Odblokuj plac targowy na mapie (10 monet)."));
            Assert.That(G.Call("GardenStallPanelModel", "DefaultSection", save, Saves.Now, null).ToString(), Is.EqualTo("Sell"), "zamknięty plac: karta odblokowania");
            Assert.That(G.Get<bool>(snap, "canServe"), Is.False);
            Assert.That(G.Get<string>(snap, "emptyText"), Is.Null, "przy zamkniętym placu widok rysuje kartę z kłódką, nie pustą listę");
            // Graczki nie stać: przycisk mówi, ile brakuje, i nic nie kupuje.
            var poor = Played(9);
            var poorHost = Host(poor);
            Assert.That((G.Get<bool>(Snap(poorHost), "canOpenMarket"), G.Get<string>(Snap(poorHost), "marketButton")), Is.EqualTo((false, "Brakuje 1 monety")));
            Assert.That((bool)G.CallOn(poorHost, "OpenMarket"), Is.False);
            Assert.That((Saves.Coins(poor), (bool)G.Call("GardenStallDemand", "Open", poor)), Is.EqualTo((9, false)));
            // „Otwórz plac” kupuje plac za 10 monet; kolejka od razu pełna.
            Assert.That((bool)G.CallOn(host, "OpenMarket"), Is.True);
            snap = Snap(host);
            Assert.That((Saves.Coins(save), G.Get<bool>(snap, "marketOpen"), G.Get<int>(snap, "buyers"), G.Get<string>(snap, "sellToggle")), Is.EqualTo((2, true, 2, "Sprzedaż")));
            // Samouczek: krok „market” przechodzi do sprzedaży Basi po zakupie z panelu.
            var tutorial = Saves.EmptyStart();
            G.Set(tutorial, "coins", 12);
            G.Set(G.Get(tutorial, "tutorial"), "step", "market");
            Saves.AddCrop(tutorial, "daisy", 1); // krok „market” przychodzi po zbiorze prezentu
            var tutorialHost = Host(tutorial);
            Assert.That(G.Get<bool>(Snap(tutorialHost), "tutorialMarket"), Is.True);
            Assert.That((bool)G.CallOn(tutorialHost, "OpenMarket"), Is.True);
            Assert.That((G.Get<string>(G.Get(tutorial, "tutorial"), "step"), G.Get<bool>(G.Get(tutorial, "tutorial"), "customerWaiting")), Is.EqualTo(("sell", true)));
            Assert.That(G.Get<string>(Snap(tutorialHost), "note"), Is.EqualTo("Najpierw sprzedaj pierwszy plon Basi zza płotu. Kolejka klientów ruszy po samouczku."));
            Assert.That(G.Get<bool>(Snap(tutorialHost), "canServe"), Is.False, "w samouczku kolejka czeka — Basia jest jego klientką");
        }

        [Test]
        public void EveryCustomerInTheQueueBuysALotTwoAtHomeFourAtTheManor()
        {
            var save = Played(0);
            Own(save, "stragan");
            Saves.AddCrop(save, "tulip", 30);
            Saves.AddCrop(save, "daisy", 20);
            var host = Host(save);
            var snap = Snap(host);
            Assert.That((G.Get<int>(snap, "places"), G.Get<int>(snap, "buyers"), G.Get<string>(snap, "queueText"), G.Get<string>(snap, "placesText")),
                Is.EqualTo((2, 2, "W kolejce: 2", "Miejsca przy straganie: 2")));
            Assert.That(G.Get<string>(snap, "ruleText"), Is.EqualTo("Każdy klient kupi jedną partię z koszyka: do 10 sztuk i 60 monet."));
            Assert.That(G.Get<string>(snap, "nextText"), Is.Null, "kolejka pełna");
            Assert.That(G.Get<bool>(snap, "canServe"), Is.True);
            Assert.That(G.Call("GardenStallPanelModel", "DefaultSection", save, Saves.Now, null).ToString(), Is.EqualTo("Sell"));
            var sale = G.CallOn(host, "ServeQueue");
            int unit = (int)G.Call("GardenStall", "CatalogUnit", Rules.Rule("tulip"), "plain");
            Assert.That((G.Get<bool>(sale, "sold"), G.Get<int>(sale, "lots"), G.Get<int>(sale, "pieces")), Is.EqualTo((true, 2, 20)), "dwóch klientów = dwie partie");
            Assert.That(Saves.Coins(save), Is.EqualTo(G.Get<int>(sale, "coins")), "„Obsłuż kolejkę” wypłaca monety jak „Sprzedaj”");
            Assert.That(G.Get<int>(sale, "coins"), Is.EqualTo(2 * Math.Min(10, 60 / unit) * unit));
            Assert.That(G.Items(G.Get(host, "RecentSales")), Has.Length.EqualTo(1));
            snap = Snap(host);
            Assert.That((G.Get<int>(snap, "buyers"), G.Get<string>(snap, "nextText"), G.Get<bool>(snap, "canServe")), Is.EqualTo((0, "Następny klient za ok. 20 min", false)));
            Assert.That(G.Get<string>(snap, "emptyText"), Is.EqualTo("W kolejce nie ma teraz klienta. Następny przyjdzie za ok. 20 min."));
            Assert.That(Rows(snap).All(r => !G.Get<bool>(r, "canSell")), Is.True, "bez klienta nie ma „Sprzedaj partię”");
            // Bielony Dworek: kolejka 4 osób = 4 partie.
            var manor = Played(0);
            Own(manor, "stragan"); Own(manor, "dom-2");
            Saves.AddCrop(manor, "tulip", 60);
            var manorHost = Host(manor);
            Assert.That((G.Get<int>(Snap(manorHost), "places"), G.Get<int>(Snap(manorHost), "buyers")), Is.EqualTo((4, 4)));
            var big = G.CallOn(manorHost, "ServeQueue");
            Assert.That((G.Get<int>(big, "lots"), (int)G.Call("GardenStallDemand", "Buyers", manor, Saves.Now, null)), Is.EqualTo((4, 0)));
        }

        [Test]
        public void KeepReserveHoldsTheCropInEveryPathAndHalinasRequestIsSetAside()
        {
            var save = Played(0);
            Own(save, "stragan");
            Saves.AddCrop(save, "tulip", 15);
            Saves.AddCrop(save, "rose", 4);
            var host = Host(save);
            Assert.That((bool)G.CallOn(host, "SetKeep", "tulip", true), Is.True);
            Assert.That((bool)G.CallOn(host, "SetKeep", "tulip", true), Is.False, "druga taka sama zmiana nic nie robi");
            Assert.That(Last(host), Does.StartWith("Odłożone: "));
            Assert.That((bool)G.Call("GardenStallDemand", "IsKept", save, "tulip"), Is.True);
            var tulipRow = Rows(Snap(host)).Single(r => G.Get<string>(r, "species") == "tulip");
            Assert.That((G.Get<bool>(tulipRow, "kept"), G.Get<bool>(tulipRow, "canSell"), G.Get<int>(tulipRow, "sellable")), Is.EqualTo((true, false, 0)));
            // Automatyczna obsługa i „Obsłuż kolejkę”: klienci biorą róże, tulipany zostają w całości.
            var sale = G.Call("GardenStallDemand", "ServeQueue", save, Rules.Lookup(), Saves.Now, null);
            Assert.That(G.Get<bool>(sale, "sold"), Is.True);
            Assert.That((Saves.Inventory(save, "tulip"), Saves.Inventory(save, "rose")), Is.EqualTo((15, 0)));
            // Kolejny klient: w koszyku tylko odłożone tulipany.
            var later = Saves.Now + 20 * Minute;
            var none = G.Call("GardenStallDemand", "ServeQueue", save, Rules.Lookup(), later, null);
            Assert.That((G.Get<bool>(none, "sold"), G.Get<string>(none, "message")), Is.EqualTo((false, "Wszystko w koszyku jest odłożone. Klienci poczekają.")));
            var laterHost = Host(save, null, later);
            Assert.That(G.Get<string>(Snap(laterHost), "emptyText"), Is.EqualTo("Wszystko w koszyku jest odłożone. Klienci poczekają."));
            // „Sprzedaj partię” prosi o zdjęcie rezerwy i nic nie zmienia.
            var refused = G.CallOn(laterHost, "OpenLot", "tulip", "plain", null, 5);
            Assert.That((G.Get<bool>(refused, "rejected"), G.Get<string>(refused, "message")), Is.EqualTo((true, "Ten plon jest odłożony. Wyłącz „Nie sprzedawaj”, aby go sprzedać.")));
            Assert.That((bool)G.Call("GardenStallPanelModel", "HasLot", save), Is.False);
            // Partia otwarta przed włączeniem rezerwy też nie przejdzie.
            Assert.That((bool)G.CallOn(laterHost, "SetKeep", "tulip", false), Is.True);
            Assert.That(Last(laterHost), Does.EndWith(" wraca do sprzedaży."));
            Assert.That(G.Get<bool>(G.CallOn(laterHost, "OpenLot", "tulip", "plain", null, 5), "ready"), Is.True);
            G.CallOn(laterHost, "SetKeep", "tulip", true);
            int coins = Saves.Coins(save);
            var blocked = G.CallOn(laterHost, "ConfirmLot");
            Assert.That((G.Get<bool>(blocked, "committed"), Saves.Coins(save), Saves.Inventory(save, "tulip")), Is.EqualTo((false, coins, 15)));
            Assert.That(G.Get<string>(blocked, "message"), Does.EndWith("Nic nie sprzedano."));
            G.CallOn(laterHost, "CancelLot");
            // Prośba Haliny: najtańsze sztuki jej gatunku odłożone automatycznie, bez przełącznika.
            var order = G.New("GardenNeighborOrder");
            G.Set(order, "itemId", "daisy"); G.Set(order, "count", 3); G.Set(order, "kind", "plant");
            var orders = G.New("GardenNeighborOrderState"); G.Set(orders, "current", order);
            G.Set(save, "neighborOrders", orders);
            Saves.AddCrop(save, "daisy", 2, "weak");
            Saves.AddCrop(save, "daisy", 5, "plain");
            var rows = Rows(Snap(laterHost)).Where(r => G.Get<string>(r, "species") == "daisy").ToArray();
            Assert.That(rows.Select(r => (G.Get<string>(r, "quality"), G.Get<int>(r, "forHalina"), G.Get<int>(r, "sellable"))),
                Is.EqualTo(new[] { ("plain", 1, 4), ("weak", 2, 0) }), "od najcenniejszej partii; dla Haliny najtańsze sztuki");
            Assert.That(G.Get<string>(rows[0], "halinaText"), Is.EqualTo("Dla Pani Haliny: 1"));
            G.CallOn(laterHost, "ServeQueue");
            Assert.That(Saves.Inventory(save, "daisy"), Is.EqualTo(3), "kolejka zostawia 3 stokrotki na prośbę Haliny");
        }

        [Test]
        public void SeedPurchaseFromTheCardIsAllOrNothing()
        {
            int price = Price("rose");
            Assume.That(price, Is.GreaterThan(1));
            var save = Played(price * 2 + price / 2);
            var host = Host(save);
            int coins = Saves.Coins(save);
            var card = G.CallOn(host, "SeedCard", "rose", 99);
            Assert.That((G.Get<int>(card, "maxCount"), G.Get<int>(card, "count"), G.Get<bool>(card, "canBuy")), Is.EqualTo((2, 2, true)), "ilość przycięta do tego, na ile stać");
            Assert.That(G.Get<string>(card, "buyText"), Is.EqualTo("Kup za " + (string)G.Call("GardenTutorial", "CoinPhrase", price * 2)));
            Assert.That(G.Get<string>(card, "ownedText"), Is.EqualTo("Masz: 0 nasion"));
            Assert.That(G.Get<string>(card, "payText"), Does.StartWith("Klient płaci: ").And.EndWith("/szt."));
            Assert.That(G.Get<string>(card, "growText"), Does.StartWith("około "));
            Assert.That((bool)G.CallOn(host, "BuySeeds", "rose", 3), Is.False, "trzech nie stać — nic się nie zmienia");
            Assert.That((Saves.Coins(save), Seeds(save, "rose")), Is.EqualTo((coins, 0)));
            Assert.That(Last(host), Is.EqualTo("Brakuje " + (price * 3 - coins) + (price * 3 - coins == 1 ? " monety." : " monet.")));
            Assert.That((bool)G.CallOn(host, "BuySeeds", "rose", 2), Is.True);
            Assert.That((Saves.Coins(save), Seeds(save, "rose")), Is.EqualTo((coins - 2 * price, 2)));
            Assert.That(Last(host), Is.EqualTo("Kupiono nasiona: " + Rules.Text("rose", "name") + " × 2."));
            Assert.That(G.Get<string>(G.CallOn(host, "SeedCard", "rose", 1), "ownedText"), Is.EqualTo("Masz: 2 nasiona"));
            // Darmowe nasiona: „Weź za darmo”, monety bez zmian.
            var daisy = G.CallOn(host, "SeedCard", "daisy", 5);
            Assert.That((G.Get<string>(daisy, "buyText"), G.Get<int>(daisy, "maxCount")), Is.EqualTo(("Weź za darmo", 99)));
            int before = Saves.Coins(save), seeds = Seeds(save, "daisy");
            Assert.That((bool)G.CallOn(host, "BuySeeds", "daisy", 5), Is.True);
            Assert.That((Saves.Coins(save), Seeds(save, "daisy")), Is.EqualTo((before, seeds + 5)));
            // Zablokowany gatunek, zła ilość: nic nie zmienia.
            Assert.That((bool)G.CallOn(host, "BuySeeds", "lettuce", 1), Is.False);
            Assert.That(Last(host), Does.StartWith("Jeszcze "));
            Assert.That((bool)G.CallOn(host, "BuySeeds", "daisy", 0), Is.False);
            Assert.That((bool)G.CallOn(host, "BuySeeds", "daisy", 100), Is.False);
            Assert.That(G.Get<bool>(G.CallOn(host, "SeedCard", "lettuce", 1), "canBuy"), Is.False);
            Assert.That((Saves.Coins(save), Seeds(save, "daisy"), Seeds(save, "lettuce")), Is.EqualTo((before, seeds + 5, 0)));
        }

        [Test]
        public void LotCancelAndDoubleTapDoNotSellTwice()
        {
            var save = Played(0);
            Own(save, "stragan");
            Saves.AddCrop(save, "tulip", 12);
            var host = Host(save);
            var row = Rows(Snap(host)).Single();
            int unit = G.Get<int>(row, "unit");
            int max = Math.Min(10, Math.Max(1, 60 / unit));
            Assert.That((G.Get<int>(row, "maxLot"), G.Get<bool>(row, "canSell"), G.Get<string>(row, "detail")),
                Is.EqualTo((max, true, "12 szt. · " + (string)G.Call("GardenTutorial", "CoinPhrase", unit) + "/szt.")));
            Assert.That(G.Get<bool>(G.CallOn(host, "OpenLot", "tulip", "plain", null, max), "ready"), Is.True);
            var snap = Snap(host);
            var lot = G.Get(snap, "lot");
            Assert.That((G.Get<int>(lot, "count"), G.Get<int>(lot, "maxCount"), G.Get<string>(lot, "text")),
                Is.EqualTo((max, max, "Ilość: " + max + " · Kwota: " + (string)G.Call("GardenTutorial", "CoinPhrase", max * unit))));
            Assert.That((G.Get<bool>(snap, "canServe"), Rows(snap).Any(r => G.Get<bool>(r, "canSell"))), Is.EqualTo((false, false)), "otwarta partia blokuje inne sprzedaże");
            var busy = G.CallOn(host, "ServeQueue");
            Assert.That((G.Get<bool>(busy, "sold"), Saves.Inventory(save, "tulip")), Is.EqualTo((false, 12)));
            Assert.That(G.Get<bool>(G.CallOn(host, "RequoteLot", 2), "ready"), Is.True);
            Assert.That(G.Get<int>(G.Get(Snap(host), "lot"), "count"), Is.EqualTo(2), "− / + zmienia ilość w otwartej partii");
            // Anuluj (także zamknięcie panelu): plony i monety bez zmian.
            Assert.That(G.Get<bool>(G.CallOn(host, "CancelLot"), "changed"), Is.True);
            Assert.That((Saves.Coins(save), Saves.Inventory(save, "tulip"), (bool)G.Call("GardenStallPanelModel", "HasLot", save)), Is.EqualTo((0, 12, false)));
            Assert.That(G.Get<bool>(G.CallOn(host, "CancelLot"), "rejected"), Is.True, "drugie anulowanie nic nie robi");
            // Sprzedaj dwa razy szybko: płaci raz.
            G.CallOn(host, "OpenLot", "tulip", "plain", null, 2);
            var paid = G.CallOn(host, "ConfirmLot");
            var again = G.CallOn(host, "ConfirmLot");
            Assert.That((G.Get<bool>(paid, "committed"), G.Get<bool>(again, "committed")), Is.EqualTo((true, false)));
            Assert.That((Saves.Coins(save), Saves.Inventory(save, "tulip")), Is.EqualTo((2 * unit, 10)));
            Assert.That(G.Get<string>(again, "message"), Is.EqualTo("Najpierw sprawdź ilość i kwotę. Nic nie sprzedano."));
            Assert.That(G.Items(G.Get(host, "RecentSales")), Is.EqualTo(new[] { "Sprzedano 2 sztuki za " + (string)G.Call("GardenTutorial", "CoinPhrase", 2 * unit) + "." }));
            // Partia obsłużyła jednego klienta z kolejki.
            Assert.That(G.Get<int>(Snap(host), "buyers"), Is.EqualTo(1));
        }

        [Test]
        public void SnapshotChangesNothingAndTextsAreProperPolish()
        {
            var save = Played(7);
            Own(save, "stragan");
            Saves.AddCrop(save, "tulip", 3);
            string stall = Describe(save);
            for (int i = 0; i < 3; i++) Snap(Host(save, null, Saves.Now + i * 13 * Minute), i % 2 == 0 ? "Buy" : "Sell");
            Assert.That(Describe(save), Is.EqualTo(stall), "migawka panelu niczego nie zapisuje");
            string Plural(int n) => (string)G.Call("GardenStallPanelModel", "Plural", n, "nasiono", "nasiona", "nasion");
            Assert.That(new[] { 1, 2, 4, 5, 12, 14, 21, 22, 25, 112 }.Select(Plural),
                Is.EqualTo(new[] { "nasiono", "nasiona", "nasiona", "nasion", "nasion", "nasion", "nasion", "nasiona", "nasion", "nasion" }));
            Assert.That(new[] { 1, 2, 5, 21 }.Select(n => (string)G.Call("GardenStallPanelModel", "MissingText", (long)n)),
                Is.EqualTo(new[] { "Brakuje 1 monety.", "Brakuje 2 monet.", "Brakuje 5 monet.", "Brakuje 21 monet." }));
            Assert.That(new[] { 12f, 15f, 59f, 90f, 120f, 150f }.Select(m => (string)G.Call("GardenStallPanelModel", "GrowText", m)),
                Is.EqualTo(new[] { "około 12 min", "około 15 min", "około 59 min", "około 1,5 h", "około 2 h", "około 2,5 h" }));
            Assert.That(new[] { "flower", "veg", "fruit", "herb" }.Select(g => (string)G.Call("GardenStallPanelModel", "GroupName", g)),
                Is.EqualTo(new[] { "Kwiat", "Warzywo", "Owoc", "Zioło" }));
            Assert.That(new[] { 1, 2, 5, 21, 22 }.Select(n => (string)G.Call("GardenTutorial", "CoinPhrase", n)),
                Is.EqualTo(new[] { "1 moneta", "2 monety", "5 monet", "21 monet", "22 monety" }), "21 monet (dopełniacz), nie „21 moneta”");
            Assert.That(new[] { 1, 2, 5, 21 }.Select(n => (string)G.Call("GardenTutorial", "CoinAccusative", n)),
                Is.EqualTo(new[] { "1 monetę", "2 monety", "5 monet", "21 monet" }), "po „za”: „za 1 monetę”");
        }

        static string Describe(object save) => string.Join("|", new object[]
        {
            Saves.Coins(save), Saves.TotalInventory(save), Saves.TotalSeeds(save),
            G.Get<int>(G.Get(save, "stall") ?? G.New("GardenStallSave"), "buyers"),
            G.Get<double>(G.Get(save, "stall") ?? G.New("GardenStallSave"), "buyersAtMs"),
            G.Get<string>(G.Get(save, "stall") ?? G.New("GardenStallSave"), "pendingOperationId") ?? "-",
            string.Join(",", (string[])G.Get(G.Get(save, "stall") ?? G.New("GardenStallSave"), "keep") ?? new string[0]),
            G.Items(G.Get(G.Get(save, "map"), "bought")).Length
        });
    }
}
