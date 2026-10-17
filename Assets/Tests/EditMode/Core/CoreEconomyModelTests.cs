using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // T24: model ekonomii (GardenEconomyModel) — kurs wymiany czas → D → monety/Mądrość. Docs/Plan/MODEL_EKONOMII.md.
    public class CoreEconomyModelTests
    {
        static double Value(double minutes) => (double)G.Call("GardenEconomyModel", "TimeValue", minutes);
        static double Const(string name) => Convert.ToDouble(G.StaticField("GardenEconomyModel", name), CultureInfo.InvariantCulture);
        static object Unlock(object source) => G.Call("GardenEconomyModel", "Unlock", source);
        static object[] SourceSpecies => G.Items(G.StaticField("GardenProgressionSourceData", "Species"));
        static IEnumerable<string> Ground => SourceSpecies.Where(r => G.Get<bool>(r, "supportedGround")).Select(r => G.Get<string>(r, "id"));

        // Zamknięty katalog 1.0 (biblia r.10): 20 gatunków gruntowych.
        public static readonly string[] Release = { "daisy", "radish", "lettuce", "pansy", "carrot", "sunflower", "cucumber", "marigold", "chamomile", "mint", "chives", "basil", "tulip", "daffodil", "strawberry", "tomato", "lavender", "wildstrawberry", "rose", "hydrangea" };
        // Niedoszacowane wobec kursu, ale nie przyspieszają tempa — zostają z planu (lista w MODEL_EKONOMII.md).
        static readonly string[] UnderValuedOnPurpose = { "daisy", "carrot" };

        static double Gross(object rule) => (G.Get<int>(rule, "yieldMin") + G.Get<int>(rule, "yieldMax")) / 2.0 * G.Get<int>(rule, "productPrice");
        static double ModelGross(object rule) => (double)G.Call("GardenEconomyModel", "ModelGross", rule);

        [Test]
        public void TimeValueFollowsTheGdcAnchors()
        {
            // GDC 2018 (relacja 4Gamer): pszenica 2 min = 1 D; własne 60 min ciastka = 6 D.
            Assert.That(Value(2), Is.EqualTo(1).Within(1e-9));
            Assert.That(Value(60), Is.EqualTo(6).Within(.6), "60 min ≈ 6 D (±10%)");
            Assert.That(Value(0), Is.EqualTo(0));
            Assert.That(Value(-5), Is.EqualTo(0));
            Assert.That(Value(double.NaN), Is.EqualTo(0));
            for (double t = 1; t < 3000; t *= 1.37)
            {
                Assert.That(Value(t * 1.37), Is.GreaterThan(Value(t)), "dłużej = więcej D");
                Assert.That(Value(2 * t), Is.LessThan(2 * Value(t)), "krzywa wklęsła: krótkie uprawy płacą więcej na godzinę, długie więcej za zbiór");
            }
        }

        [Test]
        public void NoCropIsAnOutstandingMoneyMaker()
        {
            // GDC 2018: przybliżone wartości chronią przed „wyjątkowo opłacalną uprawą, którą wszyscy sadzą bez przerwy”.
            // Żaden gatunek gruntowy (z bylinami liczonymi od odrostu) nie płaci więcej niż kurs + 25%.
            var problems = new List<string>();
            foreach (string id in Ground)
            {
                var rule = Rules.Rule(id);
                double ratio = Gross(rule) / ModelGross(rule);
                if (ratio > 1.25) problems.Add(id + ": plon " + Gross(rule) + " = " + ratio.ToString("0.00", CultureInfo.InvariantCulture) + " × kursu");
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
            // Przed T24 szczypiorek (bylina, odrost 9,9 min) płacił 1,84 × kursu — i to on rozpędzał gospodarkę.
            Assert.That(Gross(Rules.SourceRule("chives")) / ModelGross(Rules.SourceRule("chives")), Is.GreaterThan(1.8));
        }

        [Test]
        public void AnnualSeedsLeaveAProfitAndUnderValuedCropsAreListed()
        {
            foreach (string id in Ground)
            {
                var rule = Rules.Rule(id);
                double ratio = Gross(rule) / ModelGross(rule);
                if (ratio < .75) Assert.That(UnderValuedOnPurpose, Does.Contain(id), id + ": niedoszacowany (" + ratio.ToString("0.00", CultureInfo.InvariantCulture) + " × kursu) — dopisz do listy albo popraw");
                if (G.Get<string>(rule, "family") == "perennial") continue;
                Assert.That(G.Get<int>(rule, "seedPrice"), Is.LessThanOrEqualTo(Math.Floor(Gross(rule) * .75)), id + ": nasiono zjada zysk (> ¾ plonu)");
            }
        }

        [Test]
        public void WisdomComesFromHarvestValueNotFromTaps()
        {
            foreach (string field in new[] { "PlantWisdom", "WaterWisdom", "DrainWisdom", "WellWisdom" })
                Assert.That(Const(field), Is.EqualTo(0), field + ": dotknięcie nie tworzy wartości (P6/S2)");
            double rate = Const("WisdomPerD");
            foreach (string id in Ground)
            {
                var rule = Rules.Rule(id);
                int wisdom = (int)G.Call("GardenEconomyModel", "HarvestWisdom", rule);
                double expected = (double)G.Call("GardenEconomyModel", "CycleValue", rule) * rate;
                Assert.That(wisdom, Is.GreaterThanOrEqualTo(1), id);
                Assert.That(Math.Abs(wisdom - Math.Max(1, expected)), Is.LessThanOrEqualTo(.5 + 1e-9), id + ": Mądrość = D × kurs (zaokrąglone, min. 1)");
            }
            // Dłuższy cykl = więcej Mądrości za zbiór, mniej na godzinę rabaty.
            int radish = (int)G.Call("GardenEconomyModel", "HarvestWisdom", Rules.Rule("radish"));
            int rose = (int)G.Call("GardenEconomyModel", "HarvestWisdom", Rules.Rule("rose"));
            Assert.That(rose, Is.GreaterThan(radish));
            Assert.That(rose / 300.0, Is.LessThan(radish / 12.0));
            // Prośba Haliny: 1,6 × wartość oddanych sztuk, co najmniej 1 punkt; dawniej stałe 15.
            int order = (int)G.Call("GardenEconomyModel", "OrderWisdom", Rules.Rule("pansy"), 3);
            Assert.That(order, Is.InRange(1, 14));
            Assert.That((int)G.Call("GardenEconomyModel", "OrderWisdom", Rules.Rule("pansy"), 0), Is.EqualTo(0));
        }

        [Test]
        public void PlotPairsOpenByWisdomLevelAtPlanPrices()
        {
            var levels = (int[])G.StaticField("GardenEconomyModel", "PlotPairLevels");
            Assert.That(levels.Length, Is.EqualTo(9), "pary 7–8 … 23–24");
            Assert.That(levels[0], Is.EqualTo(1), "arch §8 dzień 1: pierwsza para zaraz po pierwszej sprzedaży");
            for (int i = 1; i < levels.Length; i++) Assert.That(levels[i], Is.GreaterThan(levels[i - 1]), "para " + (i + 1));
            Assert.That(levels.Last(), Is.LessThanOrEqualTo(25), "24 rabaty w zakresie 1.0 (Mądrość 1–25)");
            for (int count = 6, i = 0; count < 24; count += 2, i++)
            {
                Assert.That((int)G.Call("GardenEconomyModel", "PlotPairLevel", count), Is.EqualTo(levels[i]));
                Assert.That(GardenSim.ExpansionPrice(count), Is.EqualTo(40 + 40 * i), "biblia r.3.3: ceny par bez zmian");
#if UNITY_5_3_OR_NEWER
                // GardenExpansion to MonoBehaviour — poza Unity nie jest kompilowany.
                Assert.That((int)G.Call("GardenExpansion", "RequiredLevelFor", count), Is.EqualTo(levels[i]), "GardenExpansion używa modelu");
                Assert.That((int)G.Call("GardenExpansion", "ExpansionPrice", count), Is.EqualTo(40 + 40 * i), "GardenExpansion: ceny par bez zmian");
#endif
            }
            Assert.That((int)G.Call("GardenEconomyModel", "PlotPairLevel", 24), Is.EqualTo(int.MaxValue), "po 24 nie ma kolejnej pary w 1.0");
        }

        [Test]
        public void UnlockThresholdsKeepPlanOrderAndStayReachable()
        {
            double factor = Const("UnlockHarvestFactor");
            var tuned = SourceSpecies.Where(r => G.Get<bool>(r, "supportedGround")).Select(r => new { source = r, effective = Unlock(r) }).ToArray();
            // Tempo odkryć (T24, Kacper 16.10 23:40 pkt 5–6): tylko gatunki z GardenEconomyModel.DiscoveryLevels dostają drugą drogę przez stopień 3.
            var paced = (string[])G.StaticField("GardenEconomyModel", "DiscoveryLevelSpecies");
            Assert.That(paced, Is.EquivalentTo(new[] { "lettuce", "marigold", "daffodil", "chamomile" }));
            var gifts = Enumerable.Range(2, 19).Select(level => (string)G.Call("GardenProgressionRules", "Gift", level)).Where(id => id != null).ToArray();
            foreach (var pair in tuned)
            {
                string id = G.Get<string>(pair.source, "id");
                int sourceHarvests = G.Get<int>(pair.source, "harvests"), harvests = G.Get<int>(pair.effective, "harvests");
                Assert.That(harvests, Is.LessThan(900), id + ": próg ≥ 900 = „nigdy” w GardenProgressionRules.Eligible");
                Assert.That(harvests, Is.EqualTo(Math.Min(899, sourceHarvests * factor)), id);
                int sourceLevel = G.Get<int>(pair.source, "level"), level = G.Get<int>(pair.effective, "level");
                if (paced.Contains(id))
                {
                    Assert.That((sourceLevel, level), Is.EqualTo((1, 3)), id + ": druga droga przez stopień 3, próg zbiorów bez zmian");
                    Assert.That(gifts, Does.Not.Contain(id), id + ": prezenty awansów zostają z planu");
                }
                else Assert.That(level, Is.EqualTo(sourceLevel), id + ": stopień z planu (prezenty 2–10)");
                Assert.That(G.Get<bool>(pair.effective, "supportedGround"), Is.True);
            }
            // Każda nowa droga przez stopień jest na liście zmian z powodem.
            var levelChanges = Changes().Where(c => G.Get<string>(c, "field") == "reqLevel").ToArray();
            Assert.That(levelChanges.Select(c => G.Get<string>(c, "species")), Is.EquivalentTo(paced));
            foreach (var change in levelChanges) Assert.That(G.Get<string>(change, "reason"), Does.StartWith("tempo odkryć"));
            // Kolejność progów zbiorów z planu zachowana.
            var bySource = tuned.OrderBy(p => G.Get<int>(p.source, "harvests")).Select(p => G.Get<int>(p.effective, "harvests")).ToArray();
            Assert.That(bySource, Is.Ordered);
            // Gatunki spoza gruntu i fabularne bez zmian.
            foreach (var rule in SourceSpecies.Where(r => !G.Get<bool>(r, "supportedGround")))
                Assert.That(Unlock(rule), Is.SameAs(rule), G.Get<string>(rule, "id"));
            Assert.That(G.Call("GardenProgressionRules", "EffectiveSpecies", "radish"), Is.Not.Null);
        }

        [Test]
        public void TuningNeverTouchesTheSourceAndListsEveryChange()
        {
            var source = Rules.SourceRule("chives");
            int before = G.Get<int>(source, "yieldMax");
            var tuned = G.Call("GardenEconomyModel", "Apply", source);
            Assert.That(tuned, Is.Not.SameAs(source), "strojenie robi kopię");
            Assert.That(G.Get<int>(source, "yieldMax"), Is.EqualTo(before), "źródło (asset katalogu) bez zmian");
            Assert.That(G.Call("GardenEconomyModel", "Apply", source), Is.SameAs(tuned), "ta sama kopia przy kolejnym wywołaniu");
            Assert.That(G.Call("GardenEconomyModel", "Apply", Rules.SourceRule("radish")), Is.SameAs(Rules.SourceRule("radish")), "gatunek bez zmian = ten sam obiekt");
            Assert.That(G.Call("GardenEconomyModel", "Apply", new object[] { null }), Is.Null);

            var changes = Changes();
            Assert.That(changes, Is.Not.Empty);
            foreach (var change in changes)
            {
                Assert.That(G.Get<string>(change, "reason"), Is.Not.Empty, G.Get<string>(change, "species") + "." + G.Get<string>(change, "field"));
                Assert.That(G.Get<double>(change, "tuned"), Is.Not.EqualTo(G.Get<double>(change, "plan")));
            }
            // Każda różnica efektywnej reguły względem planu jest na liście zmian.
            var listed = new HashSet<string>(changes.Select(c => G.Get<string>(c, "species") + "." + G.Get<string>(c, "field")));
            foreach (var pair in Rules.Source)
                foreach (string field in new[] { "growMinutes", "seedPrice", "productPrice", "yieldMin", "yieldMax" })
                {
                    var plan = pair.Value.GetType().GetField(field).GetValue(pair.Value);
                    var game = Rules.All[pair.Key].GetType().GetField(field).GetValue(Rules.All[pair.Key]);
                    if (!Equals(plan, game)) Assert.That(listed, Does.Contain(pair.Key + "." + field), "niezgłoszona zmiana");
                }
        }

        public static object[] Changes()
        {
            var lookup = Rules.SourceLookup();
            var unlocks = Array.CreateInstance(G.T("GardenSpeciesUnlock"), SourceSpecies.Length);
            for (int i = 0; i < SourceSpecies.Length; i++) unlocks.SetValue(SourceSpecies[i], i);
            return G.Items(G.Call("GardenEconomyModel", "Changes", lookup, unlocks));
        }

        [Test]
        public void WritesTheModelTable()
        {
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "model-ekonomii-tabela.md"), Table(), new UTF8Encoding(false));
            Assert.That(File.Exists(Path.Combine(folder, "model-ekonomii-tabela.md")), Is.True);
        }

        static string F(double value) => value.ToString(value == Math.Floor(value) ? "0" : "0.#", CultureInfo.InvariantCulture);

        public static string Table()
        {
            var md = new StringBuilder();
            md.Append("| Gatunek | 1.0 | Rodzaj | Czas (min) | Cykl (min) | D | Nasiono plan → gra | Plon plan → gra | Cena szt. | Brutto plan → gra | Kurs (D × 3,3) | Plan/kurs | Mądrość/zbiór przed → po | Próg zbiorów plan → gra | Stopień |\n");
            md.Append("|---|---|---|---:|---:|---:|---|---|---:|---|---:|---:|---|---|---:|\n");
            var order = SourceSpecies.Where(r => G.Get<bool>(r, "supportedGround")).OrderBy(r => G.Get<int>(G.Call("GardenEconomyModel", "Unlock", r), "harvests")).ThenBy(r => G.Get<int>(r, "level")).ToArray();
            foreach (var unlock in order)
            {
                string id = G.Get<string>(unlock, "id");
                var plan = Rules.SourceRule(id); var game = Rules.Rule(id);
                var effective = Unlock(unlock);
                string arrow(object a, object b) => Equals(a, b) ? a.ToString() : a + " → **" + b + "**";
                string yield(object r) => G.Get<int>(r, "yieldMin") + "–" + G.Get<int>(r, "yieldMax");
                int before = (int)G.Call("GardenProgressionRules", "HarvestPoints", G.Get<string>(plan, "rarity")) + 4; // zbiór + sadzenie 2 + podlanie 2
                int after = (int)G.Call("GardenEconomyModel", "HarvestWisdom", game);
                md.Append("| " + G.Get<string>(plan, "name") + " (`" + id + "`) | " + (Release.Contains(id) ? "tak" : "—") + " | " + (G.Get<string>(plan, "family") == "perennial" ? "bylina" : "jednoroczna")
                    + " | " + F(G.Get<float>(game, "growMinutes")) + " | " + F(Math.Round((double)G.Call("GardenEconomyModel", "CycleMinutes", game), 1)) + " | " + F(Math.Round((double)G.Call("GardenEconomyModel", "CycleValue", game), 2))
                    + " | " + arrow(G.Get<int>(plan, "seedPrice"), G.Get<int>(game, "seedPrice")) + " | " + (yield(plan) == yield(game) ? yield(plan) : yield(plan) + " → **" + yield(game) + "**")
                    + " | " + G.Get<int>(game, "productPrice") + " | " + (Gross(plan) == Gross(game) ? F(Gross(plan)) : F(Gross(plan)) + " → **" + F(Gross(game)) + "**")
                    + " | " + F(Math.Round(ModelGross(game), 1)) + " | " + (Gross(plan) / ModelGross(plan)).ToString("0.00", CultureInfo.InvariantCulture)
                    + " | ~" + before + " → " + after + " | " + arrow(G.Get<int>(unlock, "harvests"), G.Get<int>(effective, "harvests")) + " | " + (G.Get<int>(unlock, "level") > 1 ? G.Get<int>(unlock, "level").ToString(CultureInfo.InvariantCulture) : "—") + " |\n");
            }
            md.Append("\nZmiany względem planu (GardenEconomyModel.Changes):\n\n| Gatunek | Pole | Plan | Gra | Powód |\n|---|---|---:|---:|---|\n");
            foreach (var change in Changes().Where(c => G.Get<string>(c, "field") != "unlockHarvests"))
                md.Append("| " + G.Get<string>(change, "species") + " | " + G.Get<string>(change, "field") + " | " + F(G.Get<double>(change, "plan")) + " | " + F(G.Get<double>(change, "tuned")) + " | " + G.Get<string>(change, "reason") + " |\n");
            md.Append("\nPary rabat: stopień / cena\n\n| Para | Rabaty | Stopień Mądrości | Cena (plan) |\n|---:|---|---:|---:|\n");
            var levels = (int[])G.StaticField("GardenEconomyModel", "PlotPairLevels");
            for (int i = 0; i < levels.Length; i++) md.Append("| " + (i + 1) + " | " + (7 + 2 * i) + "–" + (8 + 2 * i) + " | " + levels[i] + " | " + (40 + 40 * i) + " |\n");
            return md.ToString();
        }
    }
}
