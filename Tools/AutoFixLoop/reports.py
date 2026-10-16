"""Wspólny raport AutoFixLoop. Piksele: lewy górny róg; kafelki: plan."""
import json
import math
from pathlib import Path


def write_json(path, data):
    Path(path).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def finding(source, rule, message, obj=None, tile=None, pixel=None, status="FAIL", **extra):
    return dict(zrodlo=source, regula=rule, opis=message, obiekt=obj,
                kafelek=tile, piksel=pixel, status=status, **extra)


def point(value):
    if (isinstance(value, (list, tuple)) and len(value) == 2
            and all(isinstance(v, (float, int)) and math.isfinite(v) for v in value)):
        return list(value)
    return None


def location(plan, obj, tile=None, frame=None):
    tile = point(tile)
    objects = plan.get("layout_ogrodu", {}).get("obiekty", [])
    item = next((o for o in objects if o.get("id") == obj), {})
    if tile is None:
        tile = point(item.get("stopy") or item.get("wejscie") or item.get("podejscie"))
    if tile is None and "x" in item and "y" in item:
        tile = point([item["x"], item["y"]])
    pixel = None
    if frame and tile:
        m = frame["mapping"]
        pixel = [round(m["origin"][i] + m["axisX"][i] * tile[0]
                       + m["axisY"][i] * tile[1]) for i in (0, 1)]
        pixel[1] = frame["height"] - 1 - pixel[1]
    return tile, pixel


def lint_findings(raw, plan):
    result = []
    for stage, entries in raw.items():
        for entry in entries:
            tile, pixel = location(plan, entry.get("obiekt"), entry.get("xy"))
            result.append(finding("SceneLogicLint", entry["regula"], entry["opis"],
                                  entry.get("obiekt"), tile, pixel,
                                  "FAIL" if entry["poziom"] == "BŁĄD" else "WARN",
                                  etap=int(stage), uwaga_piksel="Brak renderu: lint poprzedza Unity."))
    return result


RULES = {
    "ground": "podparcie obiektu", "support": "podparcie obiektu", "shadow": "cień kontaktowy",
    "path": "ciągłość ścieżki", "safeArea": "obszar bezpieczny UI",
    "mockup": "zgodność z makietą", "diff": "różnica obrazu",
}


def artifact(directory, name):
    base = Path(directory).resolve()
    path = (base / name).resolve()
    if not path.is_relative_to(base) or not path.is_file():
        raise ValueError("Brak artefaktu wewnątrz katalogu rundy.")
    return path


def batch_findings(batch, plan, directory):
    """Manifest świeżego batcha; brak dowodu nigdy nie oznacza PASS."""
    if batch.get("schema") != 1:
        raise ValueError("Nieobsługiwany manifest batch.")
    result = []
    frames = batch.get("frames", [])
    for frame_id in ("start", "overview"):
        frame = next((f for f in frames if f.get("id") == frame_id), None)
        if not frame:
            raise ValueError("Brak wymaganego kadru: " + frame_id)
        image = artifact(directory, frame["image"])
        if image.stat().st_size == 0:
            raise ValueError("Pusty obraz kadru: " + frame_id)
        report_path = artifact(directory, frame["renderCheck"])
        report = json.loads(report_path.read_text(encoding="utf-8"))
        entries = report.get("findings")
        if not isinstance(entries, list) or not entries or not isinstance(report.get("pass"), bool):
            raise ValueError("Niepełny raport RenderCheck.")
        for entry in entries:
            if not isinstance(entry.get("pass"), bool):
                raise ValueError("Nieprawidłowy wynik RenderCheck.")
            if not entry["pass"]:
                obj, rule = entry.get("id"), entry.get("rule", "render")
                tile, pixel = location(plan, obj, entry.get("tile"), frame=frame)
                result.append(finding("RenderCheck", rule, entry.get("message") or "Nie spełniono kontroli: " + RULES.get(rule, rule),
                                      obj, tile, point(entry.get("pixel")) or pixel,
                                      kadr=frame_id, wartosc=entry.get("value"),
                                      lokalizacja=entry.get("location", "kotwica obiektu; nie dokładny piksel usterki")))
        if report["pass"] != all(e["pass"] for e in entries):
            raise ValueError("Sprzeczny wynik RenderCheck.")
    checks = batch.get("checks", [])
    for tool in ("ShadowContact", "DepthRule", "ZoomSheet"):
        entries = [c for c in checks if c.get("tool") == tool]
        if not entries:
            raise ValueError("Brak kontroli: " + tool)
        for check in entries:
            if check.get("status") not in ("PASS", "FAIL", "WARN"):
                raise ValueError("Nieprawidłowy status kontroli: " + tool)
            if check.get("report"):
                artifact(directory, check["report"])
            if check["status"] in ("FAIL", "WARN"):
                frame = next((f for f in frames if f.get("id") == check.get("frame")), None)
                tile, pixel = location(plan, check.get("object"), check.get("tile"), frame)
                result.append(finding(tool, check.get("rule", "kontrola_obrazu"),
                                      check.get("message", "Kontrola obrazu niezaliczona."),
                                      check.get("object"), tile, point(check.get("pixel")) or pixel,
                                      status=check["status"], kadr=check.get("frame"),
                                      lokalizacja=check.get("location", "kotwica obiektu lub pomiar kontroli")))
            elif not check.get("report"):
                raise ValueError("PASS bez raportu: " + tool)
    return result


def markdown(round_number, findings):
    fails = [f for f in findings if f["status"] == "FAIL"]
    lines = [f"# AutoFixLoop — runda {round_number}", "", f"FAIL: {len(fails)}", ""]
    for i, f in enumerate(fails[:15], 1):
        tile, pixel = f["kafelek"], f["piksel"]
        t = f"({tile[0]:g}, {tile[1]:g})" if tile else "brak danych"
        p = f"x={pixel[0]:g} y={pixel[1]:g}" if pixel else "brak renderu lub lokalizacji"
        text = " ".join(str(f["opis"]).split())
        note = f" ({f['lokalizacja']})" if f.get("lokalizacja") else ""
        frame = f"; kadr {f['kadr']}" if f.get("kadr") else ""
        lines.append(f"{i}. **{f['regula']}** — {f.get('obiekt') or 'scena'}: {text}; kafelek {t}; piksel {p}{frame}{note}.")
    if len(fails) > 15:
        lines += ["", f"Pozostałe {len(fails) - 15} błędów są w bledy.json."]
    if not fails:
        lines.append("0 FAIL — kadry wymagają oceny właściciela i recenzentów.")
    return "\n".join(lines) + "\n"
