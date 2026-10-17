import copy, os, sys, unittest
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
import scene_logic_lint as S

def plan():
    return {"layout_ogrodu": {"x": 0, "y": 0, "w": 10, "h": 10, "obiekty": [
        {"id": "G01", "nazwa": "Dom", "typ": "budynek", "x": 4, "y": 1, "w": 4, "h": 3, "asset": "dom.png", "wejscie": [5.5, 4]},
        {"id": "G03", "nazwa": "Stragan", "typ": "budynek", "x": 2, "y": 5, "w": 2, "h": 1, "asset": "st.png", "wejscie": [3, 5]},
        {"id": "A01", "nazwa": "Grządka", "typ": "grzadka", "x": 6, "y": 6, "w": 2, "h": 2, "podejscie": [5.5, 7]},
        {"id": "N1", "nazwa": "Basia", "typ": "npc", "x": 5, "y": 5, "w": .5, "h": .5, "stopy": [5.5, 5]},
        {"id": "F", "nazwa": "Płot", "typ": "granica", "x": 0, "y": 0, "w": 10, "h": 10,
         "wierzcholki": [[0, 0], [10, 0], [10, 10], [0, 10], [0, 0]], "przerwy": ["B1"]},
        {"id": "B1", "nazwa": "Brama", "typ": "brama", "x": 0, "y": 4, "w": 1, "h": 1, "prog": [0, 4.5]}],
        "sciezki": [{"id": "P1", "punkty": [[0, 4.5], [5.5, 4.5], [5.5, 4]]},
                    {"id": "P2", "punkty": [[5.5, 4.5], [5.5, 7]]},
                    {"id": "P3", "punkty": [[3, 4.5], [3, 5]]}]}}

REJ = {"assety": [{"id": "stragan", "sprite": "st.png", "skala": {"wzgledem_domu": 0.41}, "podstawa": [2, 1]},
                  {"id": "dom", "sprite": "dom.png", "podstawa": [4, 3]}]}

def reguly(p, rej=REJ, etap=0):
    return [w["regula"] for w in S.lint(p, rej, etap).bledy]

class T(unittest.TestCase):
    def test_czysty_plan_ok(self):
        self.assertEqual(reguly(plan()), [])
    def test_slepy_koniec(self):
        p = plan(); p["layout_ogrodu"]["sciezki"].append({"id": "P9", "punkty": [[5.5, 6], [8.5, 9]]})
        self.assertIn("slepy_koniec", reguly(p))
    def test_nieosiagalna_grzadka(self):
        p = plan(); p["layout_ogrodu"]["obiekty"][2]["podejscie"] = [9, 9]
        self.assertIn("nieosiagalne", reguly(p))
    def test_wyspa(self):
        p = plan(); p["layout_ogrodu"]["sciezki"].append({"id": "P9", "punkty": [[8.5, 1], [8.5, 3]]})
        self.assertIn("wyspa_sciezek", reguly(p))
    def test_stopy_na_meblu(self):
        p = plan(); p["layout_ogrodu"]["obiekty"][3]["stopy"] = [7, 7]
        self.assertIn("stopy", reguly(p))
    def test_kolizja(self):
        p = plan(); p["layout_ogrodu"]["obiekty"][2]["x"] = 7; p["layout_ogrodu"]["obiekty"][2]["y"] = 3
        self.assertIn("kolizja", reguly(p))
    def test_sciezka_przez_dom(self):
        p = plan(); p["layout_ogrodu"]["sciezki"][0]["punkty"].insert(1, [6, 2])
        self.assertIn("sciezka_przez_obiekt", reguly(p))
    def test_plot_otwarty(self):
        p = plan(); p["layout_ogrodu"]["obiekty"][4]["wierzcholki"].pop()
        self.assertIn("plot", reguly(p))
    def test_brama_poza_plotem(self):
        p = plan(); p["layout_ogrodu"]["obiekty"][5]["prog"] = [1, 4.5]
        self.assertIn("plot", reguly(p))
    def test_stragan_daleko(self):
        p = plan(); s = p["layout_ogrodu"]["obiekty"][1]; s["x"], s["y"] = 0, 8
        self.assertIn("stragan", reguly(p))
    def test_stragan_skala(self):
        r = copy.deepcopy(REJ); r["assety"][0]["skala"]["wzgledem_domu"] = 0.6
        self.assertIn("stragan", reguly(plan(), r))
    def test_beczki(self):
        r = copy.deepcopy(REJ); r["assety"][0]["uwagi"] = "cień obejmuje beczki"
        self.assertIn("stragan_beczki", reguly(plan(), r))
    def test_etap_zakupu(self):
        p = plan(); p["layout_ogrodu"]["obiekty"].append({"id": "C1", "nazwa": "G", "typ": "grzadka", "x": 1, "y": 7, "w": 2, "h": 2, "zakup": 1, "podejscie": [0.5, 8]})
        self.assertEqual(reguly(p, etap=0), [])
        self.assertIn("nieosiagalne", reguly(p, etap=1))
    def test_szybkosc(self):
        import time; t = time.time(); S.lint(plan(), REJ); self.assertLess(time.time() - t, 1)

if __name__ == "__main__":
    unittest.main()
