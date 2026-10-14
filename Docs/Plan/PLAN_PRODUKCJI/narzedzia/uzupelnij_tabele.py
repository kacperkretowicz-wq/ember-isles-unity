"""Generuje tabele i jawnie uproszczony model; nie zapisuje w projekcie Unity."""
from pathlib import Path
import csv
import json
import re

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'dane'
catalog = json.loads((DATA / 'katalog-zrodlowy.json').read_text(encoding='utf-8'))

def table(headers, rows):
    def cell(value):
        return str(value).replace('|', '\\|').replace('\n', ' ')
    return '\n'.join(['| ' + ' | '.join(headers) + ' |',
                      '| ' + ' | '.join(['---'] * len(headers)) + ' |'] +
                     ['| ' + ' | '.join(map(cell, row)) + ' |' for row in rows])

rarity = {'common': 'pospolita', 'rare': 'rzadka', 'exotic': 'egzotyczna', 'mythic': 'mityczna'}
sun = {'any': 'dowolna', 'sun': 'słońce', 'shade': 'cień', 'half': 'półcień', 'partial': 'półcień'}
seasons = catalog['seasons']
plants = list(catalog['plants'].values())
primary = []
care = []
for p in plants:
    price = f"{p['dewPrice']} R" if p.get('dewPrice', 0) else f"{p['seedPrice']} monet"
    unlock = f"M{p['reqLevel']} / {p['unlock']} zbiorów"
    if p.get('storyOnly'):
        unlock += '; fabuła'
    yield_range = '–'.join(str(x) for x in p['yield'])
    primary.append([f"{p['name']} (`{p['id']}`)", rarity.get(p['rarity'], p['rarity']),
                    price, p['growMinutes'], yield_range, p['productPrice'], unlock])
    favored = ', '.join(s['name'] for s in seasons.values() if p['id'] in s['favoredPlants']) or '—'
    care.append([p['id'], sun.get(p['sun'], p['sun']), '–'.join(map(str, p['moisture'])),
                 p['dryRate'], p['tolerance'], p['window'], p['soilReq'],
                 'G' if p['needsGreenhouse'] else 'grunt',
                 ', '.join(p['pestRisk']) or '—', p.get('climateReq') or '—', favored])

plant_text = 'Tabela A — pełne koszty, plon i warunki dostępu. „M” oznacza poziom Mądrości. Kolumna dostępu zapisuje dwa pola źródłowe; ich interpretacja należy do reguły odblokowania, nie do parsera tabeli.\n\n'
plant_text += table(['Gatunek / ID', 'Rzadkość', 'Nasiono', 'Wzrost (min)', 'Plon (szt.)', 'Cena 1 szt.', 'Dostęp'], primary)
plant_text += '\n\nTabela B — pełne parametry pielęgnacji. `dryRate`, `tolerance` i `window` pozostają surowymi wartościami kontraktu źródłowego; nie należy dopisywać im jednostki bez sprawdzenia sposobu użycia w `plants.js`. „—” oznacza brak przypisania, a nie odporność na każdą pogodę. Identyfikatory podłoży i szkodników zachowano bez tłumaczenia, aby umożliwić dokładne porównanie.\n\n'
plant_text += table(['ID', 'Ekspozycja', 'Wilgotność', 'dryRate', 'tolerance', 'window', 'Podłoże', 'Miejsce', 'Szkodniki', 'climateReq', 'Sezon'], care)

material_names = {'plank': 'deski', 'stone': 'kamienie', 'rope': 'lina'}
land_rows = []
for p in catalog['land']:
    mats = ', '.join(f"{n} × {material_names.get(k,k)}" for k,n in p.get('materials',{}).items()) or '—'
    land_rows.append([p['level'],p['name'],p['price'],p['reqWisdom'],mats,p['plots'],p['orchard']])
building_text = 'Parcele — dane zakupu. Pojemności gruntu i sadu poniżej opisują źródło JS; 1.0 stosuje limit 24 gruntowych; docelowe 40 (24 + 8 + 8) należy do rozbudowy po premierze, według D09.\n\n'
building_text += table(['Poziom', 'Nazwa', 'Monety', 'Mądrość', 'Materiały', 'Grunt w JS', 'Miejsca sadu w JS'], land_rows)
building_text += '\n\nDom — cena jest kosztem danego przejścia; poziom startowy jest bezpłatny.\n\n'
building_text += table(['Poziom', 'Nazwa', 'Monety', 'Mądrość', 'Sloty straganu', 'Prestiż'],
                       [[h['level'],h['name'],h['price'],h['reqWisdom'],h['stallSlots'],h['prestigeMul']] for h in catalog['house'].values()])
building_text += '\n\nSzklarnia — potwierdzone `GREENHOUSE_LEVELS` i `upgradeGreenhouse` ze źródłowego `greenhouse.js`. To trzy kolejne opłaty (łącznie 3770 monet), a liczby slotów są docelowe: rozbudowa dodaje tylko brakujące. Stan początkowy regulacji: 22°C, wilgotność 65, zacienienie 20; szczegółowy wpływ klimatu wymaga portu reguł.\n\n'
building_text += table(['Poziom', 'Nazwa', 'Monety', 'Mądrość', 'Sloty łącznie', 'Punkty za rozbudowę'],
                       [[g['level'],g['name'],g['price'],g['reqWisdom'],g['beds'],20*g['level']] for g in catalog['greenhouseLevels']])

levels_text = 'Pełne 100 poziomów — `reqPoints` jest progiem łącznym. Próg poziomu 100 nie jest propozycją do zgadywania ani gwarancją osiągnięcia w 90 dni.\n\n'
levels_text += table(['Poziom', 'Łączne punkty Mądrości', 'Tytuł', 'Epoka'],
                    [[x['level'],x['reqPoints'],x['title'],x['epoch']] for x in catalog['levels']])
levels_text += '\n\n' + table(['Epoka', 'Zakres', 'Nazwa'],
                              [[x['id'],'–'.join(map(str,x['levelRange'])),x['name']] for x in catalog['epochs'].values()])

def simulate(label, starts, cosmetic=False):
    # Uśredniony plon 4, brak RNG, wody, jakości, stresu i limitów sprzedaży.
    # Każda z sześciu rabat jest osobnym cyklem. Poza sesją nie wykonujemy akcji.
    coins, revenue, expenses, harvests = 120, 0, 0, 0
    ready_at = [None] * 6
    rows = []
    for day in range(1,91):
        for start in starts:
            for active_minute in range(10):
                now = (day-1)*1440 + start + active_minute
                for bed in range(6):
                    if ready_at[bed] is not None and now >= ready_at[bed]:
                        coins += 8; revenue += 8; harvests += 1; ready_at[bed] = None
                    if ready_at[bed] is None and coins >= 4:
                        coins -= 4; expenses += 4; ready_at[bed] = now+12
        if day in [1,3,7,14,30,90]:
            assert coins == 120 + revenue - expenses
            rows.append({'profile':label,'day':day,'revenue':revenue,'seed_expenses':expenses,
                         'balance':coins,'harvested_beds':harvests,'offline_income':0,
                         'cosmetic_purchase':cosmetic})
    return rows

sim = simulate('10 min, bezpłatny',[9*60]) + simulate('30 min, bezpłatny',[9*60,15*60,21*60]) + simulate('10 min, kosmetyk',[9*60],True)
for a,b in zip(sim[:6],sim[12:]):
    assert a['balance']==b['balance'] and a['harvested_beds']==b['harvested_beds']
with (DATA/'symulacja-uproszczona.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=list(sim[0]),delimiter=';');writer.writeheader();writer.writerows(sim)
(DATA/'symulacja-zalozenia.json').write_text(json.dumps({
    'kind':'uproszczony model planistyczny, nie symulacja kompletnej gry',
    'days':90,'initialCoins':120,'beds':6,'species':'radish','seedCost':4,
    'meanYield':4,'unitPrice':2,'growMinutes':12,'sessionLengthMinutes':10,
    'sessions':{'10min':['09:00'],'30min':['09:00','15:00','21:00']},
    'assumptions':['Stała pogoda i wilgotność; brak stresu','Natychmiastowa sprzedaż przy ręcznym zbiorze',
                   'Brak opłat straganu, bonusów, limitów popytu, zakupów rozbudowy i questów',
                   'Wariant płatny to kosmetyk bez wpływu na stan monet; koszt realny poza modelem',
                   'Model nie służy do określenia ceny IAP ani daty odblokowania domu'],
    'checks':['Bilans monet we wszystkich dniach raportowych','Dochód poza sesją wynosi 0',
              'Wariant kosmetyczny ma identyczny stan zasobów jak bezpłatny przy tym samym czasie']
},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
sim_text = table(['Profil', 'Dzień', 'Przychód narastająco', 'Nasiona narastająco', 'Saldo', 'Zebrane rabaty', 'Dochód offline'],
                  [[r['profile'],r['day'],r['revenue'],r['seed_expenses'],r['balance'],r['harvested_beds'],r['offline_income']] for r in sim])
sim_text += '\n\nWszystkie kwoty są monetami. Przychód i wydatek są narastające od startu. D1 ma zakup sześciu nasion; pierwsza dziesięciominutowa sesja kończy się przed dojrzeniem rzodkiewki. W modelu zbiór od razu uruchamia sprzedaż, wyłącznie podczas aktywnej sesji. W grze są to dwie jawne czynności UI. Wariant 30 min zaczyna sesje o 09:00, 15:00 i 21:00; wariant 10 min o 09:00. Wzrost między sesjami nie dodaje monet. Model celowo nie wydaje nadwyżki na rozbudowę, dlatego nie jest prognozą salda typowej graczki.\n\nOdtworzenie: `python PLAN_PRODUKCJI/narzedzia/uzupelnij_tabele.py`. Dane: [CSV](dane/symulacja-uproszczona.csv) i [założenia](dane/symulacja-zalozenia.json).'

doc = ROOT/'02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md'
text = doc.read_text(encoding='utf-8')
for name,value in [('PLANTS',plant_text),('BUILDINGS',building_text),('LEVELS',levels_text),('SIMULATION',sim_text)]:
    start,end = f'<!-- GENERATED:{name}:START -->',f'<!-- GENERATED:{name}:END -->'
    block=start+'\n'+value+'\n'+end
    placeholder=f'<!-- GENERATED:{name} -->'
    if placeholder in text:
        text=text.replace(placeholder,block)
    elif start in text and end in text:
        text=re.sub(re.escape(start)+r'.*?'+re.escape(end),lambda _:block,text,flags=re.S)
    else:
        raise ValueError(f'Brak miejsca na tabelę {name}')
doc.write_text(text,encoding='utf-8')
print(json.dumps({'plants':len(primary),'careRows':len(care),'levels':len(catalog['levels']),
                  'greenhouseLevels':len(catalog['greenhouseLevels']),'simulationRows':len(sim)},ensure_ascii=False))
