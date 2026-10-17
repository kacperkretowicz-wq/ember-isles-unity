import io, json, os, shutil, sys, tempfile, unittest
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, ".."))
import run_corpus as K

FIX = os.path.join(HERE, "..", "fixtures")


def K_dump(obj, path):
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(obj, fh, ensure_ascii=False)


class Korpus(unittest.TestCase):
    def test_caly_korpus_zlapany(self):
        wyniki = K.korpus()
        self.assertGreaterEqual(len([w for w in wyniki if w["wpadka"] in ("A", "B")]), 2)
        for w in wyniki:
            for p in w["pozycje"]:
                self.assertTrue(p["zlapana"], "%s: %s przepuszczona" % (w["fixture"], p["oczekiwane"]))

    def test_exit_0_i_tabela(self):
        buf = io.StringIO(); old = sys.stdout; sys.stdout = buf
        try:
            kod = K.main([])
        finally:
            sys.stdout = old
        self.assertEqual(kod, 0)
        self.assertIn("| A | A-stragan-obrys-beczki |", buf.getvalue())
        self.assertNotIn("PRZEPUSZCZONA", buf.getvalue())

    def test_przepuszczona_daje_exit_1(self):
        d = tempfile.mkdtemp()
        try:
            shutil.copytree(os.path.join(FIX, "_baza-czysta"), os.path.join(d, "X"))
            K_dump({"wpadka": "X", "musza_pasc": [{"regula": "sciezka_pod_obiektem", "obiekt": "G01"}]}, os.path.join(d, "X", "expected.json"))
            buf = io.StringIO(); old = sys.stdout; sys.stdout = buf
            try:
                kod = K.main(["--fixtures", d])
            finally:
                sys.stdout = old
            self.assertEqual(kod, 1)
            self.assertIn("PRZEPUSZCZONA", buf.getvalue())
        finally:
            shutil.rmtree(d)

    def test_falszywy_alarm_na_czystej(self):
        d = tempfile.mkdtemp()
        try:
            shutil.copytree(os.path.join(FIX, "B-w1r3-runda2"), os.path.join(d, "Y"))
            K_dump({"wpadka": "Y", "musza_pasc": [], "czysty": True}, os.path.join(d, "Y", "expected.json"))
            w = K.korpus(d)
            self.assertFalse(w[0]["pozycje"][0]["zlapana"])
        finally:
            shutil.rmtree(d)


class RaportCs(unittest.TestCase):
    def test_parsowanie_bledy_txt(self):
        f = K.wczytaj_cs(os.path.join(FIX, "B-w1r3-runda2", "csharp-runda2.txt"))
        self.assertEqual(len(f), 6)  # 3 unikalne × 2 stany; render [etykieta-uklad] pominięty
        self.assertEqual({K.klucz_cs(x) for x in f}, {("L4", "kolizja P02", "G01"), ("L1", "W1", ""), ("L4", "trasa Basia", "wejscie:P13"), ("L4", "trasa Basia", "sprzedaz:P13")})

    def test_parsowanie_json_i_totext(self):
        d = tempfile.mkdtemp()
        try:
            j = os.path.join(d, "r.json")
            K_dump({"walidator": {"findings": [{"Rule": "L1", "Id": "W1", "Message": "zatoka NPC w obiekcie G01", "Pass": False, "State": "start"},
                                                  {"Rule": "L10", "Id": "A01", "Message": "ok", "Pass": True}]}}, j)
            self.assertEqual([x["Id"] for x in K.wczytaj_cs(j)], ["W1"])
            t = os.path.join(d, "r.txt")
            with open(t, "w", encoding="utf-8") as fh:
                fh.write("Walidator logiki planu: 3 PASS, 1 FAIL\nFAIL L4 [start] kolizja P02: ścieżka wchodzi pod G01 (Dom) na 0.26 kratki (kratka x=7.6, y=9.42)\n")
            self.assertEqual([K.klucz_cs(x) for x in K.wczytaj_cs(t)], [("L4", "kolizja P02", "G01")])
        finally:
            shutil.rmtree(d)

    def test_rozjazd_B_zero(self):
        d = os.path.join(FIX, "B-w1r3-runda2")
        rz = K.rozjazd(K.wczytaj_cs(os.path.join(d, "csharp-runda2.txt")), K.wczytaj(os.path.join(d, "plan.json")), K.wczytaj(os.path.join(d, "rejestr.json")))
        self.assertEqual((len(rz["wspolne"]), len(rz["tylko_cs"]), len(rz["tylko_lint"])), (4, 0, 0))

    def test_rozjazd_A_tylko_lint(self):
        d = os.path.join(FIX, "A-stragan-obrys-beczki")
        rz = K.rozjazd(K.wczytaj_cs(os.path.join(d, "csharp-0fail.txt")), K.wczytaj(os.path.join(d, "plan.json")), K.wczytaj(os.path.join(d, "rejestr.json")))
        self.assertEqual(rz["tylko_cs"], [])
        self.assertEqual(sorted(t[0].split("/")[0] for t in rz["tylko_lint"]), ["stragan", "stragan_beczki"])

    def test_tylko_cs_daje_exit_1(self):
        d = os.path.join(FIX, "B-w1r3-runda2")
        buf = io.StringIO(); old = sys.stdout; sys.stdout = buf
        try:
            kod = K.main(["--csharp-report", os.path.join(d, "csharp-runda2.txt"), "--plan", os.path.join(FIX, "_baza-czysta", "plan.json"), "--rejestr", os.path.join(d, "rejestr.json")])
        finally:
            sys.stdout = old
        self.assertEqual(kod, 1)
        self.assertIn("tylko C# (lint przepuszcza", buf.getvalue())


if __name__ == "__main__":
    unittest.main()
