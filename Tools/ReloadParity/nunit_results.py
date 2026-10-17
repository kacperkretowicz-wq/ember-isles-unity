#!/usr/bin/env python3
"""Werdykt z pliku wyników NUnit 3 (Unity Test Framework) z jawnie liczonymi pominiętymi.

Używa tego samego parsera co runner (Tools/UnityBatch/unity_batch.summarize_nunit / tests_verdict),
więc skrypty odbioru W1/W2 i runner liczą identycznie.

  python3 Tools/ReloadParity/nunit_results.py results.xml [--strict-skipped] [--json out.json]

Domyślnie: FAIL tylko przy Failed / Inconclusive / brakującym wyniku albo 0 testów.
Skipped/Ignored → osobna liczba „pominięte”, bez FAIL (W1: 143 PASS / 0 FAIL / 2 pominięte = PASS).
--strict-skipped → pominięte też są FAIL. Kody wyjścia: 0 PASS, 1 FAIL, 2 błąd pliku.
"""
from __future__ import annotations

import argparse
import json
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

_TOOLS = Path(__file__).resolve().parents[1]
if str(_TOOLS / "UnityBatch") not in sys.path:
    sys.path.insert(0, str(_TOOLS / "UnityBatch"))
from unity_batch import summarize_nunit, tests_verdict  # noqa: E402


def evaluate(xml_path: Path, strict_skipped: bool = False) -> dict:
    s = summarize_nunit(Path(xml_path))
    ok, why = tests_verdict(s, strict_skipped=strict_skipped)
    if s["razem"] == 0:
        ok, why = False, "Zero testów — filtr/asemblery nic nie wybrały."
    root = ET.parse(xml_path).getroot()
    skipped_names = [c.get("fullname") or c.get("name") for c in root.iter("test-case")
                     if c.get("result") in ("Skipped", "Ignored")]
    return {
        "passed": s["pass"], "failed": s["fail"], "skipped": s["pominiete"], "inconclusive": s["niejednoznaczne"],
        "total": s["razem"], "strict_skipped": strict_skipped, "pass": ok, "verdict": "PASS" if ok else "FAIL",
        "reason_pl": why, "skipped_tests": skipped_names, "failures": s["faile"],
        "summary_pl": (f"{s['pass']} PASS / {s['fail']} FAIL / {s['pominiete']} pominięte"
                       + (f" / {s['niejednoznaczne']} niejednoznaczne" if s["niejednoznaczne"] else "")
                       + f" → {'PASS' if ok else 'FAIL'}" + (f" ({why})" if why else "")),
    }


def main(argv=None) -> int:
    p = argparse.ArgumentParser(description="Werdykt NUnit XML z jawnym Skipped.")
    p.add_argument("xml", type=Path)
    p.add_argument("--strict-skipped", action="store_true", help="pominięte testy traktuj jak FAIL")
    p.add_argument("--json", type=Path, help="zapisz wynik jako JSON")
    args = p.parse_args(argv)
    try:
        result = evaluate(args.xml, args.strict_skipped)
    except (OSError, ET.ParseError) as exc:
        print(f"Błąd odczytu {args.xml}: {exc}", file=sys.stderr)
        return 2
    if args.json:
        args.json.parent.mkdir(parents=True, exist_ok=True)
        args.json.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n")
    print(result["summary_pl"])
    return 0 if result["pass"] else 1


if __name__ == "__main__":
    sys.exit(main())
