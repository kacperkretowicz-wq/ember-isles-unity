"""Port the 16.10 roadside rule, including the explicit W1-r7 west decision to pinned PR #49 lint.

The original module and the complete patch are retained by lint-w1-r4.py.
Collision, path connectivity, access and purchase checks are untouched.
"""


def adapt(source):
    start = source.index('    # ---- Stragan (C#:')
    end = source.index('    # ---- L3 podstawy nachodzą', start)
    return source[:start] + '''    # ---- Stragan: decyzje 16.10, r7 zachód/NW; odpowiednik C# Stall ----
    stall = next((b for b in bodies if b.o["nazwa"].startswith("Stragan")), None)
    house = next((b for b in bodies if b.o["id"] == "G01"), None)
    if stall and house:
        house_width = reg.house_w
        gx = max(0, max(house.x0-stall.x1, stall.x0-house.x1))
        gy = max(0, max(house.y0-stall.y1, stall.y0-house.y1))
        if max(gx, gy) < .5 or U(stall.cx, stall.cy, house.cx, house.cy) > 1.4*house_width:
            fail("stragan_odstep", "Stragan", "G03 przy domu", "Za blisko domu lub poza pętlą 1,4 szerokości domu.", (stall.cx, stall.cy), stall.o["id"])
        west = plan["layout_ogrodu"].get("stragan_strona") == "zachod"
        axis = abs((stall.cx-stall.cy)-(house.cx-house.cy))*reg.tw/2
        front = stall.x0 < house.x1 and stall.x1 > house.x0 and stall.y0 >= house.y1 and (not west or axis < house_width/2)
        if front or axis < house_width/2:
            fail("stragan_os", "Stragan", "G03 poza osia domu", "Stragan na froncie lub osi domu.", (stall.cx, stall.cy), stall.o["id"])
        boundary = next((o for o in objs if o["typ"] == "granica"), None)
        edge = min(stall.x0-boundary["x"], stall.y0-boundary["y"], boundary["x"]+boundary["w"]-stall.x1, boundary["y"]+boundary["h"]-stall.y1) if boundary else float("inf")
        if not (edge >= 0 and stall.cx-stall.cy < house.cx-house.cy if west else 0 <= edge <= 4):
            fail("stragan_skraj", "Stragan", "G03 skraj farmy", "Brak miejsca przy skraju farmy (0–4 kratki).", (stall.cx, stall.cy), stall.o["id"])
        reservation = stall.o["raw"].get("rezerwacja_W4", {})
        footprint = reservation.get("footprint", [])
        if not (len(footprint) == 2 and abs(footprint[0]-(stall.x1-stall.x0)) < 1e-6 and abs(footprint[1]-(stall.y1-stall.y0)) < 1e-6 and reservation.get("front") == "+y"):
            fail("stragan_rezerwacja", "Stragan", "G03 rezerwacja W4", "Brak zgodnej rezerwacji podstawy W4 i frontu +y.", (stall.cx, stall.cy), stall.o["id"])
        cl = stall.o["raw"].get("klient")
        if not (isinstance(cl, list) and len(cl) == 2):
            fail("stragan_klient", "Stragan", "G03 klient", "Brak punktu klienta.", obiekt=stall.o["id"])
        else:
            if cl[1] < stall.y1-.05 or u_paths(*cl) > REACH_U:
                fail("stragan_klient", "Stragan", "G03 klient", "Klient poza frontem lub ścieżką.", cl, stall.o["id"])
            road, approach = reservation.get("droga"), reservation.get("dojscie")
            roads = [r for r in ribbons if road and r["s"]["id"].startswith(road+"/")]
            road_distance = min((u_rect(*cl, r["x0"], r["y0"], r["x1"], r["y1"]) for r in roads), default=float("inf"))
            approach_exists = any(approach and r["s"]["id"].startswith(approach+"/") and u_rect(*cl, r["x0"], r["y0"], r["x1"], r["y1"]) <= REACH_U for r in ribbons)
            gate = next((o for o in objs if o["id"] == ("G12" if west else "G11") and o["typ"] == "brama"), None)
            customer_side = reservation.get("brama_klientow") == ("NW" if west else "NE") and gate and U(stall.cx, stall.cy, *gate["feet"]) <= (1.4 if west else 1)*house_width and (not west or road == "P01" and stall.cx-stall.cy < house.cx-house.cy)
            if road_distance > house_width/4 or not approach_exists or not customer_side:
                fail("stragan_przy_drodze", "Stragan", "G03 widoczny z drogi", "Brak krótkiego dojścia od drogi i właściwej bramy klientów (W1-r7: NW/zachód).", (stall.cx, stall.cy), stall.o["id"])

''' + source[end:]
