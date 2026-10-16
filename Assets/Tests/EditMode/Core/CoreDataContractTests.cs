using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Liczby z planu (dane/*.csv) muszą być tymi samymi liczbami, które leżą w danych źródłowych gry.
    // Strojenie T24 (GardenEconomyModel) jest osobną, jawną warstwą — pilnuje go CoreEconomyModelTests.
    public class CoreDataContractTests
    {
        static List<Dictionary<string, string>> Csv(string relative)
        {
            var lines = File.ReadAllLines(G.ProjectFile(relative)).Where(line => line.Trim().Length > 0).ToArray();
            string[] Split(string line) => line.TrimStart('﻿').Split(';').Select(cell => cell.Trim().Trim('"').Replace("\"\"", "\"")).ToArray();
            var header = Split(lines[0]);
            return lines.Skip(1).Select(line => { var cells = Split(line); return header.Select((name, i) => (name, value: cells[i])).ToDictionary(x => x.name, x => x.value); }).ToList();
        }

        static int[] Pair(string json) => json.Trim('[', ']').Split(',').Select(int.Parse).ToArray();

        [Test]
        public void PlanPlantTableIsTheGameRuleTable()
        {
            var plan = Csv("Docs/Plan/PLAN_PRODUKCJI/dane/rosliny.csv");
            Assert.That(plan.Count, Is.EqualTo(66), "biblia r.3.2: 66 rekordów");
            Assert.That(Rules.Source.Count, Is.EqualTo(66));
            var problems = new List<string>();
            void Check(string id, string field, object expected, object actual) { if (!Equals(expected, actual)) problems.Add(id + "." + field + ": plan " + expected + ", gra " + actual); }
            foreach (var row in plan)
            {
                string id = row["id"];
                Assert.That(Rules.SourceRule(id), Is.Not.Null, "brak reguły " + id);
                var yield = Pair(row["yield"]); var moisture = Pair(row["moisture"]);
                Check(id, "seedPrice", int.Parse(row["seedPrice"]), Rules.SourceInt(id, "seedPrice"));
                Check(id, "growMinutes", float.Parse(row["growMinutes"], System.Globalization.CultureInfo.InvariantCulture), Rules.SourceFloat(id, "growMinutes"));
                Check(id, "yieldMin", yield[0], Rules.SourceInt(id, "yieldMin"));
                Check(id, "yieldMax", yield[1], Rules.SourceInt(id, "yieldMax"));
                Check(id, "productPrice", int.Parse(row["productPrice"]), Rules.SourceInt(id, "productPrice"));
                Check(id, "moistureMin", (float)moisture[0], Rules.SourceFloat(id, "moistureMin"));
                Check(id, "moistureMax", (float)moisture[1], Rules.SourceFloat(id, "moistureMax"));
                Check(id, "dryRate", float.Parse(row["dryRate"], System.Globalization.CultureInfo.InvariantCulture), Rules.SourceFloat(id, "dryRate"));
                Check(id, "tolerance", float.Parse(row["tolerance"], System.Globalization.CultureInfo.InvariantCulture), Rules.SourceFloat(id, "tolerance"));
                Check(id, "family", row["family"], Rules.SourceText(id, "family"));
                Check(id, "rarity", row["rarity"], Rules.SourceText(id, "rarity"));
                Check(id, "sun", row["sun"], Rules.SourceText(id, "sun"));
                // Warunki odblokowania liczy GardenProgressionSourceData, nie PlantRule.
                var unlock = G.Call("GardenProgressionRules", "Species", id);
                Assert.That(unlock, Is.Not.Null, "brak warunku odblokowania " + id);
                Check(id, "unlock", int.Parse(row["unlock"]), G.Get<int>(unlock, "harvests"));
                Check(id, "reqLevel", int.Parse(row["reqLevel"]), G.Get<int>(unlock, "level"));
                Check(id, "dewPrice", int.Parse(row["dewPrice"]), G.Get<int>(unlock, "dewPrice"));
                Check(id, "needsGreenhouse", row["needsGreenhouse"] == "true", G.Get<bool>(unlock, "greenhouse"));
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void PlanWisdomTableIsTheGameLevelTable()
        {
            var plan = Csv("Docs/Plan/PLAN_PRODUKCJI/dane/madrosc-1-100.csv");
            var levels = G.Items(G.StaticField("GardenProgressionSourceData", "Levels"));
            Assert.That(levels.Length, Is.EqualTo(100), "D08: 100 poziomów");
            Assert.That(plan.Count, Is.EqualTo(levels.Length));
            for (int i = 0; i < levels.Length; i++)
            {
                Assert.That(G.Get<int>(levels[i], "level"), Is.EqualTo(int.Parse(plan[i]["level"])));
                Assert.That(G.Get<int>(levels[i], "points"), Is.EqualTo(int.Parse(plan[i]["reqPoints"])), "próg poziomu " + (i + 1));
                Assert.That(G.Get<string>(levels[i], "title"), Is.EqualTo(plan[i]["title"]));
            }
        }

        [Test]
        public void EveryGroundSpeciesHasArtAndARule()
        {
            var ground = G.Items(G.StaticField("GardenProgressionSourceData", "Species")).Where(rule => G.Get<bool>(rule, "supportedGround")).Select(rule => G.Get<string>(rule, "id")).ToArray();
            Assert.That(ground.Length, Is.EqualTo(30), "obecny kod: 30 gatunków gruntowych (pytanie P13: 1.0 = 22)");
            foreach (string id in ground)
            {
                Assert.That(Rules.CatalogIds, Does.Contain(id), id + " nie ma grafiki w katalogu sceny");
                Assert.That(Rules.Float(id, "growMinutes"), Is.GreaterThan(0f), id);
                Assert.That(Rules.Float(id, "tolerance"), Is.GreaterThan(0f), id + ": zbiór wymaga tolerancji");
                Assert.That(Rules.Int(id, "yieldMin"), Is.GreaterThanOrEqualTo(1), id);
                Assert.That(Rules.Int(id, "yieldMax"), Is.GreaterThanOrEqualTo(Rules.Int(id, "yieldMin")), id);
                Assert.That(G.Get<bool>(Rules.Rule(id), "needsGreenhouse"), Is.False, id);
            }
        }

#if UNITY_5_3_OR_NEWER
        // Gra czyta reguły z katalogu sceny, nie z JSON. Oba muszą być identyczne.
        [Test]
        public void SceneCatalogRulesAreTheSourceJson()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/Data/GardenSpeciesCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            var entries = G.Items(G.Get(catalog, "entries"));
            Assert.That(entries.Length, Is.EqualTo(Rules.CatalogIds.Count));
            var problems = new List<string>();
            foreach (var entry in entries)
            {
                var rule = G.Get(entry, "rule");
                string id = G.Get<string>(rule, "id");
                var source = Rules.SourceRule(id);
                Assert.That(source, Is.Not.Null, "katalog ma gatunek spoza JSON: " + id);
                foreach (var field in rule.GetType().GetFields())
                    if (!Equals(field.GetValue(rule), field.GetValue(source)) && !(field.FieldType == typeof(string) && string.IsNullOrEmpty((string)field.GetValue(rule)) && string.IsNullOrEmpty((string)field.GetValue(source))))
                        problems.Add(id + "." + field.Name + ": katalog " + field.GetValue(rule) + ", JSON " + field.GetValue(source));
                Assert.That(G.Items(G.Get(entry, "phases")).Length, Is.GreaterThanOrEqualTo(4), id + ": faza dojrzała potrzebna do zbioru i lotu plonu");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }
#endif
    }
}
