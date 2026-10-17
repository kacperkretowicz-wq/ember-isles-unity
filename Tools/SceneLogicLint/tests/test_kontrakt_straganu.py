"""Testy kontraktu straganu z ustaleń Kacpra 16.10 (kontrakt_straganu.py + reguły w lincie i porcie C#).

Baza: plan W1-r9 (duży zamknięty plac G03 przy zachodniej drodze, rezerwacje ozdób, do_zakupu),
skopiowany do KorpusWpadek/fixtures/_baza-w1r9-targ. Mutacje = znane regresje z W1 (lint-w1-r4.py),
które wcześniej istniały tylko w łatanej w locie kopii lintu.
"""
import copy, json, os, sys, unittest
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, ".."))
import scene_logic_lint as S
import kontrakt_straganu as KS

FIX = os.path.join(HERE, "..", "..", "KorpusWpadek", "fixtures")


def _load(d, n):
    with open(os.path.join(FIX, d, n), encoding="utf-8") as fh:
        return json.load(fh)


W1_PLAN, W1_REJ = _load("_baza-w1r9-targ", "plan.json"), _load("_baza-w1r9-targ", "rejestr.json")
STARY_PLAN, STARY_REJ = _load("_baza-czysta", "plan.json"), _load("_baza-czysta", "rejestr.json")


def w1():
    return copy.deepcopy(W1_PLAN)


def obj(p, oid):
    return next(o for o in p["layout_ogrodu"]["obiekty"] if o["id"] == oid)


def bledy(p, etap=0, rej=None):
    return S.lint(p, rej if rej is not None else W1_REJ, etap).bledy


def reguly(p, etap=0):
    return {w["regula"] for w in bledy(p, etap)}


class KontraktStraganu(unittest.TestCase):
    def test_w1r9_czysty_na_wszystkich_etapach(self):
        for e in range(10):
            self.assertEqual([], [(w["regula"], w["opis"]) for w in bledy(w1(), e)], "etap %d" % e)

    def test_stary_plan_ostrzega_o_ustaleniach(self):
        R = S.lint(copy.deepcopy(STARY_PLAN), STARY_REJ, 0)
        self.assertEqual([], R.bledy)
        self.assertIn("stragan_ustalenia", {w["regula"] for w in R.wpisy})

    def test_nowy_kontrakt_wykrywany(self):
        p = w1()
        self.assertTrue(KS.targ_zamkniety(obj(p, "G03")))
        self.assertTrue(KS.nowy_kontrakt(p, obj(p, "G03")))
        self.assertFalse(KS.nowy_kontrakt(STARY_PLAN, obj(copy.deepcopy(STARY_PLAN), "G03")))

    def test_brak_klodki_placu(self):
        p = w1()
        p["layout_ogrodu"]["obiekty"] = [o for o in p["layout_ogrodu"]["obiekty"] if o["id"] != "R8-targ-klodka"]
        self.assertIn("targ_zamkniety", reguly(p))

    def test_gotowy_asset_na_placu(self):
        p = w1(); obj(p, "G03")["asset"] = "Assets/ImportedEmber/Inbox/Buildings/w4-stall-l1.png"
        self.assertIn("targ_zamkniety", reguly(p))

    def test_odblokowanie_nie_w_samouczku(self):
        p = w1(); obj(p, "G03")["odblokowanie"]["etap"] = "poziom_7"
        self.assertIn("targ_zamkniety", reguly(p))

    def test_zla_droga_klientow(self):
        p = w1(); obj(p, "G03")["rezerwacja_W4"]["droga"] = "P09"
        self.assertIn("stragan_przy_drodze", reguly(p))

    def test_brak_dojscia(self):
        p = w1(); obj(p, "G03")["rezerwacja_W4"]["dojscie"] = "P404"
        self.assertIn("stragan_przy_drodze", reguly(p))

    def test_nieistniejaca_brama(self):
        p = w1(); obj(p, "G03")["rezerwacja_W4"]["brama_klientow"] = "XX"
        self.assertIn("stragan_przy_drodze", reguly(p))

    def test_brama_po_drugiej_stronie_z_limitem(self):
        p = w1(); obj(p, "G03")["rezerwacja_W4"]["brama_klientow"] = "NE"
        self.assertNotIn("stragan_przy_drodze", reguly(p))  # bez limitu brama NE istnieje — OK
        p["layout_ogrodu"]["kontrakt_straganu"] = {"max_odl_bramy_D": 1.4}
        self.assertIn("stragan_przy_drodze", reguly(p))

    def test_zla_strona(self):
        p = w1(); p["layout_ogrodu"]["stragan_strona"] = "wschod"
        self.assertIn("stragan_strona", reguly(p))

    def test_min_odleglosc_od_domu(self):
        p = w1(); p["kontrakt_straganu"] = {"min_odl_D": 9}
        self.assertIn("stragan_odstep", reguly(p))
        p["kontrakt_straganu"] = {"max_odl_D": 0.1}
        self.assertIn("stragan_odstep", reguly(p))

    def test_rezerwacja_w4_niezgodna(self):
        p = w1(); obj(p, "G03")["rezerwacja_W4"]["footprint"] = [3, 1]
        self.assertIn("stragan_rezerwacja", reguly(p))

    def test_ozdoba_poza_rezerwacja(self):
        p = w1(); obj(p, "W407")["x"] = -10
        self.assertIn("rezerwacja_dekoracji", reguly(p))

    def test_ozdoba_z_cudzym_wlascicielem(self):
        p = w1(); obj(p, "W407")["w_rezerwacji"] = "G01"
        self.assertIn("rezerwacja_dekoracji", reguly(p))

    def test_ozdoby_w_rezerwacji_nie_moga_na_siebie_wchodzic(self):
        p = w1(); obj(p, "W408")["x"] = obj(p, "W407")["x"]; obj(p, "W408")["y"] = obj(p, "W407")["y"]
        self.assertIn("kolizja_podstaw", reguly(p))

    def test_do_zakupu_usuwa_ozdobe_od_etapu(self):
        p = w1(); o = obj(p, "W407"); o["x"] = -10; o["do_zakupu"] = 0
        self.assertNotIn("rezerwacja_dekoracji", reguly(p))

    def test_przed_domem_w_nowym_kontrakcie(self):
        p = copy.deepcopy(STARY_PLAN); st = obj(p, "G03")
        st["rezerwacja_W4"] = {"footprint": [st["w"], st["h"]], "front": "+y", "droga": "P01"}
        R = S.lint(p, STARY_REJ, 0)
        self.assertIn("stragan_os", {w["regula"] for w in R.bledy})
        self.assertNotIn("stragan_ustalenia", {w["regula"] for w in R.wpisy})

    def test_brama_po_kierunku_i_id(self):
        bramy = [{"id": "G12", "typ": "brama", "nazwa": "Brama NW"}, {"id": "G-SW", "typ": "brama", "nazwa": "Brama SW"}]
        self.assertEqual("G12", KS.znajdz_brame(bramy, "NW")["id"])
        self.assertEqual("G-SW", KS.znajdz_brame(bramy, "G-SW")["id"])
        self.assertIsNone(KS.znajdz_brame(bramy, "NE"))


if __name__ == "__main__":
    unittest.main()
