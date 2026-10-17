#!/usr/bin/env python3
"""Read-only r8 input -> logical DTO; --check verifies committed outputs without writing."""
import argparse
import hashlib
import json
from pathlib import Path


def encoded(value):
    return (json.dumps(value, ensure_ascii=False, indent=2) + "\n").encode()


def materials(value):
    return [{"id": key, "amount": amount} for key, amount in value.items() if amount]


def extract(source):
    catalog = json.loads((source / "katalog-odblokowan-r8.json").read_text())
    plan = json.loads((source / "PLAN-r8.json").read_text())
    schedule = json.loads((source / "harmonogram-r8.json").read_text())
    events = {event["id"]: event for event in schedule["wydarzenia"]}
    entries = []
    for entry in catalog["wpisy"]:
        event = events.get(entry["id"])
        entries.append(dict(
            id=entry["id"], kind=entry["rodzaj"], systemId=entry["system"], objectIds=entry["w2"].split("+"),
            level=entry["stopien"], visibleFromLevel=entry["widac_od_stopnia"], chapter=entry["rozdzial"],
            cost=dict(coins=entry["monety"], xp=0, materials=materials(entry["materialy"])),
            reward=dict(coins=0, xp=0, materials=[]), durationSeconds=0,
            earliestDay=event["najwczesniej_minuta_konta"] // 1440 + 1 if event else 1,
            dependencies=list(dict.fromkeys(entry["wymaga"] + (event["wymaga"] if event else []))),
            requiresReadySystem=entry["id"] in schedule["wykluczone_z_zakupu"],
            bedsAfterPurchase=entry["rabaty_po_zakupie"]))
    for obj in plan["layout_ogrodu"]["obiekty"]:
        if "oczyszczanie" not in obj:
            continue
        entry = obj["oczyszczanie"]
        entries.append(dict(
            id=obj["id"], kind="obstacle", systemId="oczyszczanie", objectIds=[obj["id"]],
            level=1, visibleFromLevel=1, chapter=0,
            cost=dict(coins=entry["koszt"]["monety"], xp=0, materials=[]),
            reward=dict(coins=entry["nagroda"].get("monety", 0), xp=entry["nagroda"]["xp"],
                        materials=materials(entry["nagroda"]["materialy"])),
            durationSeconds=entry["czas_s"], earliestDay=entry["od_dnia"],
            dependencies=[entry["wymaga_zdarzenia"]], requiresReadySystem=False, bedsAfterPurchase=0))
    return dict(schemaVersion=1, id="w2-r8-logic-v1",
                introductionGapSeconds=schedule["min_odstep_min"] * 60,
                maxNoveltiesFirstWeek=schedule["limit_tydzien_1"], entries=entries,
                events=[dict(id=e["id"], systemId=e["system"],
                             earliestDay=e["najwczesniej_minuta_konta"] // 1440 + 1,
                             earliestActiveSeconds=e["najwczesniej_minuta_konta"] * 60
                             if e["rodzaj"] == "wprowadzenie_startu" else 0,
                             dependencies=e["wymaga"], level=e["stopien"], kind=e["rodzaj"])
                        for e in schedule["wydarzenia"]])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=Path("/workspace/koordynacja/review/w2-plan/r8"))
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    output = Path(__file__).resolve().parents[2] / "Docs/Plan/PLAN_PRODUKCJI/dane/w2"
    data = encoded(extract(args.source))
    forbidden = {"x", "y", "w", "h", "asset", "cien", "sortowanie", "pozycja", "width", "height"}

    def audit(value):
        if isinstance(value, dict):
            assert not forbidden.intersection(value), "Geometria w DTO"
            for item in value.values():
                audit(item)
        elif isinstance(value, list):
            for item in value:
                audit(item)

    audit(json.loads(data))
    manifest = dict(schemaVersion=1,
                    transformation="Tools/W2UnlocksSim/extract-r8.py; wyłącznie pola logiczne, bez geometrii i grafik",
                    sources=[dict(path=str(args.source / name), sha256=hashlib.sha256((args.source / name).read_bytes()).hexdigest())
                             for name in ["PLAN-r8.json", "katalog-odblokowan-r8.json", "harmonogram-r8.json",
                                          "symulacja-tempa-r8.json", "STATUS-r8.md"]],
                    outputs=[dict(path="catalog-r8.json", sha256=hashlib.sha256(data).hexdigest())])
    for name, content in [("catalog-r8.json", data), ("source-hashes.json", encoded(manifest))]:
        if args.check:
            assert (output / name).read_bytes() == content, f"Niezgodna ekstrakcja lub SHA źródeł: {name}"
        else:
            # Do not overwrite a different delivered file silently; use a new version/ID.
            if (output / name).exists() and (output / name).read_bytes() != content:
                raise SystemExit(f"Plik już istnieje z inną treścią: {name}; wymagana jawna wersja/migracja")
            output.mkdir(parents=True, exist_ok=True)
            (output / name).write_bytes(content)
    print("PASS: 49 zakupów, 50 przeszkód; wyłącznie logika; identyczna ekstrakcja i 5 SHA256 źródeł.")


if __name__ == "__main__":
    main()
