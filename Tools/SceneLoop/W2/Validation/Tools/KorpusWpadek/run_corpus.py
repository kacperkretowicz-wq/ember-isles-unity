#!/usr/bin/env python3
"""Korpus wpadek walidatorów (narzędzie #10): każda znana wpadka (C# PlanLogicValidator ↔ SceneLogicLint)
jako minimalna fixture + expected.json. Lint MUSI złapać każdą — inaczej exit 1.

Użycie:
  python3 Tools/KorpusWpadek/run_corpus.py                       # cały korpus, tabela po polsku
  python3 Tools/KorpusWpadek/run_corpus.py --json wynik.json
  python3 Tools/KorpusWpadek/run_corpus.py --csharp-report bledy.txt --plan P --rejestr R
        # rozjazd: co zgłosił tylko C#, co tylko lint (raport C#: bledy.txt / renderchek.json / LogicReport.ToJson)
Kod wyjścia: 0 = wszystko złapane, 1 = jakaś wpadka przepuszczona (albo fałszywy alarm na fixture czystej), 2 = złe wejście.
"""
import argparse, json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "SceneLogicLint"))
import scene_logic_lint as S  # noqa: E402

FIXTURES = os.path.join(HERE, "fixtures")

# Stare reguły lintu (bez pola "cs") → najbliższa reguła C#, żeby rozjazd nie liczył ich podwójnie.
STARE_DO_CS = {"kolizja": "L3", "sciezka_przez_obiekt": "L4", "plot": "L5", "brama_bez_sciezki": "L4", "stopy": "L1",
               "nieosiagalne": "L8", "brak_podejscia": "L8", "slepy_koniec": "L4", "wyspa_sciezek": "L4", "stragan": "Stragan"}


def wczytaj(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def etapy_planu(plan, tryb="wszystkie"):
    L = plan["layout_ogrodu"]
    if tryb == "cs":  # jak C#: start i po wszystkich zakupach
        mx = len(L.get("zakupy_par") or [])
        return [0] + ([mx] if mx > 0 else [])
    mx = max([o.get("zakup", 0) for o in L["obiekty"]] + [s.get("od_zakupu", 0) for s in L.get("sciezki", [])] + [0])
    return list(range(int(mx) + 1))


def uruchom_lint(plan, rej, etapy):
    out = []
    for e in etapy:
        for w in S.lint(plan, rej, e).wpisy:
            w = dict(w); w["etap"] = e
            out.append(w)
    return out


def pasuje(w, oczek):
    if w["poziom"] != "BŁĄD" or w["regula"] != oczek["regula"]:
        return False
    if "obiekt" in oczek and w.get("obiekt") != oczek["obiekt"]:
        return False
    for k in ("sciezka", "trasa", "w_obiekcie", "z"):
        if k in oczek and w.get(k) != oczek[k]:
            return False
    if "zawiera" in oczek and oczek["zawiera"] not in w["opis"]:
        return False
    if "etap" in oczek and w["etap"] != oczek["etap"]:
        return False
    if "xy" in oczek:
        xy = w.get("xy")
        if not xy or abs(xy[0] - oczek["xy"][0]) > 0.011 or abs(xy[1] - oczek["xy"][1]) > 0.011:
            return False
    return True


def opis_oczek(o):
    s = o["regula"] + (" @ " + o["obiekt"] if o.get("obiekt") else "")
    extra = ["%s=%s" % (k, o[k]) for k in ("sciezka", "trasa", "w_obiekcie", "zawiera", "xy") if k in o]
    return s + (" (" + ", ".join(extra) + ")" if extra else "")


def korpus(katalog=FIXTURES):
    wyniki = []
    for name in sorted(os.listdir(katalog)):
        d = os.path.join(katalog, name)
        if not os.path.isfile(os.path.join(d, "expected.json")):
            continue
        exp = wczytaj(os.path.join(d, "expected.json"))
        plan = wczytaj(os.path.join(d, "plan.json"))
        rp = os.path.join(d, "rejestr.json")
        rej = wczytaj(rp) if os.path.exists(rp) else None
        wpisy = uruchom_lint(plan, rej, exp.get("etapy") or etapy_planu(plan))
        bledy = [w for w in wpisy if w["poziom"] == "BŁĄD"]
        poz = []
        for o in exp.get("musza_pasc", []):
            hit = next((w for w in bledy if pasuje(w, o)), None)
            poz.append({"oczekiwane": opis_oczek(o), "zlapana": hit is not None, "lint": hit and "[%s] %s" % (hit["regula"], hit["opis"])})
        uzyte = [w for w in bledy if any(pasuje(w, o) for o in exp.get("musza_pasc", []))]
        if exp.get("czysty"):
            poz.append({"oczekiwane": "0 BŁĘDÓW (fixture kontrolna)", "zlapana": not bledy, "kontrolna": True,
                        "lint": "; ".join("[%s] %s" % (w["regula"], w["opis"]) for w in bledy[:3]) or "0 błędów"})
        r = {"fixture": name, "wpadka": exp.get("wpadka", name), "opis": exp.get("opis", ""), "pozycje": poz,
             "dodatkowe": sorted({w["regula"] for w in bledy if w not in uzyte}), "liczba_bledow": len(bledy)}
        cr = exp.get("csharp_raport")
        if cr and os.path.exists(os.path.join(d, cr)):
            r["rozjazd"] = rozjazd(wczytaj_cs(os.path.join(d, cr)), plan, rej)
        wyniki.append(r)
    return wyniki


def _stan(p):
    if p.get("kontrolna"):
        return "CZYSTA (0 błędów)" if p["zlapana"] else "FAŁSZYWY ALARM: " + p["lint"]
    return "ZŁAPANA" if p["zlapana"] else "PRZEPUSZCZONA"


def drukuj_korpus(wyniki, out=None):
    out = out or sys.stdout
    print("Korpus wpadek walidatorów — SceneLogicLint ↔ PlanLogicValidator (C#)", file=out)
    print("", file=out)
    print("| Wpadka | Fixture | Co musi paść | Wynik |", file=out)
    print("|---|---|---|---|", file=out)
    zl = razem = 0
    for r in wyniki:
        for p in r["pozycje"]:
            razem += 1; zl += p["zlapana"]
            print("| %s | %s | %s | %s |" % (r["wpadka"], r["fixture"], p["oczekiwane"], _stan(p)), file=out)
    print("", file=out)
    for r in wyniki:
        if r["dodatkowe"]:
            print("  %s: inne błędy lintu (poza expected): %s" % (r["fixture"], ", ".join(r["dodatkowe"])), file=out)
        if "rozjazd" in r:
            rz = r["rozjazd"]
            print("  %s: rozjazd z dołączonym raportem C#: wspólne %d, tylko C# %d, tylko lint %d" % (r["fixture"], len(rz["wspolne"]), len(rz["tylko_cs"]), len(rz["tylko_lint"])), file=out)
    przep = razem - zl
    print("WYNIK: %d/%d pozycji OK — %s" % (zl, razem, "żadna znana wpadka nie przechodzi przez lint" if not przep else "NIE: %d przepuszczone / fałszywe alarmy" % przep), file=out)
    return przep


# ---------------- raport C# ----------------
RE_TXT = re.compile(r"^\s*\d+\.\s*\[plan (\S+)\]\s+(.*?):\s(.*?)(?:\s*\(kratka x=([^,]+), y=([^)]+)\))?\s*$")
RE_TOTEXT = re.compile(r"^FAIL (\S+) \[([^\]]*)\] (.*?): (.*?)(?:\s*\(kratka x=([^,]+), y=([^)]+)\))?\s*$")


def wczytaj_cs(path):
    """Lista FAIL C#: {"Rule","Id","Message","State"} z bledy.txt, ToText() albo JSON (renderchek / LogicReport.ToJson)."""
    with open(path, encoding="utf-8") as fh:
        txt = fh.read()
    try:
        data = json.loads(txt)
    except ValueError:
        data = None
    out = []
    if data is not None:
        fnd = (data.get("walidator") or {}).get("findings") if isinstance(data, dict) else None
        if fnd is None and isinstance(data, dict):
            fnd = data.get("findings")
        for f in fnd or []:
            if not f.get("Pass", True):
                out.append({"Rule": f.get("Rule"), "Id": f.get("Id"), "Message": f.get("Message", ""), "State": f.get("State")})
        return out
    for line in txt.splitlines():
        m = RE_TXT.match(line)
        if m:
            out.append({"Rule": m.group(1), "Id": m.group(2), "Message": m.group(3), "State": None}); continue
        m = RE_TOTEXT.match(line)
        if m:
            out.append({"Rule": m.group(1), "Id": m.group(3), "Message": m.group(4), "State": m.group(2)})
    return out


def klucz_cs(f):
    rule, i, msg = f["Rule"], f["Id"], f.get("Message", "")
    extra = ""
    if i.startswith("kolizja "):
        m = re.search(r"pod (\S+)", msg); extra = m.group(1) if m else ""
    elif i.startswith("trasa "):
        m = re.search(r"trasa '([^']+)' używa nieistniejącej ścieżki (\S+)", msg); extra = "%s:%s" % m.groups() if m else ""
    return (rule, i, extra)


def klucz_lint(w):
    rule, i = w["cs"]
    extra = ""
    if i.startswith("kolizja "):
        extra = w.get("obiekt") or ""
    elif i.startswith("trasa "):
        extra = "%s:%s" % (w.get("trasa"), w.get("sciezka"))
    return (rule, i, extra)


def rozjazd(cs_fails, plan, rej, tryb="cs"):
    wpisy = [w for w in uruchom_lint(plan, rej, etapy_planu(plan, tryb)) if w["poziom"] == "BŁĄD"]
    ks = {klucz_cs(f): f for f in cs_fails}
    kl = {}
    stare = []
    for w in wpisy:
        if "cs" in w:
            kl.setdefault(klucz_lint(w), w)
        else:
            stare.append(w)
    wspolne = sorted(set(ks) & set(kl))
    tylko_cs = sorted(set(ks) - set(kl))
    tylko_lint = [("%s/%s" % (kl[k]["regula"], k[0]), k[1] + (" → " + k[2] if k[2] else ""), kl[k]["opis"]) for k in sorted(set(kl) - set(ks))]
    for w in stare:  # stara reguła lintu — czy C# zgłosił coś podobnego dla tego obiektu?
        cs_rule = STARE_DO_CS.get(w["regula"])
        ob = w.get("obiekt") or ""
        if cs_rule and ob and any(f["Rule"] == cs_rule and (ob in f["Id"] or ob in f.get("Message", "")) for f in cs_fails):
            continue
        tylko_lint.append(("%s/(brak w C#)" % w["regula"], ob, w["opis"]))
    uniq = []
    for t in tylko_lint:
        if t not in uniq:
            uniq.append(t)
    return {"wspolne": [list(k) for k in wspolne],
            "tylko_cs": [[k[0], k[1], ks[k]["Message"]] for k in tylko_cs],
            "tylko_lint": [list(t) for t in uniq]}


def drukuj_rozjazd(rz, out=None):
    out = out or sys.stdout
    print("Rozjazd C# PlanLogicValidator ↔ SceneLogicLint (etapy jak w C#: start i po wszystkich zakupach)", file=out)
    print("  wspólne FAIL: %d" % len(rz["wspolne"]), file=out)
    for k in rz["wspolne"]:
        print("    = [%s] %s%s" % (k[0], k[1], " → " + k[2] if k[2] else ""), file=out)
    print("  tylko C# (lint przepuszcza — dopisać regułę albo fixture!): %d" % len(rz["tylko_cs"]), file=out)
    for k in rz["tylko_cs"]:
        print("    C# [%s] %s: %s" % (k[0], k[1], k[2]), file=out)
    print("  tylko lint (C# przepuszcza): %d" % len(rz["tylko_lint"]), file=out)
    for k in rz["tylko_lint"]:
        print("    lint [%s] %s: %s" % (k[0], k[1], k[2]), file=out)


def main(argv=None):
    ap = argparse.ArgumentParser(description="Korpus wpadek walidatorów (lint ↔ C#).")
    ap.add_argument("--fixtures", default=FIXTURES)
    ap.add_argument("--json", help="zapisz wynik jako JSON")
    ap.add_argument("--csharp-report", help="raport C# (bledy.txt / renderchek.json / LogicReport JSON) do porównania")
    ap.add_argument("--plan", help="plan, dla którego jest raport C# (wymagany z --csharp-report)")
    ap.add_argument("--rejestr", help="rejestr assetów do planu")
    ap.add_argument("--etapy", choices=["cs", "wszystkie"], default="cs", help="etapy lintu przy rozjeździe (domyślnie jak C#)")
    a = ap.parse_args(argv)
    if a.csharp_report:
        if not a.plan:
            print("--csharp-report wymaga --plan"); return 2
        try:
            plan = wczytaj(a.plan); rej = wczytaj(a.rejestr) if a.rejestr else None
            cs = wczytaj_cs(a.csharp_report)
        except Exception as e:
            print("Złe wejście: %s" % e); return 2
        rz = rozjazd(cs, plan, rej, a.etapy)
        drukuj_rozjazd(rz)
        if a.json:
            with open(a.json, "w", encoding="utf-8") as fh:
                json.dump(rz, fh, ensure_ascii=False, indent=1)
        return 1 if rz["tylko_cs"] else 0
    wyniki = korpus(a.fixtures)
    if not wyniki:
        print("Brak fixture w %s" % a.fixtures); return 2
    przep = drukuj_korpus(wyniki)
    if a.json:
        with open(a.json, "w", encoding="utf-8") as fh:
            json.dump(wyniki, fh, ensure_ascii=False, indent=1)
    return 1 if przep else 0


if __name__ == "__main__":
    sys.exit(main())
