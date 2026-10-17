"""Explicit 22:39 locked-market contract replaces the old ready-stall scale rule only for r8."""
def adapt(source):
    marker='    if dom and stragan:\n'
    assert source.count(marker)==1
    return source.replace(marker,'''    locked_market = stragan and stragan.get("stan") == "zamkniete" and stragan.get("typ") == "odblokowanie"
    if locked_market:
        signs = [o for o in wszystkie if o.get("w_rezerwacji") == stragan["id"] and o.get("rejestr") == "r8-klodka" and o.get("rysuj", True)]
        unlock = stragan.get("odblokowanie", {})
        if (stragan["w"] < 4 or stragan["w"]*stragan["h"] < 7 or not signs
                or unlock.get("etap") != "wczesny_samouczek" or unlock.get("stan_start") != "Locked"
                or stragan.get("asset") or not stragan.get("asset_po_otwarciu")):
            R.blad("targ_zamkniety", "G03: wymagany duży zamknięty plac, kłódka i wczesny samouczek; gotowy stragan zabroniony.", None, "G03")
    elif dom and stragan:
''')
