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
        public static SimSession[] ThirtyMinutes => new[] { new SimSession(9, 10), new SimSession(15, 10), new SimSession(21, 10) };
        public const int Days = 7;

        // ---------- cele (każdy z odnośnikiem do planu) ----------
        // arch §8 „Tempo”: po samouczku jedna nowość co 10–15 min aktywnej gry przez pierwsze 3 h → 12–18 chwil.
        // Symulator widzi gatunki, awanse i oferty par. Arch §8 dni 1–3 dokłada 4 funkcje, których gra jeszcze nie ma
        // (Urządź, prośba Basi, Okolica, wygodna pielęgnacja) — stąd 8–14 chwil w symulacji = 12–18 w grze.
        public const int FirstHours = 180, PlannedFeatures = 4, MinMoments = 12 - PlannedFeatures, MaxMoments = 18 - PlannedFeatures;
        // Ten sam cel w pierwszej godzinie po samouczku: najwyżej 7 chwil z nowością (jedna na ~8,5 min; przed T24 21–25 nowości).
        public const int FirstHourMaxMoments = 7;
        // Dodatkowy limit zdarzeń: dwie nowości na chwilę to tolerancja testu, nie cel projektowy.
        // Sama liczba chwil nie wykrywa dawnego spiętrzenia 21–31 zdarzeń w 4–6 minutach z nowością.
        public const int FirstHourMaxEvents = FirstHourMaxMoments * 2;
        // arch §8 „Nie otwieramy kilku nowości naraz”: najwyżej 3 nowe rzeczy (gatunki, pary) w jednej chwili; sam awans ich nie dokłada.
        public const int MaxNoveltiesAtOnce = 3;
        // Kacper 16.10 23:40 pkt 6: najwyżej 2 nowe gatunki w jednej chwili — przez cały tydzień, u każdego gracza (GardenProgressionRules.PaceDiscoveries).
        public const int MaxSpeciesAtOnce = 2;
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

        static Variant[] model, legacy, whatIf;
        public static Variant[] Model => model ?? (model = new[]
        {
            new Variant("rozsądny 90 min", new GardenSim("rozsądny 90 min", SimStrategy.Greedy, Reasonable, Days).Run(), true),
            new Variant("1 h dziennie", new GardenSim("1 h dziennie", SimStrategy.Greedy, OneHour, Days).Run(), false),
            new Variant("aktywny 135 min", new GardenSim("aktywny 135 min", SimStrategy.Greedy, Daily, Days).Run(), false, Week1MaxBeds + 2),
            new Variant("oszczędny 135 min", new GardenSim("oszczędny 135 min", SimStrategy.Saver, Daily, Days).Run(), false, Week1MaxBeds + 2),
            new Variant("rozrzutny 135 min", new GardenSim("rozrzutny 135 min", SimStrategy.Spender, Daily, Days).Run(), false, Week1MaxBeds + 2),
            new Variant("start wg planu (P2) 90 min", new GardenSim("start wg planu (P2) 90 min", SimStrategy.Greedy, Reasonable, Days, startUnlocked: new[] { "daisy" }).Run(), true),
            new Variant("klikacz 135 min", new GardenSim("klikacz 135 min", SimStrategy.Clicker, Daily, Days).Run(), false, Week1MaxBeds + 2),
            new Variant("30 min dziennie", new GardenSim("30 min dziennie", SimStrategy.Greedy, ThirtyMinutes, Days).Run(), false),
        });
        public static Variant[] Legacy => legacy ?? (legacy = new[]
        {
            new Variant("rozsądny 90 min", new GardenSim("przed T24: rozsądny 90 min", SimStrategy.Greedy, Reasonable, Days, economy: SimEconomy.Legacy).Run(), true),
            new Variant("1 h dziennie", new GardenSim("przed T24: 1 h dziennie", SimStrategy.Greedy, OneHour, Days, economy: SimEconomy.Legacy).Run(), false),
            new Variant("aktywny 135 min", new GardenSim("przed T24: aktywny 135 min", SimStrategy.Greedy, Daily, Days, economy: SimEconomy.Legacy).Run(), false, Week1MaxBeds + 2),
            new Variant("30 min dziennie", new GardenSim("przed T24: 30 min dziennie", SimStrategy.Greedy, ThirtyMinutes, Days, economy: SimEconomy.Legacy).Run(), false),
        });

        // „Co jeśli” (nie ma w grze): sprzedaż tylko klientkom straganu jak w stall.js — luka monet z MODEL_EKONOMII.md §7.
        public static Variant[] WhatIf => whatIf ?? (whatIf = new[]
        {
            new Variant("co jeśli klientki: rozsądny 90 min", new GardenSim("co jeśli klientki: rozsądny 90 min", SimStrategy.Greedy, Reasonable, Days, sales: SimSales.Customers).Run(), true),
            new Variant("co jeśli klientki: aktywny 135 min", new GardenSim("co jeśli klientki: aktywny 135 min", SimStrategy.Greedy, Daily, Days, sales: SimSales.Customers).Run(), false, Week1MaxBeds + 2),
            new Variant("co jeśli klientki: 30 min", new GardenSim("co jeśli klientki: 30 min", SimStrategy.Greedy, ThirtyMinutes, Days, sales: SimSales.Customers).Run(), false),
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
        public static int SpeciesAtOnce(GardenSim sim, int fromMinute = 0, int toMinute = int.MaxValue)
        {
            var inRange = sim.Novelties.Where(n => n.Kind == "gatunek" && n.ActiveMinute > fromMinute && n.ActiveMinute <= toMinute).ToArray();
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
            int firstHourEvents = Count(sim, start, start + 60);
            if (firstHourEvents > FirstHourMaxEvents) list.Add(variant.Name + ": " + firstHourEvents + " zdarzeń w 1. godzinie (tolerancja testu ≤ " + FirstHourMaxEvents + ")");
            int burst = MaxAtOnce(sim, start, FirstHours);
            if (burst > MaxNoveltiesAtOnce) list.Add(variant.Name + ": " + burst + " nowości naraz (cel ≤ " + MaxNoveltiesAtOnce + ")");
            // T24 (Kacper 16.10 23:40 pkt 6): gatunki odkrywane najwyżej po 2 w jednej chwili, przez cały przebieg (także po nocy offline).
            int species = SpeciesAtOnce(sim);
            if (species > MaxSpeciesAtOnce) list.Add(variant.Name + ": " + species + " nowe gatunki naraz (cel ≤ " + MaxSpeciesAtOnce + ")");
            // T24 (Kacper 16.10 23:40 pkt 5): co najmniej 8 chwil z nowością w pierwszych 3 h — u każdego gracza, nie tylko rozsądnego.
            if (!variant.Reasonable && sim.ActiveMinutes >= FirstHours)
            {
                int moments = Moments(sim, start, FirstHours).Length;
                if (moments < MinMoments) list.Add(variant.Name + ": " + moments + " chwil z nowością do " + FirstHours + " min gry (cel ≥ " + MinMoments + ")");
            }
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
            foreach (var variant in Model.Concat(WhatIf))
            {
                Assert.That(variant.Sim.Problems, Is.Empty, variant.Name + ":\n" + string.Join("\n", variant.Sim.Problems.Take(20)));
                Assert.That(variant.Sim.SoftlockMinutes, Is.EqualTo(0), variant.Name);
                Assert.That(variant.Sim.TutorialDoneMinute, Is.GreaterThanOrEqualTo(0), variant.Name + ": samouczek nie skończony");
                SimRow previous = null;
                foreach (var row in variant.Sim.Rows)
                {
                    Assert.That(row.Coins, Is.EqualTo(120 + row.SoldCoins + row.OrderCoins + row.StoryCoins + row.LevelCoins + row.RabbitCoins - row.SeedCoins - row.PairCoins), variant.Name + ": bilans godz. " + row.Hour);
                    if (previous != null && previous.ActiveMinutes == row.ActiveMinutes)
                    {
                        Assert.That(row.Coins, Is.EqualTo(previous.Coins), variant.Name + ": monety offline");
                        Assert.That(row.CustomersServed, Is.EqualTo(previous.CustomersServed), variant.Name + ": obsługa klientek offline");
                    }
                    previous = row;
                }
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
        public void CustomerQueueRespectsOpeningIntervalsCapacityAndPatience()
        {
            var sim = new GardenSim("kolejka", SimStrategy.Greedy, Reasonable, sales: SimSales.Customers);
            object[] queue() => G.Items(G.Get(sim, "customers"));
            G.CallOn(sim, "SettleStall");
            Assert.That(queue(), Is.Empty);
            G.Set(sim.Save, "harvests", 2);
            G.CallOn(sim, "SettleStall");
            Assert.That(queue().Length, Is.EqualTo(1));
            G.Set(sim, "now", GardenSim.Start + 22 * 60000d - 1);
            G.CallOn(sim, "SettleStall");
            Assert.That(queue().Length, Is.EqualTo(1));
            G.Set(sim, "now", GardenSim.Start + 22 * 60000d);
            G.CallOn(sim, "SettleStall");
            Assert.That(queue().Length, Is.EqualTo(2));
            G.Set(sim, "now", GardenSim.Start + 44 * 60000d);
            G.CallOn(sim, "SettleStall");
            Assert.That(queue().Length, Is.EqualTo(2));
            double afterBreak = GardenSim.Start + 9 * 3600000d;
            G.Set(sim, "now", afterBreak);
            G.CallOn(sim, "SettleStall");
            Assert.That(sim.CustomersLeft, Is.EqualTo(2));
            Assert.That(queue().Length, Is.EqualTo(1), "źródłowy JS po przerwie dodaje jedną zaległą klientkę");
            Assert.That(G.Get<double>(queue()[0], "ArrivedAt"), Is.EqualTo(afterBreak - 3600000d));
            Assert.That(Saves.Coins(sim.Save), Is.EqualTo(120), "samo czekanie offline nie wypłaca monet");
        }

        [Test]
        public void CustomerSaleConsumesCheapestLotsOnceAndPreservesOverflow()
        {
            var sim = new GardenSim("sprzedaż klientce", SimStrategy.Greedy, Reasonable, sales: SimSales.Customers);
            G.Set(sim, "stallOpen", true);
            G.Set(sim, "nextArrivalAt", GardenSim.Start + 60000d);
            var customer = G.New("Ogrodek.Tests.Core.GardenSim+Customer");
            G.Set(customer, "Species", "daisy"); G.Set(customer, "Count", 2); G.Set(customer, "Mult", 1.5d); G.Set(customer, "ArrivedAt", GardenSim.Start);
            ((System.Collections.IList)G.Get(sim, "customers")).Add(customer);
            Saves.AddCrop(sim.Save, "daisy", 1, "plain");
            G.Set(Saves.PlantAt(sim.Save, 0), "species", "daisy");
            G.Set(Saves.PlantAt(sim.Save, 0), "planted", true); // brakujący plon rośnie, klientka czeka
            G.CallOn(sim, "ServeCustomers");
            Assert.That(sim.CustomersServed, Is.Zero);
            Assert.That(Saves.Inventory(sim.Save, "daisy"), Is.EqualTo(1));
            Saves.AddCrop(sim.Save, "daisy", 1, "weak");
            Saves.AddCrop(sim.Save, "daisy", 1, "grand");
            G.Set(sim.Save, "coins", int.MaxValue);
            G.CallOn(sim, "ServeCustomers");
            Assert.That(Saves.Inventory(sim.Save, "daisy"), Is.EqualTo(3), "przepełnienie nie zużywa towaru");
            G.Set(sim.Save, "coins", 120);
            G.CallOn(sim, "ServeCustomers");
            Assert.That(Saves.Coins(sim.Save), Is.EqualTo(125), "weak 1 + plain 2, mnożnik 1,5, zaokrąglenie 4,5 → 5");
            Assert.That(Saves.Inventory(sim.Save, "daisy"), Is.EqualTo(1));
            Assert.That(G.Get<string>(G.Items(G.Get(Saves.Stock(sim.Save, "daisy"), "lots"))[0], "quality"), Is.EqualTo("grand"));
            G.CallOn(sim, "ServeCustomers");
            Assert.That(sim.CustomersServed, Is.EqualTo(1));
            Assert.That(sim.SoldCoins, Is.EqualTo(5));
            Assert.That(sim.CoinsIn, Is.EqualTo(5));
        }

        [Test]
        public void ThreeDayCustomerRunMatchesWeekPrefixAndReducesCash()
        {
            foreach (var weekly in WhatIf)
            {
                var sessions = weekly.Name.Contains("90 min") ? Reasonable : weekly.Name.Contains("135 min") ? Daily : ThirtyMinutes;
                var sim = new GardenSim(weekly.Sim.Name, SimStrategy.Greedy, sessions, 3, sales: SimSales.Customers).Run();
                string prefix = Csv(new[] { weekly }, 72);
                Assert.That(Csv(new[] { new Variant(weekly.Name, sim, weekly.Reasonable) }), Is.EqualTo(prefix));
                Assert.That(sim.Problems, Is.Empty);
                var basket = Model.Single(v => v.Sim.Sales == SimSales.Basket && v.Sim.ActiveMinutes == weekly.Sim.ActiveMinutes && v.Sim.Strategy == SimStrategy.Greedy && v.Name != "start wg planu (P2) 90 min");
                Assert.That(EndOfDay(sim, 3).Coins, Is.LessThan(EndOfDay(basket.Sim, 3).Coins));
                Assert.That(sim.CustomersServed, Is.GreaterThan(0));
            }
        }

        [Test]
        public void WritesTheTempoReport()
        {
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "symulacja-tempo.csv"), Csv(Legacy.Concat(Model).Concat(WhatIf)), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-tempo.md"), Report(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-tempo-3-dni.csv"), Csv(Legacy.Concat(Model).Concat(WhatIf), 72), new UTF8Encoding(false));
            Assert.That(File.Exists(Path.Combine(folder, "symulacja-tempo.md")), Is.True);
        }

        public static string Csv(IEnumerable<Variant> variants, int throughHour = int.MaxValue)
        {
            var text = new StringBuilder("wariant;godzina;zegar;minuty_gry;monety;punkty_madrosci;poziom;odkryte_gatunki;nowe_odkrycia;rabaty;wolne_rabaty;dojrzale;plony_w_koszyku;nasiona;zbiory;sprzedaz_monet;prosby_haliny;rozdzial;nowosci_narastajaco;monety_halina;monety_fabula;monety_awanse;monety_krolik;koszt_nasion;koszt_par;klientki_obsluzone;klientki_odprawione;klientki_odeszly\n");
            foreach (var v in variants)
                foreach (var r in v.Sim.Rows.Where(r => r.Hour <= throughHour))
                    text.Append(string.Join(";", v.Sim.Name, r.Hour, r.Clock, r.ActiveMinutes, r.Coins, r.Points, r.Level, r.Unlocked, r.NewUnlocks, r.Beds, r.EmptyBeds, r.Ripe, r.Basket, r.Seeds, r.Harvests, r.SoldCoins, r.Orders, r.Chapter + 1, r.Novelties, r.OrderCoins, r.StoryCoins, r.LevelCoins, r.RabbitCoins, r.SeedCoins, r.PairCoins, r.CustomersServed, r.CustomersDismissed, r.CustomersLeft)).Append('\n');
            return text.ToString();
        }

        static string Summary(Variant v)
        {
            var sim = v.Sim; int start = Math.Max(0, sim.TutorialDoneMinute);
            string days(string key) { int d = DayOf(sim, key); return d == int.MaxValue ? "—" : "D" + d + " (" + MinuteOf(sim, key) + " min)"; }
            int moments = Moments(sim, start, FirstHours).Length;
            return "| " + sim.Name + " | " + EndOfDay(sim, Days).ActiveMinutes + " | " + Count(sim, start, start + 60) + " / " + Moments(sim, start, start + 60).Length + " | " + moments + " | " + MedianGap(sim, start, FirstHours).ToString("0.#", CultureInfo.InvariantCulture)
                + " | " + MaxAtOnce(sim, start, FirstHours) + " | " + days("level2") + " | " + days("level5") + " | " + days("level10") + " | " + string.Join(" / ", new[] { 1, 3, 7 }.Select(d => EndOfDay(sim, d).Beds))
                + " | " + string.Join(" / ", new[] { 1, 3, 7 }.Select(d => EndOfDay(sim, d).Coins)) + " | " + string.Join(" / ", new[] { 1, 3, 7 }.Select(d => EndOfDay(sim, d).Level)) + " | " + string.Join(" / ", new[] { 1, 3, 7 }.Select(d => EndOfDay(sim, d).Unlocked)) + " |";
        }

        public static string Report()
        {
            var md = new StringBuilder();
            md.Append("| Wariant | Min. gry (7 dni) | Zdarzenia / chwile w 1. h | Chwile z nowością do 180 min | Mediana odstępu (min) | Maks. naraz bez awansu | Poziom 2 | Poziom 5 | Poziom 10 | Rabaty D1/D3/D7 | Monety D1/D3/D7 | Poziom D1/D3/D7 | Gatunki D1/D3/D7 |\n");
            md.Append("|---|---:|---:|---:|---:|---:|---|---|---|---|---|---|---|\n");
            foreach (var v in Legacy.Concat(Model).Concat(WhatIf)) md.Append(Summary(v)).Append('\n');
            md.Append("\nNaruszenia celów:\n\n");
            foreach (var v in Legacy.Concat(Model).Concat(WhatIf)) { var vs = Violations(v); md.Append("- " + v.Sim.Name + ": " + (vs.Count == 0 ? "brak" : string.Join("; ", vs))).Append('\n'); }
            md.Append("\nSkąd monety (7 dni):\n\n| Wariant | Sprzedaż | Prośby Haliny | Fabuła | Awanse | Królik | Nasiona | Pary | Zbiory | Zasiewy | Najczęściej sadzone | Klientki obsłużone / odprawione / odeszły |\n|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|\n");
            foreach (var v in Legacy.Concat(Model).Concat(WhatIf))
            {
                var s = v.Sim;
                md.Append("| " + s.Name + " | " + s.SoldCoins + " | " + s.OrderCoins + " | " + s.StoryCoins + " | " + s.LevelCoins + " | " + s.RabbitCoins + " | −" + s.SeedCoins + " | −" + s.PairCoins + " | " + s.Rows.Last().Harvests
                    + " | " + s.PlantedBySpecies.Values.Sum() + " | " + string.Join(", ", s.PlantedBySpecies.OrderByDescending(p => p.Value).Take(4).Select(p => p.Key + " " + p.Value))
                    + " | " + (s.Sales == SimSales.Customers ? s.CustomersServed + " / " + s.CustomersDismissed + " / " + s.CustomersLeft : "—") + " |\n");
            }
            foreach (var v in Legacy.Concat(Model).Concat(WhatIf))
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
