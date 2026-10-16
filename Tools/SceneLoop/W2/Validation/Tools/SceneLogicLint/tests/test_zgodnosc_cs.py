"""Testy reguł zgodności z C# PlanLogicValidator (zgodnosc_cs.py)."""
import copy, json, os, sys, unittest
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, ".."))
import scene_logic_lint as S

BAZA = os.path.join(HERE, "..", "..", "KorpusWpadek", "fixtures", "_baza-czysta")


def _wczytaj(name):
    with open(os.path.join(BAZA, name), encoding="utf-8") as fh:
        return json.load(fh)


PLAN = _wczytaj("plan.json")
REJ = _wczytaj("rejestr.json")


def plan():
    return copy.deepcopy(PLAN)


def rej():
    return copy.deepcopy(REJ)


def O(p, i):
    return next(o for o in p["layout_ogrodu"]["obiekty"] if o["id"] == i)


def P(p, i):
    return next(s for s in p["layout_ogrodu"]["sciezki"] if s["id"] == i)


def bledy(p, r=None, etap=0, **kw):
    return S.lint(p, REJ if r is None else r, etap, **kw).bledy


def reguly(p, r=None, etap=0):
    return [w["regula"] for w in bledy(p, r, etap)]


def B(p, r=None, etap=0):  # plan wpadki B (runda 2 W1-r3)
    p["layout_ogrodu"]["sciezki"][0]["punkty"] = [[0, 10.5], [5.5, 10.5]]
    P(p, "P02")["punkty"] = [[5.5, 10.5], [7.5, 10.5], [7.5, 9.55], [8.95, 9.55]]
    O(p, "G01")["wejscie"] = [8.95, 9.55]
    return p


class Baza(unittest.TestCase):
    def test_baza_czysta(self):
        self.assertEqual(reguly(plan()), [])

    def test_automatycznie_tylko_schema_2(self):
        p = B(plan()); del p["schema_version"]
        self.assertNotIn("sciezka_pod_obiektem", reguly(p))
        self.assertIn("sciezka_pod_obiektem", [w["regula"] for w in bledy(p, zgodnosc=True)])
        self.assertNotIn("sciezka_pod_obiektem", [w["regula"] for w in bledy(B(plan()), zgodnosc=False)])

    def test_pole_cs(self):
        w = next(w for w in bledy(B(plan())) if w["regula"] == "sciezka_pod_obiektem")
        self.assertEqual(w["cs"], ["L4", "kolizja P02"])
        self.assertEqual(w["obiekt"], "G01")


class SciezkaPodObiektem(unittest.TestCase):
    def test_ulamkowe_nachodzenie_026(self):
        w = [w for w in bledy(B(plan())) if w["regula"] == "sciezka_pod_obiektem"]
        self.assertEqual(len(w), 1)
        self.assertIn("0.26 kratki", w[0]["opis"])
        self.assertAlmostEqual(w[0]["xy"][0], 7.605, places=3)
        self.assertAlmostEqual(w[0]["xy"][1], 9.42, places=3)

    def test_stara_regula_nie_widzi(self):  # dowód, że to była dziura: środek ścieżki leży na krawędzi domu
        self.assertNotIn("sciezka_przez_obiekt", reguly(B(plan())))

    def test_cel_na_krawedzi_dozwolony(self):  # ślepy koniec może dotknąć własnego celu (ganek, lada)
        p = plan(); P(p, "P05")["punkty"] = [[9, 12.2], [9, 11.7]]
        self.assertNotIn("sciezka_pod_obiektem", reguly(p))

    def test_szerokosc_ma_znaczenie(self):
        p = B(plan())
        for s in p["layout_ogrodu"]["sciezki"]:
            s["szerokosc_kafelki"] = 0.02
        self.assertNotIn("sciezka_pod_obiektem", reguly(p))

    def test_podstawa_z_rejestru_nie_z_planu(self):
        # stragan: plan 3x2, rejestr 2x1,2 — ścieżka pod rezerwacją, ale nie pod narysowaną podstawą = brak FAIL (jak C#)
        p = plan(); O(p, "G03").update({"x": 7.5, "y": 10.6, "w": 3, "h": 2, "wejscie": [9, 12.6], "klient": [9, 12.9]})
        P(p, "P04")["punkty"] = [[5.5, 10.5], [5.5, 13], [9, 13]]; P(p, "P05")["punkty"] = [[9, 13], [9, 12.6]]
        self.assertNotIn("sciezka_pod_obiektem", reguly(p))


class Zatoki(unittest.TestCase):
    def test_zatoka_w_domu(self):
        p = plan(); p["layout_ogrodu"]["zatoki_npc"] = [{"id": "W1", "stopy": [8.95, 9.55]}]
        w = [w for w in bledy(p) if w["regula"] == "zatoka_w_obiekcie"]
        self.assertEqual(len(w), 1); self.assertEqual(w[0]["w_obiekcie"], "G01")

    def test_zatoka_na_ziemi(self):
        p = plan(); p["layout_ogrodu"]["zatoki_npc"] = [{"id": "W1", "stopy": [6.7, 10.05]}]
        self.assertNotIn("zatoka_w_obiekcie", reguly(p))


class Trasy(unittest.TestCase):
    def test_nieistniejaca_sciezka(self):
        p = plan(); p["layout_ogrodu"]["ruch_npc"] = {"trasy": [{"id": "Basia", "wejscie": ["NE", "P01", "P13"], "sprzedaz": ["P13", "P05"], "stacja": [1, 2]}]}
        w = [w for w in bledy(p) if w["regula"] == "trasa_bez_sciezki"]
        self.assertEqual(sorted(x["trasa"] for x in w), ["sprzedaz", "wejscie"])
        self.assertTrue(all(x["sciezka"] == "P13" for x in w))

    def test_istniejace_i_nie_sciezki(self):
        p = plan(); p["layout_ogrodu"]["ruch_npc"] = {"trasy": [{"id": "X", "wejscie": ["NE", "P01", "P05", "BAS", "J", [1, 2]]}]}
        self.assertNotIn("trasa_bez_sciezki", reguly(p))

    def test_sciezka_z_pozniejszego_zakupu_istnieje(self):  # C#: id ze wszystkich sciezki, niezależnie od etapu
        p = plan(); p["layout_ogrodu"]["sciezki"].append({"id": "P16", "szerokosc_kafelki": 0.52, "punkty": [[5.5, 12.2], [5.5, 14]], "od_zakupu": 7})
        p["layout_ogrodu"]["ruch_npc"] = {"trasy": [{"id": "X", "wejscie": ["P16"]}]}
        self.assertNotIn("trasa_bez_sciezki", reguly(p))


class Graf(unittest.TestCase):
    def test_skos(self):
        p = plan(); P(p, "P02")["punkty"] = [[7.1, 10.5], [8.95, 9.82]]
        self.assertIn("sciezka_skos", reguly(p))

    def test_koniec_bez_celu_i_przerwa(self):
        p = plan(); p["layout_ogrodu"]["sciezki"].append({"id": "BAY", "szerokosc_kafelki": 0.52, "punkty": [[8.95, 9.82], [9.9, 9.82], [9.9, 10.1]]})
        r = reguly(p)
        self.assertIn("koniec_bez_celu", r); self.assertIn("przerwa", r)

    def test_rozlaczny(self):
        p = plan(); p["layout_ogrodu"]["sciezki"].append({"id": "P09", "szerokosc_kafelki": 0.52, "punkty": [[14, 14], [16, 14]]})
        self.assertIn("graf_rozlaczny", reguly(p))

    def test_skrzyzowanie_laczy_graf(self):  # C# dzieli odcinki w punktach przecięcia (X), nie tylko na końcach
        p = plan(); p["layout_ogrodu"]["obiekty"].append({"id": "A01", "nazwa": "G", "typ": "grzadka", "x": 3, "y": 14, "w": 2, "h": 2, "podejscie": [4, 13.5]})
        p["layout_ogrodu"]["sciezki"].append({"id": "P09", "szerokosc_kafelki": 0.52, "punkty": [[4, 11.5], [4, 13.5]]})
        p["layout_ogrodu"]["sciezki"].append({"id": "P10", "szerokosc_kafelki": 0.52, "punkty": [[3, 12.2], [5.5, 12.2]]})
        p["layout_ogrodu"]["nakladki"] = [{"id": "L1", "kotwica": [4, 11.5]}, {"id": "L2", "kotwica": [3, 12.2]}]
        self.assertNotIn("graf_rozlaczny", reguly(p))

    def test_brama_bez_drogi(self):
        p = plan(); P(p, "P01")["punkty"] = [[0.5, 10.5], [7.1, 10.5]]
        self.assertIn("brama_bez_drogi", reguly(p))


class Postacie(unittest.TestCase):
    def npc(self, p, stopy):
        p["layout_ogrodu"]["obiekty"].append({"id": "G07", "nazwa": "Basia przy stole", "typ": "npc", "x": stopy[0] - .3, "y": stopy[1] - .6, "w": .6, "h": .6, "stan": "start", "stopy": stopy})
        return p

    def test_stopy_przy_scianie_z_marginesem(self):  # 0,1 kratki od domu — stara reguła (ścisłe wnętrze) przepuszcza
        p = self.npc(plan(), [8.0, 9.6])
        self.assertIn("stopy_w_obiekcie", reguly(p))

    def test_stopy_daleko_od_sciezki(self):
        p = self.npc(plan(), [3, 3])
        self.assertIn("stopy_daleko", reguly(p))

    def test_basia_stol(self):
        r = rej(); r["assety"].append({"id": "stol-basi", "sprite": "t.png", "rola": "swiat", "do_sceny": True, "status": "zatwierdzony", "zrodlo_statusu": "t", "typy": ["mebel"], "kotwica": "srodek_podstawy", "podstawa": [0.86, 0.86], "rola_mebla": "stol", "rozmiar_px": [10, 10], "alfa_px": [0, 0, 9, 9], "skala": {"wymiar": "szerokosc", "wzgledem_domu": 0.2}})
        p = self.npc(plan(), [3.0, 10.5])
        p["layout_ogrodu"]["obiekty"].append({"id": "G04", "nazwa": "Stół", "typ": "mebel", "x": 2.5, "y": 11.3, "w": 1, "h": 1, "asset": "t.png", "podejscie": [3, 11.3]})
        self.assertIn("basia_stol", reguly(p, r))


class Rejestr(unittest.TestCase):
    def test_brak_wpisu(self):
        p = plan(); O(p, "G03")["asset"] = "Assets/ImportedEmber/inny.png"
        self.assertIn("asset_rejestr", reguly(p))

    def test_ikona(self):
        p = plan(); O(p, "G03")["asset"] = "Assets/ImportedEmber/Inbox/Icons/stall.png"
        self.assertIn("asset_rejestr", reguly(p))

    def test_odrzucony(self):
        r = rej(); next(a for a in r["assety"] if a["id"] == "stragan")["status"] = "odrzucony"
        self.assertIn("asset_rejestr", reguly(plan(), r))

    def test_podstawa_wieksza_niz_rezerwacja(self):
        p = plan(); O(p, "G03").update({"w": 1.5})
        self.assertIn("podstawa_wieksza", reguly(p))

    def test_skala_basi(self):
        r = rej(); r["assety"].append({"id": "basia", "sprite": "b.png", "rola": "swiat", "do_sceny": True, "status": "zatwierdzony", "zrodlo_statusu": "t", "typy": ["npc"], "kotwica": "stopy", "podstawa": [0.4, 0.4], "rozmiar_px": [160, 160], "alfa_px": [56, 21, 115, 144], "skala": {"wymiar": "wysokosc", "wzgledem_domu": 0.5}})
        self.assertIn("rejestr_skala", reguly(plan(), r))

    def test_bez_rejestru_brak_l10(self):
        self.assertNotIn("asset_rejestr", [w["regula"] for w in S.lint(plan(), None, 0).bledy])


class Start(unittest.TestCase):
    def test_zwierzeta(self):
        p = plan(); p["layout_ogrodu"]["rysowanie_startu"]["zwierzeta"] = True
        self.assertIn("start_zakazane", reguly(p))

    def test_zwierze_w_planie(self):
        p = plan(); p["layout_ogrodu"]["obiekty"].append({"id": "K1", "nazwa": "Kura", "typ": "zwierze", "x": 3, "y": 3, "w": .5, "h": .5})
        self.assertIn("start_zakazane", reguly(p))


class PlotIBramy(unittest.TestCase):
    def test_brama_bez_otworu(self):
        p = plan(); p["layout_ogrodu"]["obiekty"].append({"id": "G13", "nazwa": "Brama", "typ": "brama", "x": 19, "y": 8, "w": 0.1, "h": 0.1, "prog": [20, 8.5], "rejestr": "brama-slupki"})
        self.assertIn("plot_otwory", reguly(p))

    def test_orientacja(self):
        r = rej(); r["assety"].append({"id": "brama-sprite", "sprite": "g.png", "rola": "swiat", "do_sceny": True, "status": "zatwierdzony", "zrodlo_statusu": "t", "typy": ["brama"], "kotwica": "srodek_podstawy", "podstawa": [1, .2], "orientacja": "x", "rozmiar_px": [10, 10], "alfa_px": [0, 0, 9, 9], "skala": {"wymiar": "szerokosc", "wzgledem_domu": .16}})
        p = plan(); O(p, "G12")["rejestr"] = "brama-sprite"
        self.assertIn("brama_orientacja", reguly(p, r))

    def test_granica_bez_obrysu(self):
        p = plan(); b = O(p, "G10")
        for k in ("x", "y", "w", "h"):
            del b[k]
        r = [w for w in bledy(p) if w["regula"] in ("dane", "plot_otwory", "brama_poza_plotem")]
        self.assertEqual([w["regula"] for w in r], ["dane"])


class Grzadki(unittest.TestCase):
    def grzadki(self, p, pozycje, zakup=None):
        for i, (x, y) in enumerate(pozycje):
            o = {"id": "C%02d" % (i + 1), "nazwa": "G", "typ": "grzadka", "x": x, "y": y, "w": 2, "h": 2, "podejscie": [x + 1, y - .5]}
            if zakup:
                o.update({"stan": "ukryta", "zakup": zakup[i]})
            p["layout_ogrodu"]["obiekty"].append(o)
        p["layout_ogrodu"]["sciezki"].append({"id": "P20", "szerokosc_kafelki": 0.52, "punkty": [[5.5, 12.2], [5.5, 13.5], [15, 13.5]]})
        p["layout_ogrodu"]["nakladki"] = [{"id": "L", "kotwica": [15, 13.5]}]
        return p

    def test_dziura_w_bloku(self):
        p = self.grzadki(plan(), [(6, 14), (8, 14), (10, 14), (10, 16)])
        self.assertIn("grzadki_siatka", reguly(p))

    def test_dziura_w_etapie_posrednim_tylko_ostrzezenie(self):
        p = self.grzadki(plan(), [(6, 14), (8, 14), (10, 14), (10, 16), (6, 16), (8, 16)], zakup=[1, 1, 2, 2, 3, 3])
        p["layout_ogrodu"]["zakupy_par"] = [{"id": 1}, {"id": 2}, {"id": 3}]
        self.assertNotIn("grzadki_siatka", reguly(p, etap=2))
        self.assertIn("grzadki_siatka", [w["regula"] for w in S.lint(p, REJ, 2).wpisy])
        self.assertNotIn("grzadki_siatka", reguly(p, etap=3))


class Stragan(unittest.TestCase):
    def test_brak_klienta(self):
        p = plan(); del O(p, "G03")["klient"]
        self.assertIn("stragan_klient", reguly(p))

    def test_klient_za_lada(self):
        p = plan(); O(p, "G03")["klient"] = [9, 10.4]
        self.assertIn("stragan_klient", reguly(p))

    def test_dotyka_domu(self):
        p = plan(); O(p, "G03").update({"y": 9.7})
        self.assertIn("stragan_odstep", reguly(p))

    def test_daleko_od_drogi_glownej(self):
        p = plan(); P(p, "P01")["punkty"] = [[0, 10.5], [0.5, 10.5], [0.5, 14.5], [5.5, 14.5], [5.5, 10.5], [7.1, 10.5]]
        self.assertIn("stragan_przy_drodze", reguly(p))


class Dane(unittest.TestCase):
    def test_brak_szerokosci(self):
        p = plan(); del P(p, "P05")["szerokosc_kafelki"]
        self.assertIn("dane", reguly(p))

    def test_szerokosc_zamiast_szerokosc_kafelki_ostrzezenie(self):
        p = plan(); s = P(p, "P05"); s["szerokosc"] = s.pop("szerokosc_kafelki")
        self.assertNotIn("dane", reguly(p))
        self.assertIn("dane", [w["regula"] for w in S.lint(p, REJ, 0).wpisy])

    def test_powtorzone_id(self):
        p = plan(); p["layout_ogrodu"]["obiekty"].append(copy.deepcopy(O(p, "G12")))
        self.assertIn("dane", reguly(p))

    def test_szybkosc(self):
        import time
        t = time.time(); S.lint(B(plan()), REJ, 0); self.assertLess(time.time() - t, 1)


if __name__ == "__main__":
    unittest.main()
