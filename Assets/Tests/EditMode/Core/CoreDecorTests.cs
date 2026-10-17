using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // „Urządź” (T26 + cel na monety po dworku, Kacper 16.10 23:40 pkt 8; Docs/Plan/MODEL_URZADZ.md): katalog z istniejących sprite'ów,
    // karty z kłódką, podgląd bez zmian w zapisie, zakup atomowy, siatka i walidacja stawiania (port placement.js), schowek,
    // jeden krok cofnięcia, prezenty Haliny i kontrakt zapisu schema 7. Do tego lint „lewitacji” sprite'ów (pivot u podstawy).
    public class CoreDecorTests
    {
        const double Hour = 3600000d;
        static object[] Catalog => G.Items(G.StaticField("GardenDecor", "Catalog"));
        static object Type(string id) => G.Call("GardenDecor", "Find", id);
        static string Str(object o, string f) => G.Get<string>(o, f);
        static int Int(object o, string f) => G.Get<int>(o, f);

        // Zapis na wskazanym stopniu Mądrości (jak CoreStallTuningTests.SaveAt), z domeną „Urządź”.
        static object SaveAt(int level, int coins, int beds = 6)
        {
            var save = Saves.EmptyStart(beds);
            G.Set(save, "wisdom", G.Get<int>(G.Items(G.StaticField("GardenProgressionSourceData", "Levels"))[level - 1], "points"));
            G.Set(save, "carePoints", 0);
            G.Set(G.Get(save, "progression"), "celebrated", level);
            G.Set(save, "coins", coins);
            Assert.That(Saves.Level(save), Is.EqualTo(level));
            G.Call("GardenDecor", "Ensure", save);
            return save;
        }

        static object Buy(object save, string id, double x, double z, int rot = 0, object layout = null) =>
            G.Call("GardenDecor", "BuyAndPlace", save, id, x, z, rot, Saves.Now, layout);
        static object Preview(object save, string id, double x, double z, int rot = 0, object layout = null) =>
            G.Call("GardenDecor", "Preview", save, id, x, z, rot, layout, 0L);
        static bool Ok(object result) => G.Get<bool>(result, "ok");
        static string Message(object result) => G.Get<string>(result, "message");
        static object Decor(object save) => G.Get(save, "decor");
        static object[] Items(object save) => G.Items(G.Get(Decor(save), "items"));
        static string UndoKind(object save) => G.Get<string>(G.Get(Decor(save), "undo"), "kind");
        static string Error(object save, string id, double x, double z, int rot = 0, object layout = null) =>
            (string)G.CallOn(layout ?? G.StaticField("GardenDecorLayout", "Default"), "PlacementError", save, Type(id), x, z, rot, 0L);
        // Stan, który nie może się zmienić po odrzuconej operacji.
        static string Fingerprint(object save) => Saves.Coins(save) + "|" + G.Get<long>(Decor(save), "nextId") + "|" + UndoKind(save) + "|" +
            string.Join(";", Items(save).Select(i => G.Get<long>(i, "id") + ":" + Str(i, "type") + "@" + G.Get<float>(i, "x").ToString(CultureInfo.InvariantCulture) + "," + G.Get<float>(i, "z").ToString(CultureInfo.InvariantCulture) + "/" + Int(i, "rot") + (G.Get<bool>(i, "stored") ? "s" : "")));

        // Wolne pole przed rabatkami (w obu układach: bank JS i scena bez dodatkowych przeszkód).
        const double FreeX = .5, FreeZ = 8.5;

        // ---------- katalog i sprite'y ----------

        [Test]
        public void CatalogUsesExistingSpritesWithPolishTextsAndSaneNumbers()
        {
            var ids = new HashSet<string>();
            var categories = (string[])G.StaticField("GardenDecor", "Categories");
            foreach (var type in Catalog)
            {
                string id = Str(type, "id");
                Assert.That(ids.Add(id), Is.True, "powtórzone id " + id);
                Assert.That(Str(type, "name"), Is.Not.Empty, id);
                Assert.That(Str(type, "description"), Does.EndWith("."), id + ": opis to zdanie po polsku");
                Assert.That(categories, Does.Contain(Str(type, "category")), id);
                Assert.That(Int(type, "w"), Is.InRange(1, 2), id); Assert.That(Int(type, "d"), Is.InRange(1, 2), id);
                Assert.That(G.Get<float>(type, "height"), Is.InRange(.05f, 2.5f), id);
                Assert.That(Str(type, "sprite"), Does.StartWith("Assets/ImportedEmber/Inbox/Props/"), id + ": tylko istniejące oryginały z Inbox");
                Assert.That(File.Exists(G.ProjectFile(Str(type, "sprite"))), Is.True, id + ": brak pliku " + Str(type, "sprite"));
                Assert.That(File.Exists(G.ProjectFile(Str(type, "sprite") + ".meta")), Is.True, id + ": brak .meta");
                if (G.Get<bool>(type, "Gift")) continue;
                Assert.That(Int(type, "price"), Is.InRange(10, 1000), id);
                Assert.That(Int(type, "level"), Is.InRange(2, 9), id + ": „Urządź” dopiero po pierwszej pętli (stopień ≥ 2)");
            }
            Assert.That((int)G.StaticField("GardenDecor", "OpensAtLevel"), Is.EqualTo(2));
            // Prezenty Haliny (co 3. prośba) są w katalogu — trafiają do schowka.
            foreach (string gift in (string[])G.StaticField("GardenNeighborOrderRules", "Gifts")) Assert.That(Type(gift), Is.Not.Null, gift);
            // Kolejność katalogu = kolejność odblokowań (szuflada pokazuje karty po stopniach, w stopniu od najtańszej).
            var sold = Catalog.Where(t => !G.Get<bool>(t, "Gift")).Select(t => (Int(t, "level"), Int(t, "price"))).ToArray();
            Assert.That(sold, Is.EqualTo(sold.OrderBy(t => t.Item1).ThenBy(t => t.Item2).ToArray()));
        }

        // Lint lewitacji (Kacper 16.10 22:38): pivot sprite'a leży w podstawie obiektu — nie pod najniższym nieprzezroczystym pikselem
        // (obiekt wisiałby nad punktem stania) i nie wyżej niż dolne 35% bryły; w poziomie w środkowej części obrysu.
        [Test]
        public void EverySpriteStandsOnItsPivot()
        {
            var problems = new List<string>();
            foreach (var type in Catalog)
            {
                string id = Str(type, "id"), path = G.ProjectFile(Str(type, "sprite"));
                string meta = File.ReadAllText(path + ".meta");
                var pivot = Regex.Match(meta, @"spritePivot: \{x: ([-0-9.e]+), y: ([-0-9.e]+)\}");
                Assert.That(pivot.Success, Is.True, id);
                Assert.That(Regex.Match(meta, @"\n  alignment: (\d+)").Groups[1].Value, Is.EqualTo("9"), id + ": pivot własny (Custom)");
                Assert.That(Regex.Match(meta, @"spritePixelsToUnits: ([\d.]+)").Groups[1].Value, Is.EqualTo("100"), id + ": PPU 100 jak cały Inbox");
                double px = double.Parse(pivot.Groups[1].Value, CultureInfo.InvariantCulture), py = double.Parse(pivot.Groups[2].Value, CultureInfo.InvariantCulture);
                var (w, h, x0, x1, y0, y1) = DecorPng.OpaqueBounds(File.ReadAllBytes(path));
                // y0/y1: wiersze od dołu (jak pivot w Unity).
                double pivotRow = py * h, pivotColumn = px * w, height = y1 - y0 + 1, width = x1 - x0 + 1;
                if (pivotRow < y0 - 1) problems.Add(id + ": pivot " + (y0 - pivotRow).ToString("0.#", CultureInfo.InvariantCulture) + " px pod obiektem (lewitacja)");
                if (pivotRow > y0 + .35 * height) problems.Add(id + ": pivot w " + ((pivotRow - y0) / height).ToString("0%", CultureInfo.InvariantCulture) + " wysokości bryły (nie u podstawy)");
                if (pivotColumn < x0 + .25 * width || pivotColumn > x1 - .25 * width) problems.Add(id + ": pivot poza środkiem podstawy w poziomie");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        // ---------- karty z kłódką (zasada Hay Day: wcześniej jako zablokowane) ----------

        [Test]
        public void CardsShowALockSignAtMostTwoLevelsAhead()
        {
            var one = SaveAt(1, 500);
            Assert.That((bool)G.Call("GardenDecor", "IsOpen", one), Is.False, "stopień 1: „Urządź” jeszcze zamknięte");
            var cards = G.Items(G.Call("GardenDecor", "Cards", one));
            Assert.That(cards.All(c => G.Get(c, "state").ToString() == "Locked"), Is.True);
            Assert.That(cards.Select(c => Int(G.Get(c, "type"), "level")).Distinct().OrderBy(l => l), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(cards.Select(c => G.Get<string>(c, "sign")).Distinct(), Is.EquivalentTo(new[] { "Od stopnia 2", "Od stopnia 3" }));

            var four = SaveAt(4, 65);
            cards = G.Items(G.Call("GardenDecor", "Cards", four));
            foreach (var card in cards)
            {
                var type = G.Get(card, "type"); int level = Int(type, "level");
                string state = G.Get(card, "state").ToString();
                Assert.That(state, Is.EqualTo(level <= 4 ? "Buyable" : "Locked"), Str(type, "id"));
                Assert.That(level, Is.LessThanOrEqualTo(6), "dalsze stopnie jeszcze niewidoczne");
                if (state == "Buyable")
                {
                    Assert.That(G.Get<string>(card, "sign"), Is.EqualTo(Int(type, "price") + " monet"));
                    Assert.That(G.Get<bool>(card, "affordable"), Is.EqualTo(Int(type, "price") <= 65), Str(type, "id"));
                }
                else Assert.That(G.Get<string>(card, "sign"), Is.EqualTo("Od stopnia " + level));
            }
            Assert.That(cards.Any(c => Str(G.Get(c, "type"), "id") == "can"), Is.False, "prezent nie jest w sprzedaży");
        }

        // ---------- podgląd, zakup ----------

        [Test]
        public void PreviewSnapsToTheGridAndChangesNothing()
        {
            var save = SaveAt(6, 300);
            string before = Fingerprint(save);
            var free = Preview(save, "planter", FreeX + .3, FreeZ - .4);
            Assert.That(Ok(free), Is.True, Message(free));
            Assert.That((G.Get<float>(free, "x"), G.Get<float>(free, "z")), Is.EqualTo((.5f, 8.5f)), "1×1 siada na środku pola");
            var bench = Preview(save, "bench", 2.4, 7.7);
            Assert.That((G.Get<float>(bench, "x"), G.Get<float>(bench, "z")), Is.EqualTo((2f, 7.5f)), "2×1: szerokość parzysta na krawędzi pól");
            var turned = Preview(save, "bench", 2.4, 7.7, 1);
            Assert.That((G.Get<float>(turned, "x"), G.Get<float>(turned, "z")), Is.EqualTo((2.5f, 8f)), "obrót zamienia szerokość z głębokością");
            var blocked = Preview(save, "planter", -4.05, -3.2);
            Assert.That(Ok(blocked), Is.False);
            Assert.That(Message(blocked), Is.EqualTo("Tu jest rabatka."));
            Assert.That(Fingerprint(save), Is.EqualTo(before), "podgląd i anulowanie nie zmieniają zapisu ani monet");
        }

        [Test]
        public void BuyAndPlaceIsAtomic()
        {
            var save = SaveAt(2, 39);
            string before = Fingerprint(save);
            var poor = Buy(save, "planter", FreeX, FreeZ);
            Assert.That(Ok(poor), Is.False); Assert.That(Message(poor), Does.StartWith("Brakuje monet"));
            var early = Buy(save, "bench", FreeX, FreeZ);
            Assert.That(Ok(early), Is.False); Assert.That(Message(early), Does.Contain("od stopnia 6"));
            var gift = Buy(save, "can", FreeX, FreeZ);
            Assert.That(Ok(gift), Is.False, "prezentu nie da się kupić");
            G.Set(save, "coins", 100);
            var onBed = Buy(save, "planter", -4.05, -3.2);
            Assert.That(Ok(onBed), Is.False); Assert.That(Message(onBed), Is.EqualTo("Tu jest rabatka."));
            G.Set(save, "coins", 39);
            Assert.That(Fingerprint(save), Is.EqualTo(before), "odrzucony zakup nie zmienia nic");

            G.Set(save, "coins", 100);
            var bought = Buy(save, "planter", FreeX + .2, FreeZ + .2);
            Assert.That(Ok(bought), Is.True, Message(bought));
            Assert.That(Saves.Coins(save), Is.EqualTo(60));
            var item = Items(save).Single();
            Assert.That((Str(item, "type"), G.Get<float>(item, "x"), G.Get<float>(item, "z"), G.Get<bool>(item, "stored"), Int(item, "coins")), Is.EqualTo(("planter", .5f, 8.5f, false, 40)));
            Assert.That(G.Get<double>(item, "boughtAtMs"), Is.EqualTo(Saves.Now));
            Assert.That(UndoKind(save), Is.EqualTo("buy"));
            Assert.That((int)G.Call("GardenDecor", "PlacedCount", save), Is.EqualTo(1));
            var again = Buy(save, "planter", FreeX, FreeZ);
            Assert.That(Ok(again), Is.False); Assert.That(Message(again), Is.EqualTo("Tu stoi: Donica z pelargonią."));
            Assert.That(Ok(Buy(save, "planter", FreeX + 1, FreeZ)), Is.True, "ten sam typ można kupić drugi raz");
        }

        // ---------- walidacja stawiania (placement.js) ----------

        [Test]
        public void PlacementKeepsHouseBedsPathsAndViewsFree()
        {
            var save = SaveAt(9, 5000, 8);
            Assert.That(Error(save, "planter", FreeX, FreeZ), Is.Null);
            Assert.That(Error(save, "planter", -8.6, -8.2), Is.EqualTo("Tu stoi domek."));
            Assert.That(Error(save, "planter", -8.5, -5.5), Is.EqualTo("Tu stoi domek."), "ganek i schody należą do domku");
            Assert.That(Error(save, "planter", -12.5, 11.5), Is.EqualTo("Tu stoi stragan."));
            Assert.That(Error(save, "planter", 3.5, -11.5), Is.EqualTo("Tu stanie szklarnia."), "miejsce szklarni L1 zarezerwowane od startu");
            Assert.That(Error(save, "planter", -1.5, -3.5), Is.EqualTo("Tu jest rabatka."));
            Assert.That(Error(save, "planter", -6.5, -3.5), Is.EqualTo("Tu jest rabatka."), "para 7–8 kupiona");
            Assert.That(Error(save, "planter", 6.5, 4.5), Is.EqualTo("Tu będzie rabatka."), "miejsca par do 24 rabat zostają wolne");
            Assert.That(Error(save, "planter", -9.5, 3.5), Is.EqualTo("Tu biegnie ścieżka."));
            Assert.That(Error(save, "planter", 16.5, 0.5), Is.EqualTo("Za blisko płotu."));
            Assert.That(Error(save, "planter", double.NaN, 0), Is.EqualTo("Wybierz miejsce w ogrodzie."));
            Assert.That(Error(save, "planter", FreeX, FreeZ, 4), Is.EqualTo("Nie można tak obrócić."));
            // Wysokie nie zasłaniają: latarenka (1,45) przed domkiem, pergola (2,3) przed pełnym ogrodem 24 rabat.
            Assert.That(Error(save, "lantern", -4.5, -6.5), Does.StartWith("Zasłoniłoby domek."));
            Assert.That(Error(save, "lantern", -12.5, -2.5), Is.Null, "latarenka z boku domku nie zasłania");
            var full = SaveAt(9, 5000, 24);
            Assert.That(Error(full, "pergola", 0, 8), Does.StartWith("Zasłoniłoby rabatkę."));
            Assert.That(Error(save, "pergola", 0, 8), Is.Null, "przy 8 rabatach przed tym miejscem jest jeszcze wolne pole par");
            Assert.That(Error(full, "pond", 0, 8), Is.Null, "niskie oczko wodne nie zasłania niczego");
        }

        [Test]
        public void SceneLayoutAddsObstaclesAndReplacesTheRoad()
        {
            var save = SaveAt(6, 500);
            var layout = G.New("GardenDecorLayout");
            G.CallOn(layout, "AddObstacle", G.New("GardenDecorRect", 0d, 1d, 8d, 9d, 1.2d), "Tu rośnie krzew.");
            G.CallOn(layout, "SetRoad", new (double, double)[] { (-4.9, 1.9), (-8.5, -3.2) });
            Assert.That(Error(save, "planter", FreeX, FreeZ, 0, layout), Is.EqualTo("Tu rośnie krzew."));
            Assert.That(Error(save, "planter", -9.5, 3.5, 0, layout), Is.Null, "droga z banku JS nie obowiązuje, gdy scena ma własną");
            Assert.That(Error(save, "planter", -8.5, -2.5, 0, layout), Is.EqualTo("Tu biegnie ścieżka."), "ścieżka sceny zablokowana");
            Assert.That(Error(save, "planter", -9.5, 3.5), Is.EqualTo("Tu biegnie ścieżka."), "układ domyślny bez zmian");
            var spot = G.Call("GardenDecor", "FindFreeSpot", save, "planter", FreeX, FreeZ, 0, layout, 8);
            Assert.That(spot, Is.Not.Null);
            var (x, z) = (ValueTuple<float, float>)spot;
            Assert.That(Error(save, "planter", x, z, 0, layout), Is.Null, "FindFreeSpot zwraca miejsce zgodne z walidacją");
            Assert.That(G.Call("GardenDecor", "FindFreeSpot", save, "planter", -8.6, -8.2, 0, layout, 0), Is.Null, "promień 0 na domku = brak miejsca");
        }

        // ---------- schowek, przestawianie, jeden krok cofnięcia ----------

        [Test]
        public void OneUndoStepCoversBuyMoveStoreAndPlace()
        {
            var save = SaveAt(6, 400);
            Assert.That(Ok(Buy(save, "bench", 2, 8.5)), Is.True);
            long id = G.Get<long>(Items(save)[0], "id");
            var undo = G.Call("GardenDecor", "Undo", save, null);
            Assert.That(Ok(undo), Is.True, Message(undo));
            Assert.That((Saves.Coins(save), Items(save).Length, UndoKind(save)), Is.EqualTo((400, 0, "")), "cofnięty zakup oddaje monety");
            Assert.That(Ok(G.Call("GardenDecor", "Undo", save, null)), Is.False, "tylko jeden krok");

            Assert.That(Ok(Buy(save, "bench", 2, 8.5)), Is.True);
            id = G.Get<long>(Items(save)[0], "id");
            var moved = G.Call("GardenDecor", "MoveTo", save, id, 5.4, 9.2, 1, null);
            Assert.That(Ok(moved), Is.True, Message(moved));
            Assert.That(UndoKind(save), Is.EqualTo("move"));
            Assert.That(Ok(G.Call("GardenDecor", "Undo", save, null)), Is.True);
            var item = Items(save)[0];
            Assert.That((G.Get<float>(item, "x"), G.Get<float>(item, "z"), Int(item, "rot"), Saves.Coins(save)), Is.EqualTo((2f, 8.5f, 0, 250)), "cofnięte przestawienie wraca na miejsce, zakup zostaje");

            Assert.That(Ok(G.Call("GardenDecor", "Store", save, id)), Is.True);
            Assert.That((int)G.Call("GardenDecor", "PlacedCount", save), Is.Zero);
            Assert.That(Ok(G.Call("GardenDecor", "Store", save, id)), Is.False, "już w schowku");
            Assert.That(Error(save, "planter", 1.5, 8.5), Is.Null, "schowana ozdoba zwalnia miejsce");
            Assert.That(Ok(G.Call("GardenDecor", "Undo", save, null)), Is.True);
            Assert.That(G.Get<bool>(Items(save)[0], "stored"), Is.False, "cofnięte schowanie stawia z powrotem");

            Assert.That(Ok(G.Call("GardenDecor", "Store", save, id)), Is.True);
            Assert.That((bool)G.Call("GardenDecor", "EndSession", save), Is.True);
            var placed = G.Call("GardenDecor", "MoveTo", save, id, -2.5, 8.5, 0, null);
            Assert.That(Ok(placed), Is.True, Message(placed));
            Assert.That(UndoKind(save), Is.EqualTo("place"));
            Assert.That(Ok(G.Call("GardenDecor", "Undo", save, null)), Is.True);
            Assert.That(G.Get<bool>(Items(save)[0], "stored"), Is.True, "cofnięte postawienie wraca do schowka");
            Assert.That(Saves.Coins(save), Is.EqualTo(250), "schowek i przestawianie są bezpłatne");

            Assert.That(Ok(Buy(save, "planter", FreeX, FreeZ)), Is.True);
            Assert.That((bool)G.Call("GardenDecor", "EndSession", save), Is.True, "wyjście z „Urządź” utrwala zakup");
            Assert.That(Ok(G.Call("GardenDecor", "Undo", save, null)), Is.False);
            Assert.That(Saves.Coins(save), Is.EqualTo(210));
        }

        [Test]
        public void ExpansionSendsOverlappingDecorToStorageForFree()
        {
            var save = SaveAt(6, 400);
            Assert.That(Ok(Buy(save, "planter", FreeX, FreeZ)), Is.True);
            Assert.That(Ok(Buy(save, "stone", FreeX + 3, FreeZ)), Is.True);
            int moved = (int)G.Call("GardenDecor", "StoreOverlapping", save, G.New("GardenDecorRect", 0d, 1d, 8d, 9d, 0d), .1);
            Assert.That(moved, Is.EqualTo(1));
            Assert.That(Items(save).Count(i => G.Get<bool>(i, "stored")), Is.EqualTo(1));
            Assert.That(UndoKind(save), Is.Empty, "przeniesienie do schowka kasuje krok cofnięcia");
            Assert.That(Saves.Coins(save), Is.EqualTo(335));
        }

        // ---------- prezenty Haliny i cele na monety ----------

        [Test]
        public void HalinaGiftsGoToStorageAndCountAsOwned()
        {
            Assert.That(Enumerable.Range(1, 15).Select(done => (string)G.Call("GardenNeighborOrderRules", "GiftFor", done)).Where(g => g != null),
                Is.EqualTo(new[] { "can", "planter", "lantern", "feeder", "can" }), "co 3. prośba, po kolei jak orders.js");
            var save = SaveAt(4, 0);
            int targets = (int)G.Call("GardenDecor", "TargetsInReach", save);
            Assert.That((bool)G.Call("GardenDecor", "AddGift", save, "planter", Saves.Now), Is.True);
            Assert.That((bool)G.Call("GardenDecor", "AddGift", save, "unknown", Saves.Now), Is.False);
            var gift = Items(save).Single();
            Assert.That((G.Get<bool>(gift, "stored"), Int(gift, "coins"), UndoKind(save)), Is.EqualTo((true, 0, "")));
            Assert.That((int)G.Call("GardenDecor", "TargetsInReach", save), Is.EqualTo(targets - 40), "podarowana donica nie jest już celem");
            var placed = G.Call("GardenDecor", "MoveTo", save, G.Get<long>(gift, "id"), FreeX, FreeZ, 0, null);
            Assert.That(Ok(placed), Is.True, "prezent stawia się ze schowka bez monet");

            // Zapis sprzed schema 7: prezenty z neighborOrders.giftIds trafiają do schowka raz, przy pierwszym utworzeniu domeny.
            var old = Saves.EmptyStart();
            var orders = G.New("GardenNeighborOrderState");
            G.Set(orders, "giftIds", new[] { "can", "planter", "teapot" });
            G.Set(old, "neighborOrders", orders);
            G.Set(old, "decor", null);
            G.Call("GardenDecor", "Ensure", old);
            G.Call("GardenDecor", "Ensure", old);
            Assert.That(Items(old).Select(i => Str(i, "type")), Is.EqualTo(new[] { "can", "planter" }), "nieznany prezent pominięty, bez duplikatów");
            Assert.That(Items(old).All(i => G.Get<bool>(i, "stored") && Int(i, "coins") == 0), Is.True);
            Assert.That(G.Call("GardenDecor", "Invalid", Decor(old)), Is.Null);
        }

        [Test]
        public void TargetsInReachCountEachUnownedItemUpToTwoLevelsAhead()
        {
            var save = SaveAt(5, 0);
            int expected = Catalog.Where(t => !G.Get<bool>(t, "Gift") && Int(t, "level") <= 7).Sum(t => Int(t, "price"));
            Assert.That((int)G.Call("GardenDecor", "TargetsInReach", save), Is.EqualTo(expected));
            G.Set(save, "coins", 1000);
            Assert.That(Ok(Buy(save, "path", FreeX, FreeZ)), Is.True);
            Assert.That(Ok(Buy(save, "path", FreeX + 1, FreeZ)), Is.True);
            Assert.That((int)G.Call("GardenDecor", "TargetsInReach", save), Is.EqualTo(expected - 10), "kolejna płytka nie jest nowym celem");
        }

        // ---------- kontrakt zapisu ----------

        [TestCase("ok")]
        [TestCase("uninitialized")]
        [TestCase("duplicate")]
        [TestCase("future-id")]
        [TestCase("rot")]
        [TestCase("nan")]
        [TestCase("coins")]
        [TestCase("time")]
        [TestCase("undo")]
        public void InvalidRejectsABrokenDecorDomain(string broken)
        {
            var save = SaveAt(6, 500);
            Assert.That(Ok(Buy(save, "planter", FreeX, FreeZ)), Is.True);
            Assert.That(Ok(Buy(save, "stone", FreeX + 2, FreeZ)), Is.True);
            var decor = Decor(save); var items = Items(save);
            switch (broken)
            {
                case "uninitialized": G.Set(decor, "initialized", false); break;
                case "duplicate": G.Set(items[1], "id", G.Get<long>(items[0], "id")); break;
                case "future-id": G.Set(items[1], "id", G.Get<long>(decor, "nextId")); break;
                case "rot": G.Set(items[0], "rot", 4); break;
                case "nan": G.Set(items[0], "x", float.NaN); break;
                case "coins": G.Set(items[0], "coins", -1); break;
                case "time": G.Set(items[0], "boughtAtMs", -5d); break;
                case "undo": G.Set(G.Get(decor, "undo"), "kind", "sell"); break;
            }
            var error = (string)G.Call("GardenDecor", "Invalid", decor);
            if (broken == "ok") Assert.That(error, Is.Null);
            else Assert.That(error, Does.StartWith("Invalid decor"), broken);
        }

        [Test]
        public void NewSaveHasAnEmptyDecorDomainAndSchemaSeven()
        {
            Assert.That((int)G.StaticField("GardenCultivationClock", "SaveSchema"), Is.EqualTo(7));
            var save = Saves.EmptyStart();
            var decor = Decor(save);
            Assert.That(G.Get<bool>(decor, "initialized"), Is.True);
            Assert.That((G.Get<long>(decor, "nextId"), Items(save).Length, UndoKind(save)), Is.EqualTo((1L, 0, "")));
            Assert.That(G.Call("GardenDecor", "Invalid", decor), Is.Null);
        }
    }

    // Minimalny odczyt PNG (RGBA 8 bit, bez przeplotu — taki jest cały Inbox/Props) do lintu pivotów. Bez UnityEngine.
    public static class DecorPng
    {
        // Zwraca rozmiar i obrys nieprzezroczystych pikseli (alfa > 8); y liczone od dołu, jak pivot w Unity.
        public static (int w, int h, int x0, int x1, int y0, int y1) OpaqueBounds(byte[] png)
        {
            if (png.Length < 33 || png[1] != 'P' || png[2] != 'N' || png[3] != 'G') throw new InvalidDataException("To nie jest PNG.");
            int pos = 8, width = 0, height = 0; var data = new MemoryStream();
            while (pos + 8 <= png.Length)
            {
                int length = (png[pos] << 24) | (png[pos + 1] << 16) | (png[pos + 2] << 8) | png[pos + 3];
                string kind = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
                if (kind == "IHDR")
                {
                    width = (png[pos + 8] << 24) | (png[pos + 9] << 16) | (png[pos + 10] << 8) | png[pos + 11];
                    height = (png[pos + 12] << 24) | (png[pos + 13] << 16) | (png[pos + 14] << 8) | png[pos + 15];
                    if (png[pos + 16] != 8 || png[pos + 17] != 6 || png[pos + 20] != 0) throw new InvalidDataException("Obsługiwany tylko RGBA 8 bit bez przeplotu.");
                }
                else if (kind == "IDAT") data.Write(png, pos + 8, length);
                else if (kind == "IEND") break;
                pos += 12 + length;
            }
            var raw = new MemoryStream();
            data.Position = 2; // nagłówek zlib
            using (var inflate = new DeflateStream(data, CompressionMode.Decompress)) inflate.CopyTo(raw);
            byte[] bytes = raw.ToArray(); int stride = width * 4;
            var previous = new byte[stride]; var row = new byte[stride];
            int minX = width, maxX = -1, minY = height, maxY = -1;
            for (int y = 0; y < height; y++)
            {
                int filter = bytes[y * (stride + 1)];
                Array.Copy(bytes, y * (stride + 1) + 1, row, 0, stride);
                for (int i = 0; i < stride; i++)
                {
                    int a = i >= 4 ? row[i - 4] : 0, b = previous[i], c = i >= 4 ? previous[i - 4] : 0;
                    int add = filter == 1 ? a : filter == 2 ? b : filter == 3 ? (a + b) / 2 : filter == 4 ? Paeth(a, b, c) : 0;
                    row[i] = (byte)(row[i] + add);
                }
                int fromBottom = height - 1 - y;
                for (int x = 0; x < width; x++)
                    if (row[x * 4 + 3] > 8) { minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, fromBottom); maxY = Math.Max(maxY, fromBottom); }
                var swap = previous; previous = row; row = swap;
            }
            if (maxX < 0) throw new InvalidDataException("Pusty sprite.");
            return (width, height, minX, maxX, minY, maxY);
        }

        static int Paeth(int a, int b, int c)
        {
            int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }
    }
}
