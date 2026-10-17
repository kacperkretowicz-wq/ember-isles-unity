"""Kontrakt straganu z ustaleń Kacpra — wspólny dla SceneLogicLint i portu reguł C# (zgodnosc_cs).

Po co: do 17.10 lint na main miał zaszyte „stragan przy domu, ≤3 kratki, przy drodze P01”, a Kacper
16.10 zdecydował odwrotnie (13:14: NIE przed domem / nie na osi domu; 21:46: z dala od domu, sprzedaje
wszystkim; 22:39: duży zamknięty plac targowy z kłódką od startu, odblokowanie we wczesnym samouczku).
W1 łatał kopię lintu w locie (market-lint.py, roadside-lint.py), W2 trzymał własną kopię z
identyfikatorami rundy (P7-zachod-laka, G-SW). Tu reguły czytają te same dane z planu:

  layout_ogrodu.stragan_strona            "zachod" | "wschod" (opcjonalnie)
  <stragan>.rezerwacja_W4                 footprint [w,h], front "+y", droga, dojscie, brama_klientow
  plan|layout_ogrodu.kontrakt_straganu    {min_odl_D, max_odl_D, max_odl_bramy_D} (opcjonalnie, D = szer. domu)
  plac zamknięty (W1-r8+)                 typ "odblokowanie", stan "zamkniete", odblokowanie{etap, stan_start},
                                          asset_po_otwarciu, tabliczka/kłódka z w_rezerwacji = id placu

Plan bez żadnego z tych pól = stary kontrakt (przy domu) — liczony jak dawniej, z OSTRZEŻENIEM
„stragan_ustalenia”, żeby nikt nie wziął jego 0 FAIL za zgodność z decyzjami Kacpra.
"""

DECYZJE = "decyzje Kacpra 16.10 (13:14 nie przed domem, 21:46 z dala od domu, 22:39 duży zamknięty plac)"


def targ_zamkniety(raw):
    return bool(raw) and raw.get("typ") == "odblokowanie" and raw.get("stan") == "zamkniete"


def nowy_kontrakt(plan, raw):
    """True, gdy plan opisuje stragan według ustaleń z 16.10 (a nie stary „przy domu”)."""
    if not raw:
        return False
    L = plan.get("layout_ogrodu", {})
    res = raw.get("rezerwacja_W4") or {}
    return bool(L.get("stragan_strona") or targ_zamkniety(raw) or res.get("droga") or parametry(plan))


def parametry(plan):
    L = plan.get("layout_ogrodu", {})
    k = plan.get("kontrakt_straganu") or L.get("kontrakt_straganu") or {}
    return {key: k[key] for key in ("min_odl_D", "max_odl_D", "max_odl_bramy_D") if k.get(key) is not None}


def znajdz_brame(obiekty, wartosc, klucz_id="id", klucz_nazwa="nazwa"):
    """brama_klientow może być id bramy („G-SW”) albo kierunkiem z nazwy („NW” → „Brama NW”)."""
    if not wartosc:
        return None
    bramy = [o for o in obiekty if o.get("typ") == "brama"]
    for o in bramy:
        if o.get(klucz_id) == wartosc:
            return o
    for o in bramy:
        nazwa = (o.get(klucz_nazwa) or "").strip()
        if nazwa.split()[-1:] == [wartosc]:
            return o
    return None


def tabliczki_placu(obiekty, plac_id, widoczny):
    out = []
    for o in obiekty:
        if o.get("w_rezerwacji") != plac_id or not widoczny(o):
            continue
        tekst = " ".join(str(o.get(k, "")) for k in ("rejestr", "nazwa", "asset", "typ")).lower()
        if "klodk" in tekst or "kłódk" in tekst or "tabliczk" in tekst or "znak" in tekst:
            out.append(o)
    return out


def bledy_placu(raw, tabliczki):
    """Lista opisów braków dużego zamkniętego placu targowego (pusta = OK)."""
    braki = []
    if raw.get("w", 0) < 4 or raw.get("w", 0) * raw.get("h", 0) < 7:
        braki.append("plac %gx%g za mały (min. szerokość 4 i pole 7 kratek)" % (raw.get("w", 0), raw.get("h", 0)))
    if not tabliczki:
        braki.append("brak tabliczki/kłódki z w_rezerwacji = %s" % raw.get("id"))
    od = raw.get("odblokowanie") or {}
    if od.get("etap") != "wczesny_samouczek":
        braki.append("odblokowanie.etap = %r (ma być 'wczesny_samouczek')" % od.get("etap"))
    if od.get("stan_start") != "Locked":
        braki.append("odblokowanie.stan_start = %r (ma być 'Locked')" % od.get("stan_start"))
    if raw.get("asset"):
        braki.append("gotowy asset straganu na zamkniętym placu (%s) — ma być dopiero po otwarciu" % raw.get("asset"))
    if not raw.get("asset_po_otwarciu"):
        braki.append("brak asset_po_otwarciu")
    return braki
