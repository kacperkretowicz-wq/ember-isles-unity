# Raport kontroli styku cienia

Współrzędne: piksele od lewego górnego rogu, oś Y w dół.

| Asset | Werdykt | Pokrycie styku | Wyciek | ΔL* | Typowa alfa | Alfa dla progu |
|---|---:|---:|---:|---:|---:|---:|
| stragan | FAIL | 82.1% | 22.4% | 5.5 | 0.180 | 0.254 |

## stragan
- **FAIL** `CONTACT_GAP`: brak cienia pod spodem obiektu: x=35–94, spód y≈300–326 (obiekt wisi)
- **FAIL** `CONTACT_GAP`: brak cienia pod spodem obiektu: x=466–477, spód y≈322–349 (obiekt wisi)
- **FAIL** `CONTACT_POINT`: jawny punkt styku „lewa beczka” bez cienia: x=84, y=321, alfa 9/255
- **FAIL** `PIVOT_OUTSIDE_SHADOW`: pivot nie leży w cieniu: x=277, y=269, alfa 0/255
- **FAIL** `SHADOW_SPILL`: wyciek cienia 22.4% powierzchni cienia, limit FAIL 20.0%
- **FAIL** `INVISIBLE_SHADOW`: cień niewidoczny: ΔL*=5.5 przy typowej alfie 0.180; próg 8.0, potrzebna alfa ≈0.254 (do decyzji Kacpra)
- Obszary wycieku:
  - bbox x=84–314, y=348–423, 20.7% powierzchni cienia
  - bbox x=345–412, y=392–418, 1.6% powierzchni cienia

Progi: alfa sprite ≥128, alfa cienia ≥23, pas styku 6 px, dopuszczalna luka 4 px, wyciek >24 px, WARN >8%, FAIL >20%, widoczność ΔL* ≥8.
