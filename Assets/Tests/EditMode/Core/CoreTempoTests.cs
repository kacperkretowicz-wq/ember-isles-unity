using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // T24: tempo pierwszego tygodnia (poziomy 1–10) według modelu ekonomii (Docs/Plan/MODEL_EKONOMII.md).
    // Cele z arch §8 „Tempo” i „Rytm po trzecim dniu”. Test FAILuje, gdy tempo wraca do stanu sprzed T24 (4–6× za szybko).
    public class CoreTempoTests
    {
        // Rozsądny gracz (~1,5 h dziennie): rano, w przerwie, wieczorem.
        public static SimSession[] Reasonable => new[] { new SimSession(8, 30), new SimSession(13, 20), new SimSession(20, 40) };
        public static SimSession[] Daily => CoreThreeDaySimulationTests.Daily;
        public static SimSession[] OneHour => CoreThreeDaySimulationTests.AfterEightHours;
        public const int Days = 7;

        // ---------- cele (każdy z odnośnikiem do planu) ----------
        // arch §8 „Tempo”: po samouczku jedna nowość co 10–15 min aktywnej gry przez pierwsze 3 h → 12–18 chwil.
        // Symulator widzi gatunki, awanse i oferty par. Arch §8 dni 1–3 dokłada 4 funkcje, których gra jeszcze nie ma
        // (Urządź, prośba Basi, Okolica, wygodna pielęgnacja) — stąd 8–14 chwil w symulacji = 12–18 w grze.
        public const int FirstHours = 180, PlannedFeatures = 4, MinMoments = 12 - PlannedFeatures, MaxMoments = 18 - PlannedFeatures;
        // Ten sam cel w pierwszej godzinie po samouczku: najwyżej 7 chwil z nowością (jedna na ~8,5 min; przed T24 21–25 nowości).
        public const int FirstHourMaxMoments = 7;
        // arch §8 „Nie otwieramy kilku nowości naraz”: najwyżej 3 nowe rzeczy (gatunki, pary) w jednej chwili; sam awans ich nie dokłada.
        public const int MaxNoveltiesAtOnce = 3;
        // arch §8 „Rytm po trzecim dniu”: tydzień 1 = 1–2 pary rabat (8–10 rabat).
        public const int Week1MinBeds = 8, Week1MaxBeds = 10;
        // arch §8 dzień 3: „poziomu 5 nie obiecujemy w dniu 3” i szklarnia (poz. 5) dopiero w dniu 3 → poziom 5 nie w dniu 1.
        public const int Level5EarliestDay = 2, Level5LatestDay = 4;

        // Reasonable = pełny cel kadencji i 1–2 pary (gracz ~1,5 h dziennie). Pozostali: tylko reguły „nie za szybko”.
        // Gracz 1 h dziennie (2 sesje) dostaje ok. jednej nowości na sesję — to luka tempa do decyzji (arch §8), nie błąd.
        public sealed class Variant
        {
            public readonly string Name; public readonly GardenSim Sim; public readonly bool Reasonable; public readonly int MaxBeds;
            public Variant(string name, GardenSim sim, bool reasonable, int maxBeds = Week1MaxBeds) { Name = name; Sim = sim; Reasonable = reasonable; MaxBeds = maxBeds; }
        }

        static Variant[] model, legacy;
        public static Variant[] Model => model ?? (model = new[]
        {
            new Variant("rozsądny 90 min", new GardenSim("rozsądny 90 min", SimStrategy.Greedy, Reasonable, Days).Run(), true),
            new Variant("1 h dziennie", new GardenSim("1 h dziennie", SimStrategy.Greedy, OneHour, Days).Run(), false),
            new Variant("aktywny 135 min", new GardenSim("aktywny 135 min", SimStrategy.Greedy, Daily, Days).Run(), false, Week1MaxBeds + 2),
            new Variant("oszczędny 135 min", new GardenSim("oszczędny 135 min", SimStrategy.Saver, Daily, Days).Run(), false, Week1MaxBeds + 2),
            new Variant("rozrzutny 135 min", new GardenSim("rozrzutny 135 min", SimStrategy.Spender, Daily, Days).Run(), false, Week1MaxBeds + 2),
            new Variant("start wg planu (P2) 90 min", new GardenSim("start wg planu (P2) 90 min", SimStrategy.Greedy, Reasonable, Days, startUnlocked: new[] { "daisy" }).Run(), true),
            new Variant("klikacz 135 min", new GardenSim("klikacz 135 min", SimStrategy.Clicker, Daily, Days).Run(), false, Week1MaxBeds + 2),
        });
        public static Variant[] Legacy => legacy ?? (legacy = new[]
        {
            new Variant("rozsądny 90 min", new GardenSim("przed T24: rozsądny 90 min", SimStrategy.Greedy, Reasonable, Days, economy: SimEconomy.Legacy).Run(), true),
            new Variant("1 h dziennie", new GardenSim("przed T24: 1 h dziennie", SimStrategy.Greedy, OneHour, Days, economy: SimEconomy.Legacy).Run(), false),
            new Variant("aktywny 135 min", new GardenSim("przed T24: aktywny 135 min", SimStrategy.Greedy, Daily, Days, economy: SimEconomy.Legacy).Run(), false, Week1MaxBeds + 2),
        });

        // ---------- miary ----------
        public static int[] Moments(GardenSim sim, int fromMinute, int toMinute) =>
            sim.Novelties.Where(n => n.ActiveMinute > fromMinute && n.ActiveMinute <= toMinute).Select(n => n.ActiveMinute).Distinct().OrderBy(m => m).ToArray();
        public static int Count(GardenSim sim, int fromMinute, int toMinute) => sim.Novelties.Count(n => n.ActiveMinute > fromMinute && n.ActiveMinute <= toMinute);
        public static int MaxAtOnce(GardenSim sim, int fromMinute, int toMinute)
        {
            var inRange = sim.Novelties.Where(n => n.Kind != "poziom" && n.ActiveMinute > fromMinute && n.ActiveMinute <= toMinute).ToArray();
            return inRange.Length == 0 ? 0 : inRange.GroupBy(n => n.ActiveMinute).Max(g => g.Count());
        }
        public static double MedianGap(GardenSim sim, int fromMinute, int toMinute)
        {
            var moments = new List<int> { fromMinute };
            moments.AddRange(Moments(sim, fromMinute, toMinute));
            var gaps = moments.Zip(moments.Skip(1), (a, b) => (double)(b - a)).OrderBy(g => g).ToArray();
            return gaps.Length == 0 ? double.PositiveInfinity : gaps.Length % 2 == 1 ? gaps[gaps.Length / 2] : (gaps[gaps.Length / 2 - 1] + gaps[gaps.Length / 2]) / 2;
        }
        public static SimRow EndOfDay(GardenSim sim, int day) => sim.Rows.First(r => r.Hour == day * 24);
        public static int DayOf(GardenSim sim, string firstKey)
        {
            string at = sim.FirstAt(firstKey);
            return at == "—" ? int.MaxValue : int.Parse(at.Substring(1, at.IndexOf(' ') - 1), CultureInfo.InvariantCulture);
        }
        public static int MinuteOf(GardenSim sim, string firstKey)
        {
            string at = sim.FirstAt(firstKey);
            if (at == "—") return int.MaxValue;
            int slash = at.IndexOf("/ ", StringComparison.Ordinal);
            return int.Parse(at.Substring(slash + 2, at.IndexOf(" min", slash, StringComparison.Ordinal) - slash - 2), CultureInfo.InvariantCulture);
        }

        // Strażnik tempa: lista złamanych celów. Pusta = tempo zgodne z planem.
        public static List<string> Violations(Variant variant)
        {
            var sim = variant.Sim; var list = new List<string>();
            int start = Math.Max(0, sim.TutorialDoneMinute);
            int firstHour = Moments(sim, start, start + 60).Length;
            if (firstHour > FirstHourMaxMoments) list.Add(variant.Name + ": " + firstHour + " chwil z nowością w 1. godzinie po samouczku (" + Count(sim, start, start + 60) + " nowości; cel ≤ " + FirstHourMaxMoments + " chwil, jedna co 10–15 min)");
            int burst = MaxAtOnce(sim, start, FirstHours);
            if (burst > MaxNoveltiesAtOnce) list.Add(variant.Name + ": " + burst + " nowości naraz (cel ≤ " + MaxNoveltiesAtOnce + ")");
            int level5 = DayOf(sim, "level5");
            if (level5 < Level5EarliestDay) list.Add(variant.Name + ": poziom 5 w dniu " + level5 + " (cel: nie w dniu 1)");
            int beds = EndOfDay(sim, Days).Beds;
            if (beds > variant.MaxBeds) list.Add(variant.Name + ": " + beds + " rabat po tygodniu (cel 1–2 pary: " + Week1MinBeds + "–" + variant.MaxBeds + ")");
            if (variant.Reasonable)
            {
                if (level5 > Level5LatestDay) list.Add(variant.Name + ": poziom 5 dopiero w dniu " + (level5 == int.MaxValue ? "—" : level5.ToString(CultureInfo.InvariantCulture)) + " (plan zakłada ok. dnia 3)");
                if (sim.ActiveMinutes >= FirstHours)
                {
                    int moments = Moments(sim, start, FirstHours).Length;
                    if (moments < MinMoments || moments > MaxMoments) list.Add(variant.Name + ": " + moments + " chwil z nowością do " + FirstHours + " min gry (cel " + MinMoments + "–" + MaxMoments + ")");
                }
                if (beds < Week1MinBeds) list.Add(variant.Name + ": " + beds + " rabat po tygodniu (cel co najmniej " + Week1MinBeds + ")");
            }
            return list;
        }

        [Test]
        public void ModelVariantsHaveNoSoftlockOrBrokenState()
        {
            foreach (var variant in Model)
            {
                Assert.That(variant.Sim.Problems, Is.Empty, variant.Name + ":\n" + string.Join("\n", variant.Sim.Problems.Take(20)));
                Assert.That(variant.Sim.SoftlockMinutes, Is.EqualTo(0), variant.Name);
                Assert.That(variant.Sim.TutorialDoneMinute, Is.GreaterThanOrEqualTo(0), variant.Name + ": samouczek nie skończony");
            }
        }

        [Test]
        public void ModelTempoMeetsThePlan()
        {
            var problems = Model.SelectMany(Violations).ToList();
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void GuardFailsTheTempoFromBeforeT24()
        {
            // To samo sprawdzenie na zasadach sprzed T24 musi zgłosić tempo 4–6× za szybkie.
            foreach (var variant in Legacy)
                Assert.That(Violations(variant), Is.Not.Empty, variant.Name + ": strażnik nie zauważył starego tempa");
            var reasonable = Legacy[0].Sim;
            int start = reasonable.TutorialDoneMinute;
            Assert.That(Count(reasonable, start, start + 60), Is.GreaterThanOrEqualTo(3 * Count(Model[0].Sim, Model[0].Sim.TutorialDoneMinute, Model[0].Sim.TutorialDoneMinute + 60)), "przed T24 pierwsza godzina miała ≥ 3× więcej nowości");
        }

        [Test]
        public void LegacyModeReproducesThePreT24Game()
        {
            // Tryb Legacy symulatora = gra sprzed T24. Wzorzec: wynik symulatora 3 dni z kodu claude/testy-rdzenia @ 2138092
            // (po poprawce K1), wszystkie 6 wariantów. Uwaga: Docs/Tests/symulacja-3-dni.csv z PR #43 powstał przed K1.
            var recorded = File.ReadAllText(G.ProjectFile("Docs/Tests/symulacja-3-dni-przed-t24.csv"));
            var legacy = new[]
            {
                new GardenSim("zachłanny", SimStrategy.Greedy, Daily, economy: SimEconomy.Legacy).Run(),
                new GardenSim("oszczędny", SimStrategy.Saver, Daily, economy: SimEconomy.Legacy).Run(),
                new GardenSim("rozrzutny", SimStrategy.Spender, Daily, economy: SimEconomy.Legacy).Run(),
                new GardenSim("powrót po 8 h", SimStrategy.Greedy, OneHour, economy: SimEconomy.Legacy).Run(),
                new GardenSim("start wg planu (P2)", SimStrategy.Greedy, Daily, startUnlocked: new[] { "daisy" }, economy: SimEconomy.Legacy).Run(),
                new GardenSim("klikacz (P6, P9)", SimStrategy.Clicker, Daily, economy: SimEconomy.Legacy).Run(),
            };
            Assert.That(CoreThreeDaySimulationTests.Csv(legacy), Is.EqualTo(recorded.Replace("\r\n", "\n")));
        }

        [Test]
        public void ClickingDoesNotBuyLevels()
        {
            // P6/S2: pętla „podlej → przelej → odsącz” i studnia nie dają Mądrości. Klikacz = zachłanny gracz.
            var clicker = Model.First(v => v.Sim.Strategy == SimStrategy.Clicker).Sim;
            var greedy = Model.First(v => v.Name == "aktywny 135 min").Sim;
            Assert.That(EndOfDay(clicker, 3).Level, Is.LessThanOrEqualTo(EndOfDay(greedy, 3).Level + 1));
        }

        [Test]
        public void WritesTheTempoReport()
        {
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "symulacja-tempo.csv"), Csv(Legacy.Concat(Model)), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-tempo.md"), Report(), new UTF8Encoding(false));
            Assert.That(File.Exists(Path.Combine(folder, "symulacja-tempo.md")), Is.True);
        }

        public static string Csv(IEnumerable<Variant> variants)
        {
            var text = new StringBuilder("wariant;godzina;zegar;minuty_gry;monety;punkty_madrosci;poziom;odkryte_gatunki;nowe_odkrycia;rabaty;wolne_rabaty;dojrzale;plony_w_koszyku;nasiona;zbiory;sprzedaz_monet;prosby_haliny;rozdzial;nowosci_narastajaco\n");
            foreach (var v in variants)
                foreach (var r in v.Sim.Rows)
                    text.Append(string.Join(";", v.Sim.Name, r.Hour, r.Clock, r.ActiveMinutes, r.Coins, r.Points, r.Level, r.Unlocked, r.NewUnlocks, r.Beds, r.EmptyBeds, r.Ripe, r.Basket, r.Seeds, r.Harvests, r.SoldCoins, r.Orders, r.Chapter + 1, r.Novelties)).Append('\n');
            return text.ToString();
        }

        static string Summary(Variant v)
        {
            var sim = v.Sim; int start = Math.Max(0, sim.TutorialDoneMinute);
            string days(string key) { int d = DayOf(sim, key); return d == int.MaxValue ? "—" : "D" + d + " (" + MinuteOf(sim, key) + " min)"; }
            int moments = Moments(sim, start, FirstHours).Length;
            return "| " + sim.Name + " | " + EndOfDay(sim, Days).ActiveMinutes + " | " + Count(sim, start, start + 60) + " | " + moments + " | " + MedianGap(sim, start, FirstHours).ToString("0.#", CultureInfo.InvariantCulture)
                + " | " + MaxAtOnce(sim, start, FirstHours) + " | " + days("level2") + " | " + days("level5") + " | " + days("level10") + " | " + string.Join(" / ", new[] { 1, 3, 7 }.Select(d => EndOfDay(sim, d).Beds))
                + " | " + string.Join(" / ", new[] { 1, 3, 7 }.Select(d => EndOfDay(sim, d).Coins)) + " | " + string.Join(" / ", new[] { 1, 3, 7 }.Select(d => EndOfDay(sim, d).Level)) + " | " + string.Join(" / ", new[] { 1, 3, 7 }.Select(d => EndOfDay(sim, d).Unlocked)) + " |";
        }

        public static string Report()
        {
            var md = new StringBuilder();
            md.Append("| Wariant | Min. gry (7 dni) | Nowości w 1. h | Chwile z nowością do 180 min | Mediana odstępu (min) | Maks. naraz | Poziom 2 | Poziom 5 | Poziom 10 | Rabaty D1/D3/D7 | Monety D1/D3/D7 | Poziom D1/D3/D7 | Gatunki D1/D3/D7 |\n");
            md.Append("|---|---:|---:|---:|---:|---:|---|---|---|---|---|---|---|\n");
            foreach (var v in Legacy.Concat(Model)) md.Append(Summary(v)).Append('\n');
            md.Append("\nNaruszenia celów:\n\n");
            foreach (var v in Legacy.Concat(Model)) { var vs = Violations(v); md.Append("- " + v.Sim.Name + ": " + (vs.Count == 0 ? "brak" : string.Join("; ", vs))).Append('\n'); }
            foreach (var v in Legacy.Take(1).Concat(Model))
            {
                md.Append("\n### " + v.Sim.Name + " — nowości (minuta gry, zegar)\n\n");
                foreach (var group in v.Sim.Novelties.GroupBy(n => n.ActiveMinute))
                    md.Append("- " + group.Key + " min (" + group.First().Clock + "): " + string.Join(", ", group.Select(n => n.Kind + " " + n.Id))).Append('\n');
                if (v.Sim.Notes.Count > 0) { md.Append("\nUwagi:\n\n"); foreach (var n in v.Sim.Notes.Distinct()) md.Append("- " + n + "\n"); }
            }
            return md.ToString();
        }
    }
}
