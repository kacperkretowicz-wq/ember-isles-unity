#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ogrodek.Tests.Core
{
    // Zapis: każde pole bieżącego schematu (7) przeżywa zapis i odczyt, migracje nie gubią domen, zepsuty plik nie wywraca gry.
    // Uzupełnia T15 (etapy przerwania, .bak, hash) o pełne porównanie pól.
    public class CoreSaveTests
    {
        sealed class Folder : IDisposable
        {
            public readonly string Dir, File;
            public Folder()
            {
                Dir = Path.Combine(Path.GetTempPath(), "rdzen-zapis-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Dir);
                File = Path.Combine(Dir, "garden.json");
            }
            public void Dispose() { if (Directory.Exists(Dir)) Directory.Delete(Dir, true); }
        }

        static int Schema => (int)G.StaticField("GardenCultivationClock", "SaveSchema");
        static object Repo(string file) => G.New("GardenSaveRepository", file, null);
        static object Load(string file) => G.CallOn(Repo(file), "Load");
        static void Write(string file, object save) => G.CallOn(Repo(file), "Write", save);

        static object Make(string type, params object[] fields)
        {
            var item = G.New(type);
            for (int i = 0; i < fields.Length; i += 2) G.Set(item, (string)fields[i], fields[i + 1]);
            return item;
        }

        static object FullPlant(string species, long cycle) => Make("GardenPlantState",
            "species", species, "planted", true, "growth", .5f, "moisture", 61.5f, "inventory", 1, "cycles", 2, "seeds", 1, "watered", 3,
            "cycleId", cycle, "plantedAtMs", Saves.Now - 3600000d, "stress", .5d, "stressTotal", 1.25d, "rainMm", 2.5d,
            "stressKind", "dry", "color", "pink", "careTracked", true, "weak", true, "nibbled", true, "hardened", true, "gift", true);

        static object Lot(string quality, string color, int count, double at) => Make("GardenCropLot", "quality", quality, "color", color, "count", count, "ageKnown", true, "harvestedAtMs", at);

        static object Bouquet(int id) => Make("GardenBouquet", "id", id, "value", 5, "vessel", "jar", "shape", "round", "createdAt", Saves.Now - 7000d,
            "stems", G.Arr("GardenBouquetStem", Make("GardenBouquetStem", "id", "daisy", "color", "pink", "quality", "fine"), Make("GardenBouquetStem", "id", "tulip", "color", "red", "quality", "grand")));

        // Zapis, w którym żadne pole nie ma wartości domyślnej. Nowe pole bez wartości zatrzyma test.
        static object Full()
        {
            string[] species = { "daisy", "radish", "tulip", "rose", "pansy", "sunflower", "daisy", "lavender" };
            return Make("UnityGardenSave",
                "schema", Schema, "coins", 4321, "water", 17, "harvests", 9, "wellTotalDrawn", 300, "carePoints", 77, "wisdom", 13, "dew", 2,
                "seed", 777u, "rainRewardWindow", 123L, "nextPlantCycleId", 50L, "nextCareOperation", 31L, "wellReadyAtMs", Saves.Now + 60000d,
                "halinaRoseWatered", true, "tutorialProfile", 1,
                "plants", G.Arr("GardenPlantState", species.Select((id, i) => FullPlant(id, 10 + i)).ToArray()),
                "preservedPlots", G.Arr("GardenPlantState", FullPlant("rose", 40), FullPlant("daisy", 41)),
                "stock", G.Arr("GardenStock",
                    Make("GardenStock", "species", "daisy", "inventory", 5, "seeds", 2, "lotsInitialized", true,
                        "lots", G.Arr("GardenCropLot", Lot("plain", "white", 2, Saves.Now - 1000d), Lot("fine", "pink", 3, Saves.Now - 2000d))),
                    Make("GardenStock", "species", "radish", "inventory", 4, "seeds", 7, "lotsInitialized", true,
                        "lots", G.Arr("GardenCropLot", Lot("grand", "red", 4, Saves.Now - 3000d)))),
                "unlockedSpecies", new[] { "daisy", "radish", "tulip" },
                "acceptedActions", G.Arr("GardenAcceptedAction", Make("GardenAcceptedAction", "operationId", "care-30", "sourceCycleId", 10L, "reason", "harvest",
                    "bed", 1, "coinsDelta", 1, "dewDelta", 1, "itemDelta", 2, "quality", "fine", "species", "daisy", "color", "pink", "atMs", Saves.Now - 500d,
                    "committed", true, "presentation", "finished")),
                "story", Make("GardenStoryState", "chapter", 1, "progress", new[] { 2, 60, 8 }, "claimed", new[] { "first_spring" }),
                "neighborOrders", Make("GardenNeighborOrderState", "done", 3, "seq", 4, "giftIds", new[] { "can" }, "restUntilMs", Saves.Now + 120000d,
                    "current", Make("GardenNeighborOrder", "id", 4, "kind", "plant", "itemId", "tulip", "wish", "na parapet", "count", 3, "reward", 26, "createdAt", Saves.Now - 5000d)),
                "bouquets", Make("GardenBouquetState", "nextId", 7, "totalEarned", 40, "halinaGifts", 2, "halinaBond", 2,
                    "owned", G.Arr("GardenBouquet", Bouquet(5)), "displayPending", G.Arr("GardenBouquet", Bouquet(6))),
                "clock", Make("GardenClockState", "lastSimAtMs", Saves.Now, "lastSeenAtMs", Saves.Now + 1000d, "skippedMs", 3000d, "vacation", true),
                "weatherHistory", Make("GardenWeatherHistory", "intervals", G.Arr("GardenWeatherInterval",
                    Make("GardenWeatherInterval", "fromMs", Saves.Now - 7200000d, "toMs", Saves.Now - 3600000d, "temp", 16d, "rain", 1d, "wind", 14d, "cloud", 82d, "source", "observed-demo"),
                    Make("GardenWeatherInterval", "fromMs", Saves.Now - 3600000d, "toMs", Saves.Now, "temp", 18d, "rain", .5d, "wind", 8d, "cloud", 45d, "source", "observed-demo"))),
                "progression", Make("GardenProgressionState", "initialized", true, "celebrated", 3, "harvestedSpecies", new[] { "daisy", "radish" },
                    "speciesAtMs", Saves.Now - 600000d, "speciesInMoment", 1),
                "tutorial", Make("GardenTutorialSave", "step", "sell", "welcomeLine", 1, "skipped", true, "completedAtMs", Saves.Now - 100d, "giftPlot", 1,
                    "giftUsed", true, "stepAtMs", Saves.Now - 200d, "idleDismissals", 2, "helpAsked", true, "customerWaiting", true, "saleClaimed", true,
                    "customerSpecies", "daisy", "customerQuality", "fine", "customerColor", "pink", "customerCount", 1, "customerUnit", 3,
                    "firstDayRevealed", "2026-10-16", "firstDayOpened", "2026-10-17"),
                "map", Make("GardenMapState", "initialized", true,
                    "bought", G.Arr("GardenMapPurchase", Make("GardenMapPurchase", "id", "szklarnia-1", "atMs", Saves.Now - 9000d, "coins", 420))),
                "decor", Make("GardenDecorState", "initialized", true, "nextId", 4L,
                    "items", G.Arr("GardenDecorItem",
                        Make("GardenDecorItem", "id", 1L, "type", "bench", "x", 5f, "z", 6.5f, "rot", 1, "stored", true, "coins", 150, "boughtAtMs", Saves.Now - 8000d),
                        Make("GardenDecorItem", "id", 3L, "type", "lantern", "x", -2.5f, "z", 9.5f, "rot", 2, "stored", true, "coins", 120, "boughtAtMs", Saves.Now - 4000d)),
                    "undo", Make("GardenDecorUndo", "kind", "move", "id", 3L, "x", 3.5f, "z", 8.5f, "rot", 3, "stored", true, "coins", 1, "atMs", Saves.Now - 3000d)),
                "stall", Make("GardenStallSave", "pendingOperationId", "stall-9", "pendingSpecies", "daisy", "pendingQuality", "plain", "pendingColor", "white",
                    "pendingCount", 1, "pendingUnit", 2, "pendingTutorial", true, "nextOperation", 10, "buyers", 1, "buyersAtMs", Saves.Now - 60000d,
                    "receipts", G.Arr("GardenStallReceipt", Make("GardenStallReceipt", "operationId", "stall-8", "outcome", "committed", "coins", 6, "count", 2,
                        "species", "daisy", "quality", "fine", "color", "pink"))));
        }

        static bool Leaf(Type type) => type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal);

        static IEnumerable<FieldInfo> Fields(Type type) => type.GetFields(BindingFlags.Public | BindingFlags.Instance);

        static void CollectDefaults(object value, string path, List<string> found)
        {
            foreach (var field in Fields(value.GetType()))
            {
                object item = field.GetValue(value);
                string at = path + "." + field.Name;
                if (item == null || item is string text && text.Length == 0 || item is Array array && array.Length == 0 ||
                    Leaf(field.FieldType) && field.FieldType != typeof(string) && item.Equals(Activator.CreateInstance(field.FieldType))) { found.Add(at); continue; }
                if (item is Array elements) { for (int i = 0; i < elements.Length; i++) if (!Leaf(elements.GetValue(i).GetType())) CollectDefaults(elements.GetValue(i), at + "[" + i + "]", found); }
                else if (!Leaf(field.FieldType)) CollectDefaults(item, at, found);
            }
        }

        // JsonUtility zapisuje null tekst jako "", a brak tablicy jako []. Poza tym wszystko ma wrócić bez zmian.
        static void Compare(object expected, object actual, string path, List<string> differences, ISet<string> skip)
        {
            if (skip.Contains(path)) return;
            if (expected == null || actual == null)
            {
                bool emptyText = (expected == null || expected as string == "") && (actual == null || actual as string == "");
                if (!emptyText && !(expected == null && actual is Array a && a.Length == 0)) differences.Add(path + ": " + (expected ?? "null") + " → " + (actual ?? "null"));
                return;
            }
            var type = expected.GetType();
            if (Leaf(type)) { if (!expected.Equals(actual)) differences.Add(path + ": " + expected + " → " + actual); return; }
            if (expected is Array left)
            {
                var right = (Array)actual;
                if (left.Length != right.Length) { differences.Add(path + ": długość " + left.Length + " → " + right.Length); return; }
                for (int i = 0; i < left.Length; i++) Compare(left.GetValue(i), right.GetValue(i), path + "[" + i + "]", differences, skip);
                return;
            }
            foreach (var field in Fields(type)) Compare(field.GetValue(expected), field.GetValue(actual), path + "." + field.Name, differences, skip);
        }

        static List<string> Differences(object expected, object actual, params string[] skip)
        {
            var list = new List<string>();
            Compare(expected, actual, "save", list, new HashSet<string>(skip));
            return list;
        }

        [Test]
        public void FixtureSetsEverySavedField()
        {
            var missing = new List<string>();
            CollectDefaults(Full(), "save", missing);
            Assert.That(missing, Is.Empty, "Nowe pole zapisu bez wartości w teście roundtrip — dopisz je do Full(): " + string.Join(", ", missing));
        }

        [Test]
        public void EveryFieldOfTheCurrentSchemaSurvivesWriteAndLoad()
        {
            using (var folder = new Folder())
            {
                Write(folder.File, Full());
                var loaded = Load(folder.File);
                var diff = Differences(Full(), loaded);
                Assert.That(diff, Is.Empty, string.Join("\n", diff));
                // Drugi obieg (zapis wczytanego) też niczego nie zmienia.
                Write(folder.File, loaded);
                diff = Differences(Full(), Load(folder.File));
                Assert.That(diff, Is.Empty, string.Join("\n", diff));
            }
        }

        [Test]
        public void SchemaFourGainsProgressionAndKeepsEveryOtherField()
        {
            using (var folder = new Folder())
            {
                var old = Full();
                G.Set(old, "schema", 4);
                G.Set(old, "progression", null);
                File.WriteAllText(folder.File, JsonUtility.ToJson(old, true));
                var loaded = Load(folder.File);
                var diff = Differences(Full(), loaded, "save.schema", "save.progression");
                Assert.That(diff, Is.Empty, string.Join("\n", diff));
                var progression = G.Get(loaded, "progression");
                Assert.That(G.Get<bool>(progression, "initialized"), Is.True);
                Assert.That(G.Get<int>(progression, "celebrated"), Is.EqualTo(3), "13 + 77 = 90 pkt = poziom 3, uznany bez wypłaty");
                Write(folder.File, loaded);
                var again = Load(folder.File);
                Assert.That(G.Get<int>(again, "schema"), Is.EqualTo(Schema));
                diff = Differences(Full(), again, "save.progression");
                Assert.That(diff, Is.Empty, string.Join("\n", diff));
            }
        }

        // Schema 6 (odblokowania mapy): stary zapis dostaje pustą domenę mapy, a Halina może od razu przyjść z prośbą.
        [Test]
        public void SchemaFiveGainsAnEmptyMapAndKeepsEveryOtherField()
        {
            using (var folder = new Folder())
            {
                var old = Full();
                G.Set(old, "schema", 5);
                G.Set(old, "map", null);
                G.Set(G.Get(old, "neighborOrders"), "restUntilMs", 0d);
                File.WriteAllText(folder.File, JsonUtility.ToJson(old, true));
                var loaded = Load(folder.File);
                var diff = Differences(Full(), loaded, "save.schema", "save.map", "save.neighborOrders.restUntilMs");
                Assert.That(diff, Is.Empty, string.Join("\n", diff));
                var map = G.Get(loaded, "map");
                Assert.That(G.Get<bool>(map, "initialized"), Is.True);
                Assert.That(G.Items(G.Get(map, "bought")), Is.Empty, "stary zapis nie ma kupionych miejsc");
                Assert.That(Saves.Plants(loaded).Length, Is.EqualTo(8), "kupiona wcześniej para zostaje (pary = liczba rabat)");
                Assert.That((bool)G.Call("GardenMapUnlocks", "IsUnlocked", loaded, "para-08"), Is.True);
                Assert.That(G.Get<double>(G.Get(loaded, "neighborOrders"), "restUntilMs"), Is.Zero);
                Write(folder.File, loaded);
                var again = Load(folder.File);
                Assert.That(G.Get<int>(again, "schema"), Is.EqualTo(Schema));
                Assert.That(G.Get<bool>(G.Get(again, "map"), "initialized"), Is.True);
                diff = Differences(Full(), again, "save.map", "save.neighborOrders.restUntilMs");
                Assert.That(diff, Is.Empty, string.Join("\n", diff));
            }
        }

        // Zła domena mapy albo odpoczynku Haliny nie wchodzi do gry: wraca dobra kopia .bak.
        [TestCase("duplicate")]
        [TestCase("negative")]
        [TestCase("rest")]
        public void BrokenMapOrRestFallsBackToTheBackup(string broken)
        {
            using (var folder = new Folder())
            {
                Write(folder.File, Full());
                File.Copy(folder.File, folder.File + ".bak");
                var bad = Full();
                var map = G.Get(bad, "map");
                var first = G.Items(G.Get(map, "bought"))[0];
                if (broken == "duplicate") G.Set(map, "bought", G.Arr("GardenMapPurchase", first, Make("GardenMapPurchase", "id", "szklarnia-1", "atMs", Saves.Now, "coins", 0)));
                if (broken == "negative") G.Set(first, "coins", -1);
                if (broken == "rest") G.Set(G.Get(bad, "neighborOrders"), "restUntilMs", -5d);
                File.WriteAllText(folder.File, JsonUtility.ToJson(bad, true));
                LogAssert.Expect(LogType.Warning, new Regex("^Nie można odczytać zapisu Unity \\(główny, FormatException\\)\\.$"));
                var loaded = Load(folder.File);
                Assert.That(loaded, Is.Not.Null);
                Assert.That(Differences(Full(), loaded), Is.Empty);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void LegacySchemaKeepsStoryOrdersBouquetsTutorialAndStall(int schema)
        {
            using (var folder = new Folder())
            {
                var old = Full();
                G.Set(old, "schema", schema);
                G.Set(old, "progression", null);
                // Przed schema 4 nie było partii jakości: sam licznik plonów.
                G.Set(old, "stock", G.Arr("GardenStock", Make("GardenStock", "species", "daisy", "inventory", 5, "seeds", 2)));
                File.WriteAllText(folder.File, JsonUtility.ToJson(old, true));
                var loaded = Load(folder.File);
                Assert.That(loaded, Is.Not.Null);
                var diff = Differences(Full(), loaded, "save.schema", "save.progression", "save.stock");
                Assert.That(diff, Is.Empty, string.Join("\n", diff));
                var stock = Saves.Stock(loaded, "daisy");
                Assert.That(G.Get<int>(stock, "inventory"), Is.EqualTo(5));
                Assert.That(G.Get<int>(stock, "seeds"), Is.EqualTo(2));
                Write(folder.File, loaded);
                var again = Load(folder.File);
                Assert.That(G.Get<int>(again, "schema"), Is.EqualTo(Schema));
                Assert.That(Saves.Coins(again), Is.EqualTo(4321));
                Assert.That(G.Get<int>(Saves.Stock(again, "daisy"), "inventory"), Is.EqualTo(5));
            }
        }

        [TestCase("")]
        [TestCase("   \n")]
        [TestCase("null")]
        [TestCase("{")]
        [TestCase("{\"schema\":5,\"coins\":12")]
        [TestCase("\u0000\u0000\u0000")]
        [TestCase("{\"schema\":5,\"coins\":12}")]
        public void BrokenOrEmptyFileFallsBackToTheBackupWithoutThrowing(string content)
        {
            using (var folder = new Folder())
            {
                Write(folder.File, Full());
                File.Copy(folder.File, folder.File + ".bak");
                File.WriteAllText(folder.File, content);
                LogAssert.Expect(LogType.Warning, new Regex("^Nie można odczytać zapisu Unity \\(główny, [A-Za-z]+\\)\\.$"));
                var loaded = Load(folder.File);
                Assert.That(loaded, Is.Not.Null, "dobra kopia .bak musi wrócić");
                Assert.That(Differences(Full(), loaded), Is.Empty);
                Assert.That(File.ReadAllText(folder.File), Is.EqualTo(content), "odczyt nie nadpisuje pliku");
            }
        }

        [Test]
        public void InterruptedWriteLeavesThePreviousSaveIntact()
        {
            foreach (string stage in new[] { "snapshot", "disk", "temporary", "validated" })
                using (var folder = new Folder())
                {
                    Write(folder.File, Full());
                    var repo = Repo(folder.File);
                    G.Set(repo, "InterruptAfter", stage);
                    var changed = Full();
                    G.Set(changed, "coins", 1);
                    Assert.Throws<IOException>(() => G.CallOn(repo, "Write", changed), stage);
                    var diff = Differences(Full(), Load(folder.File));
                    Assert.That(diff, Is.Empty, stage + ": " + string.Join("\n", diff));
                }
        }

        // Mechanizm błędu z fantomowym zamówieniem: JsonUtility i scena nie znają null dla klas.
        [Test]
        public void MissingOrderComesBackAsAnEmptyOrderObject()
        {
            var save = Full();
            G.Set(G.Get(save, "neighborOrders"), "current", null);
            var loaded = JsonUtility.FromJson(JsonUtility.ToJson(save), G.T("UnityGardenSave"));
            var current = G.Get(G.Get(loaded, "neighborOrders"), "current");
            Assert.That(current, Is.Not.Null, "Unity odtwarza brakujące zamówienie jako pusty obiekt");
            Assert.That(G.Get<int>(current, "id"), Is.EqualTo(0));
            Assert.That(G.Get<string>(current, "itemId"), Is.Empty);
        }
    }
}
#endif
