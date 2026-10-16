using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Ogrodek.Tests.Core
{
    // Symulacja 7 dni z odblokowaniami mapy (Docs/Tests/SYMULACJA_ODBLOKOWANIA.md). Baza tempa: model T24 z #48, przyjęty
    // przez Kacpra 16.10 13:14. Profile wersji gry (GardenMapBuild): gra dziś, plan 1.0, plan 1.0 + działki W2 r7 i „co jeśli”
    // parcela 2 za same monety. Gracz idzie za jednym celem Haliny (GardenMapUnlocks.NextGoal) i robi jej prośby.
    public class CoreMapUnlockSimulationTests
    {
        public const int Days = 7;
        public static readonly (string id, string name)[] Builds =
            { ("Today", "gra dziś"), ("Plan10", "plan 1.0"), ("PlanW2", "plan 1.0 + W2"), ("Plan10NoMaterials", "plan 1.0, parcela za monety") };

        public sealed class Player
        {
            public readonly string Name; public readonly SimStrategy Strategy; public readonly SimSession[] Sessions; public readonly bool Reasonable; public readonly int MaxBeds;
            public Player(string name, SimStrategy strategy, SimSession[] sessions, bool reasonable, int maxBeds) { Name = name; Strategy = strategy; Sessions = sessions; Reasonable = reasonable; MaxBeds = maxBeds; }
        }

        // Ci sami gracze co w CoreTempoTests.Model (bez P2 i klikacza) — ten sam strażnik tempa.
        public static Player[] Players => new[]
        {
            new Player("rozsądny 90 min", SimStrategy.Greedy, CoreTempoTests.Reasonable, true, CoreTempoTests.Week1MaxBeds),
            new Player("30 min dziennie", SimStrategy.Greedy, CoreTempoTests.ThirtyMinutes, false, CoreTempoTests.Week1MaxBeds),
            new Player("1 h dziennie", SimStrategy.Greedy, CoreTempoTests.OneHour, false, CoreTempoTests.Week1MaxBeds),
            new Player("aktywny 135 min", SimStrategy.Greedy, CoreTempoTests.Daily, false, CoreTempoTests.Week1MaxBeds + 2),
            new Player("oszczędny 135 min", SimStrategy.Saver, CoreTempoTests.Daily, false, CoreTempoTests.Week1MaxBeds + 2),
            new Player("rozrzutny 135 min", SimStrategy.Spender, CoreTempoTests.Daily, false, CoreTempoTests.Week1MaxBeds + 2),
        };
        // Długa sesja (3 h ciągiem) — tylko do przeglądu odpoczynku Haliny: przy sesjach ≤ 45 min każda wartość ≥ 45 działa tak samo.
        public static SimSession[] Marathon => new[] { new SimSession(10, 180) };

        public sealed class Run
        {
            public readonly string Build, BuildName; public readonly Player Player; public readonly GardenSim Sim;
            public Run(string build, string buildName, Player player, GardenSim sim) { Build = build; BuildName = buildName; Player = player; Sim = sim; }
            public CoreTempoTests.Variant Variant => new CoreTempoTests.Variant(Sim.Name, Sim, Player.Reasonable, Player.MaxBeds);
        }

        static Run[] runs, customers;
        public static Run[] Runs => runs ?? (runs = Builds.SelectMany(b => Players.Select(p =>
            new Run(b.id, b.name, p, new GardenSim(b.name + ": " + p.Name, p.Strategy, p.Sessions, Days, build: b.id).Run()))).ToArray());
        // „Co jeśli” sprzedaż tylko klientkom straganu (#48, stall.js) — ograniczony przychód.
        public static Run[] Customers => customers ?? (customers = Builds.Take(3).SelectMany(b => Players.Where(p => p.Strategy == SimStrategy.Greedy && p.Name != "1 h dziennie").Select(p =>
            new Run(b.id, b.name, p, new GardenSim("co jeśli klientki, " + b.name + ": " + p.Name, p.Strategy, p.Sessions, Days, sales: SimSales.Customers, build: b.id).Run()))).ToArray());
        static IEnumerable<Run> All => Runs.Concat(Customers);

        // ---------- przegląd odpoczynku Haliny ----------
        public static readonly double[] Rests = { 0, 15, 30, 45, 60, 90 };
        public sealed class RestRun
        {
            public readonly double Rest; public readonly string Profile; public readonly GardenSim Sim;
            public RestRun(double rest, string profile, GardenSim sim) { Rest = rest; Profile = profile; Sim = sim; }
        }
        static RestRun[] restRuns;
        public static RestRun[] RestRuns => restRuns ?? (restRuns = BuildRestRuns());
        static RestRun[] BuildRestRuns()
        {
            var profiles = new (string name, SimSession[] sessions, SimSales sales)[]
            {
                ("rozsądny 90 min", CoreTempoTests.Reasonable, SimSales.Basket), ("aktywny 135 min", CoreTempoTests.Daily, SimSales.Basket), ("maraton 3 h", Marathon, SimSales.Basket),
                ("klientki: 30 min", CoreTempoTests.ThirtyMinutes, SimSales.Customers), ("klientki: rozsądny 90 min", CoreTempoTests.Reasonable, SimSales.Customers),
                ("klientki: aktywny 135 min", CoreTempoTests.Daily, SimSales.Customers), ("klientki: maraton 3 h", Marathon, SimSales.Customers),
            };
            return profiles.SelectMany(p => Rests.Select(rest => new RestRun(rest, p.name,
                new GardenSim("Halina " + rest.ToString(CultureInfo.InvariantCulture) + " min: " + p.name, SimStrategy.Greedy, p.sessions, Days, sales: p.sales, halinaRest: rest).Run()))).ToArray();
        }

        public static double RestMinutes => (double)G.StaticField("GardenNeighborOrderRules", "RestMinutes");
        public static long Income(GardenSim sim) => sim.SoldCoins + sim.OrderCoins + sim.StoryCoins + sim.LevelCoins + sim.RabbitCoins;
        public static double HalinaShare(GardenSim sim) => Income(sim) == 0 ? 0 : (double)sim.OrderCoins / Income(sim);
        static SimRow EndOfDay(GardenSim sim, int day) => CoreTempoTests.EndOfDay(sim, day);
        static GardenSim.MapEntry Entry(string id) => GardenSim.Catalog[id];

        // ---------- testy ----------

        [Test]
        public void UnlockRunsHaveNoSoftlockAndCoinsBalance()
        {
            foreach (var run in All)
            {
                var sim = run.Sim;
                Assert.That(sim.Problems, Is.Empty, sim.Name + ":\n" + string.Join("\n", sim.Problems.Take(20)));
                Assert.That(sim.SoftlockMinutes, Is.Zero, sim.Name + ": softlock (także po zakupie wydającym wszystkie monety)");
                Assert.That(sim.TutorialDoneMinute, Is.GreaterThanOrEqualTo(0), sim.Name);
                SimRow previous = null;
                foreach (var row in sim.Rows)
                {
                    Assert.That(row.Coins, Is.EqualTo(120 + row.SoldCoins + row.OrderCoins + row.StoryCoins + row.LevelCoins + row.RabbitCoins - row.SeedCoins - row.PairCoins - row.UnlockCoins), sim.Name + ": bilans godz. " + row.Hour);
                    if (previous != null && previous.ActiveMinutes == row.ActiveMinutes)
                        Assert.That((row.Coins, row.MapBought), Is.EqualTo((previous.Coins, previous.MapBought)), sim.Name + ": offline nic się nie kupuje");
                    previous = row;
                }
                Assert.That(sim.Rows.Last().MapBought, Is.EqualTo(sim.MapEvents.Count(e => e.What == "kupiono")), sim.Name);
                Assert.That(sim.UnlockCoins, Is.EqualTo(sim.MapEvents.Where(e => e.What == "kupiono").Sum(e => (long)Entry(e.Id).Coins)), sim.Name + ": każdy zakup zapłacony raz, po cenie katalogu");
            }
        }

        [Test]
        public void TodayIsTheT24Baseline()
        {
            // Gra dziś: katalog mapy niczego nie zmienia — ten sam przebieg co strażnik tempa #48 (CoreTempoTests.Model).
            foreach (var run in Runs.Where(r => r.Build == "Today"))
            {
                var baseline = CoreTempoTests.Model.Single(v => v.Name == run.Player.Name);
                Assert.That(CoreTempoTests.Csv(new[] { run.Variant }).Replace(run.Sim.Name + ";", ";"), Is.EqualTo(CoreTempoTests.Csv(new[] { baseline }).Replace(baseline.Sim.Name + ";", ";")), run.Sim.Name);
                Assert.That((run.Sim.UnlockCoins, run.Sim.Rows.Last().MapBought), Is.EqualTo((0L, 0)), run.Sim.Name + ": dziś da się kupić tylko pary");
                Assert.That(run.Sim.Novelties.Where(n => n.Kind == "miejsce"), Is.Empty, run.Sim.Name);
            }
        }

        [Test]
        public void SignsAppearBeforeThePlayerCanBuy()
        {
            // HAYDAY_ZASADY 32: każdy system widać wcześniej jako zablokowany obiekt; kupić można dopiero na jego stopniu.
            foreach (var run in All)
            {
                var sim = run.Sim;
                foreach (var bought in sim.MapEvents.Where(e => e.What == "kupiono"))
                {
                    var entry = Entry(bought.Id);
                    Assert.That(bought.Level, Is.GreaterThanOrEqualTo(entry.Level), sim.Name + ": " + bought.Id + " kupione przed swoim stopniem");
                    var locked = sim.MapEvents.FirstOrDefault(e => e.Id == bought.Id && e.What.EndsWith("→Locked", StringComparison.Ordinal));
                    Assert.That(locked, Is.Not.Null, sim.Name + ": " + bought.Id + " kupione bez wcześniejszej tabliczki „od stopnia”");
                    Assert.That(locked.ActiveMinute, Is.LessThan(bought.ActiveMinute), sim.Name + ": " + bought.Id);
                    Assert.That(locked.Level, Is.LessThan(entry.Level), sim.Name + ": " + bought.Id + " — tabliczka co najmniej stopień wcześniej");
                    Assert.That(sim.MapEvents.Count(e => e.Id == bought.Id && e.What == "kupiono"), Is.EqualTo(1), sim.Name + ": " + bought.Id + " kupione dwa razy");
                }
                // Jeden cel naraz, „inne czekają”: oferta miejsca najwcześniej GoalPauseMinutes po poprzedniej nowości (bez awansów).
                int pause = (int)G.StaticField("GardenMapUnlocks", "GoalPauseMinutes");
                var paced = sim.Novelties.Where(n => n.Kind != "poziom").ToList();
                for (int i = 1; i < paced.Count; i++)
                    if (paced[i].Kind == "miejsce")
                        Assert.That(paced[i].ActiveMinute - paced[i - 1].ActiveMinute, Is.GreaterThanOrEqualTo(pause), sim.Name + ": " + paced[i].Id + " zaraz po " + paced[i - 1].Kind + " " + paced[i - 1].Id);
            }
        }

        [Test]
        public void TempoGuardHoldsWithPurchases()
        {
            // Strażnik tempa z #48 (CoreTempoTests.Violations) z nowościami z mapy w każdym profilu wersji.
            var problems = Runs.SelectMany(run => CoreTempoTests.Violations(run.Variant)).ToList();
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void PlanWeekOneReachesHouseAndGreenhouse()
        {
            // arch §8 „Rytm po trzecim dniu”: tydzień 1 — dom L2 / szklarnia L1 w zasięgu przy aktywnej grze;
            // dzień 3: szklarnia dopiero przy poziomie 5 i 420 monetach.
            foreach (var run in Runs.Where(r => r.Build != "Today" && (r.Player.Reasonable || r.Player.Name == "aktywny 135 min")))
                foreach (string id in new[] { "szklarnia-1", "dom-2" })
                {
                    var bought = run.Sim.MapEvents.FirstOrDefault(e => e.Id == id && e.What == "kupiono");
                    Assert.That(bought, Is.Not.Null, run.Sim.Name + ": " + id + " nie kupione w tygodniu 1");
                    Assert.That(bought.Day, Is.GreaterThanOrEqualTo(2), run.Sim.Name + ": " + id + " już w dniu 1");
                    Assert.That(bought.Level, Is.GreaterThanOrEqualTo(5), run.Sim.Name);
                }
            // Plan 1.0 bez materiałów: parcela 2 zostaje „Wkrótce”, nikt jej nie kupuje.
            Assert.That(Runs.Where(r => r.Build == "Plan10" || r.Build == "PlanW2").SelectMany(r => r.Sim.MapEvents).Where(e => e.Id == "parcela-2" && e.What == "kupiono"), Is.Empty);
        }

        [Test]
        public void HalinaRestKeepsHerASideIncome()
        {
            // MODEL_ODBLOKOWAN.md §6: bez odpoczynku Halina jest nieograniczonym ujściem plonów po 1,6× ceny.
            double rest = RestMinutes;
            Assert.That(Rests, Does.Contain(rest), "przegląd obejmuje bieżącą wartość");
            foreach (var r in RestRuns.Where(r => r.Rest == rest))
            {
                Assert.That(r.Sim.Problems, Is.Empty, r.Sim.Name);
                Assert.That(r.Sim.SoftlockMinutes, Is.Zero, r.Sim.Name);
                Assert.That(HalinaShare(r.Sim), Is.LessThanOrEqualTo(r.Profile.StartsWith("klientki", StringComparison.Ordinal) ? 1 / 3d : .1), r.Sim.Name + ": Halina ponad poboczny przychód");
                // „Proste cele dnia”: średnio co najmniej jedna prośba dziennie (jeśli ktoś gra codziennie).
                Assert.That(r.Sim.FulfilledOrders, Is.GreaterThanOrEqualTo(Days), r.Sim.Name + ": Halina prawie nie prosi");
            }
            foreach (var r in RestRuns.Where(r => r.Rest == 0 && r.Profile.StartsWith("klientki", StringComparison.Ordinal) && !r.Profile.Contains("maraton")))
                Assert.That(HalinaShare(r.Sim), Is.GreaterThanOrEqualTo(.45), r.Sim.Name + ": bez odpoczynku Halina daje prawie połowę monet");
            // Sesje ≤ 45 min: po prośbie czekającej na start najwyżej jedna nowa w tej samej sesji (rest ≥ najdłuższa typowa sesja).
            Assert.That(rest, Is.GreaterThanOrEqualTo(CoreTempoTests.Daily.Concat(CoreTempoTests.Reasonable).Concat(CoreTempoTests.ThirtyMinutes).Concat(CoreTempoTests.OneHour).Max(s => s.Minutes)));
            foreach (var r in RestRuns.Where(r => r.Rest == rest && !r.Profile.Contains("maraton")))
            {
                int sessions = r.Profile.Contains("135") ? CoreTempoTests.Daily.Length : r.Profile.Contains("90") ? CoreTempoTests.Reasonable.Length : CoreTempoTests.ThirtyMinutes.Length;
                for (int day = 1; day <= Days; day++)
                {
                    int orders = EndOfDay(r.Sim, day).Orders - (day == 1 ? 0 : EndOfDay(r.Sim, day - 1).Orders);
                    Assert.That(orders, Is.LessThanOrEqualTo(sessions), r.Sim.Name + ": dzień " + day + " — więcej próśb niż wizyt");
                }
            }
        }

        [Test]
        public void WritesTheUnlockReport()
        {
            string folder = Environment.GetEnvironmentVariable("OGRODEK_SIM_OUT");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Path.GetTempPath(), "ogrodek-symulacja");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "symulacja-odblokowania.csv"), Csv(All), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-halina.csv"), RestCsv(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "symulacja-odblokowania-tabele.md"), Report(), new UTF8Encoding(false));
            Assert.That(File.Exists(Path.Combine(folder, "symulacja-odblokowania-tabele.md")), Is.True);
        }

        // ---------- raport ----------

        // Wiersz godzinowy tylko wtedy, gdy coś się zmieniło, oraz na początku każdej doby (08:00) — offline wartości stoją.
        public static string Csv(IEnumerable<Run> list)
        {
            var text = new StringBuilder("wariant;profil_wersji;sprzedaz;godzina;zegar;dzien;minuty_gry;monety;poziom;rabaty;kupione_miejsca;wydane_na_miejsca;tabliczki_od_stopnia;tabliczki_wkrotce;do_kupienia;cel_haliny;cele_w_zasiegu;monety_bez_celu;prosby_haliny;monety_halina;sprzedaz_monet;koszt_nasion;koszt_par\n");
            foreach (var run in list)
            {
                string previous = null;
                foreach (var r in run.Sim.Rows)
                {
                    string values = string.Join(";", r.ActiveMinutes, r.Coins, r.Level, r.Beds, r.MapBought, r.UnlockCoins,
                        r.SignsLocked, r.SignsSoon, r.SignsBuyable, r.Goal, r.Targets, r.IdleCoins, r.Orders, r.OrderCoins, r.SoldCoins, r.SeedCoins, r.PairCoins);
                    if (values == previous && r.Hour % 24 != 0) continue;
                    previous = values;
                    text.Append(string.Join(";", run.Sim.Name, run.BuildName, run.Sim.Sales == SimSales.Customers ? "klientki" : "koszyk", r.Hour, r.Clock, r.Day, values)).Append('\n');
                }
            }
            return text.ToString();
        }

        public static string RestCsv()
        {
            var text = new StringBuilder("odpoczynek_min;profil;prosby;monety_halina;udzial_halina_proc;sprzedaz_monet;monety_D3;monety_D7;poziom_D7;rabaty_D7;koszyk_D7;poziom5;naruszenia_tempa\n");
            foreach (var r in RestRuns)
            {
                var d3 = EndOfDay(r.Sim, 3); var d7 = EndOfDay(r.Sim, 7);
                var violations = CoreTempoTests.Violations(new CoreTempoTests.Variant(r.Sim.Name, r.Sim, false, CoreTempoTests.Week1MaxBeds + 2));
                text.Append(string.Join(";", r.Rest.ToString(CultureInfo.InvariantCulture), r.Profile, r.Sim.FulfilledOrders, r.Sim.OrderCoins, (100 * HalinaShare(r.Sim)).ToString("0.0", CultureInfo.InvariantCulture),
                    r.Sim.SoldCoins, d3.Coins, d7.Coins, d7.Level, d7.Beds, d7.Basket, r.Sim.FirstAt("level5"), violations.Count)).Append('\n');
            }
            return text.ToString();
        }

        static string When(SimMapEvent e) => e == null ? "—" : "D" + e.Day + " " + e.Clock.Substring(e.Clock.IndexOf(' ') + 1) + " (" + e.ActiveMinute + " min, st. " + e.Level + ")";

        // Ofertę pary liczy NoteOffer (nowość „para” z liczbą rabat po zakupie), ofertę miejsca — OfferGoal.
        static string Offer(GardenSim sim, string id, SimMapEvent offer)
        {
            if (Entry(id).Kind != "para") return When(offer);
            var novelty = sim.Novelties.FirstOrDefault(n => n.Kind == "para" && n.Id == int.Parse(id.Substring(5), CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture));
            return novelty == null ? "—" : novelty.Clock + " (" + novelty.ActiveMinute + " min)";
        }

        public static string Report()
        {
            var md = new StringBuilder();
            md.Append("## Zakupy i monety (7 dni, sprzedaż koszyka = gra dziś)\n\n");
            md.Append("| Profil wersji | Gracz | Monety D1/D3/D5/D7 | Stopień D3/D7 | Rabaty D7 | Kupione miejsca (dzień, min gry, stopień) | Wydane na miejsca | Monety bez celu D3/D7 | Halina: prośby / monety / udział | Naruszenia tempa |\n");
            md.Append("|---|---|---|---|---:|---|---:|---|---|---|\n");
            foreach (var run in Runs) md.Append(SummaryRow(run)).Append('\n');
            md.Append("\n## „Co jeśli” sprzedaż tylko klientkom straganu\n\n");
            md.Append("| Profil wersji | Gracz | Monety D1/D3/D5/D7 | Stopień D3/D7 | Rabaty D7 | Kupione miejsca (dzień, min gry, stopień) | Wydane na miejsca | Monety bez celu D3/D7 | Halina: prośby / monety / udział | Naruszenia tempa |\n");
            md.Append("|---|---|---|---|---:|---|---:|---|---|---|\n");
            foreach (var run in Customers) md.Append(SummaryRow(run)).Append('\n');

            md.Append("\n## Kiedy pojawia się tabliczka, kiedy można kupić, kiedy gracz kupuje (rozsądny 90 min)\n\n");
            foreach (var run in Runs.Where(r => r.Player.Reasonable))
            {
                md.Append("### " + run.BuildName + "\n\n| Wpis | Cena | Stopień | Tabliczka „od stopnia” | „Wkrótce” | Do kupienia | Cel Haliny | Oferta (stać gracza) | Kupione |\n|---|---:|---:|---|---|---|---|---|---|\n");
                var touched = run.Sim.MapEvents.Where(e => e.What.EndsWith("→Locked", StringComparison.Ordinal) || e.What.EndsWith("→Buyable", StringComparison.Ordinal) || e.What.EndsWith("→Unlocked", StringComparison.Ordinal)).Select(e => e.Id).Distinct().ToList();
                foreach (var id in GardenSim.Catalog.Keys.Where(touched.Contains))
                {
                    var e = Entry(id);
                    SimMapEvent first(Func<SimMapEvent, bool> match) => run.Sim.MapEvents.FirstOrDefault(m => m.Id == id && match(m));
                    md.Append("| " + id + " (" + e.Name + ") | " + e.Coins + " | " + e.Level + " | " + When(first(m => m.What.EndsWith("→Locked", StringComparison.Ordinal))) + " | " + When(first(m => m.What.EndsWith("→Soon", StringComparison.Ordinal)))
                        + " | " + When(first(m => m.What.EndsWith("→Buyable", StringComparison.Ordinal))) + " | " + When(first(m => m.What.StartsWith("cel", StringComparison.Ordinal))) + " | " + Offer(run.Sim, id, first(m => m.What == "oferta")) + " | " + When(first(m => m.What.EndsWith("→Unlocked", StringComparison.Ordinal))) + " |\n");
                }
                var end = run.Sim.Rows.Last();
                md.Append("\nNa koniec tygodnia: " + end.SignsLocked + " tabliczek „od stopnia”, " + end.SignsSoon + " „Wkrótce”, " + end.SignsBuyable + " do kupienia; cel Haliny: " + (end.Goal.Length == 0 ? "brak" : end.Goal) + ".\n\n");
            }

            md.Append("## Odpoczynek Haliny — przegląd (7 dni, zachłanny gracz robiący prośby)\n\n");
            md.Append("| Profil | " + string.Join(" | ", Rests.Select(r => r.ToString(CultureInfo.InvariantCulture) + " min")) + " |\n|---|" + string.Concat(Rests.Select(_ => "---|")) + "\n");
            foreach (var profile in RestRuns.Select(r => r.Profile).Distinct())
            {
                md.Append("| " + profile + " (prośby / monety / udział) |");
                foreach (var rest in Rests)
                {
                    var r = RestRuns.Single(x => x.Profile == profile && x.Rest == rest);
                    md.Append(" " + r.Sim.FulfilledOrders + " / " + r.Sim.OrderCoins + " / " + (100 * HalinaShare(r.Sim)).ToString("0", CultureInfo.InvariantCulture) + "% |");
                }
                md.Append('\n');
            }
            md.Append("\n| Profil | " + string.Join(" | ", Rests.Select(r => r.ToString(CultureInfo.InvariantCulture) + " min")) + " |\n|---|" + string.Concat(Rests.Select(_ => "---|")) + "\n");
            foreach (var profile in RestRuns.Select(r => r.Profile).Distinct())
            {
                md.Append("| " + profile + " (monety D7 / stopień D7 / poziom 5) |");
                foreach (var rest in Rests)
                {
                    var r = RestRuns.Single(x => x.Profile == profile && x.Rest == rest);
                    int level5 = CoreTempoTests.DayOf(r.Sim, "level5");
                    md.Append(" " + EndOfDay(r.Sim, 7).Coins + " / " + EndOfDay(r.Sim, 7).Level + " / " + (level5 == int.MaxValue ? "—" : "D" + level5) + " |");
                }
                md.Append('\n');
            }

            md.Append("\n## Zdarzenia mapy (każdy przebieg)\n");
            foreach (var run in All)
            {
                md.Append("\n### " + run.Sim.Name + "\n\n");
                var events = run.Sim.MapEvents.Where(e => e.What == "kupiono" || e.What == "oferta" || e.What.StartsWith("cel", StringComparison.Ordinal)).ToList();
                if (events.Count == 0) md.Append("- brak zakupów i zmian celu\n");
                foreach (var e in events) md.Append("- " + e.Clock + " (" + e.ActiveMinute + " min gry, stopień " + e.Level + ", monety " + e.Coins + "): " + (e.What == "kupiono" ? "kupiono " : e.What == "oferta" ? "Halina proponuje " : e.What + ": ") + e.Id + "\n");
            }
            return md.ToString();
        }

        static string SummaryRow(Run run)
        {
            var sim = run.Sim;
            var days = new[] { 1, 3, 5, 7 }.Select(d => EndOfDay(sim, d)).ToArray();
            var bought = sim.MapEvents.Where(e => e.What == "kupiono").Select(e => e.Id + " D" + e.Day + "/" + e.ActiveMinute + "/" + e.Level).ToArray();
            var violations = CoreTempoTests.Violations(run.Variant);
            return "| " + run.BuildName + " | " + run.Player.Name + " | " + string.Join(" / ", days.Select(r => r.Coins)) + " | " + EndOfDay(sim, 3).Level + " / " + EndOfDay(sim, 7).Level + " | " + EndOfDay(sim, 7).Beds
                + " | " + (bought.Length == 0 ? "—" : string.Join(", ", bought)) + " | " + sim.UnlockCoins + " | " + EndOfDay(sim, 3).IdleCoins + " / " + EndOfDay(sim, 7).IdleCoins
                + " | " + sim.FulfilledOrders + " / " + sim.OrderCoins + " / " + (100 * HalinaShare(sim)).ToString("0", CultureInfo.InvariantCulture) + "% | " + (violations.Count == 0 ? "brak" : string.Join("; ", violations)) + " |";
        }
    }
}
