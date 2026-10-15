"""Sprawdza dokumenty, dane i integralność źródeł; nie uruchamia ani nie zmienia gry."""
from pathlib import Path
from datetime import datetime
import csv
import hashlib
import json
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT.parent
DATA = ROOT / 'dane'
REPORT = ROOT / 'WALIDACJA.md'
results = []

def check(label, condition, detail=''):
    results.append({'check':label,'pass':bool(condition),'detail':str(detail)})

import os

def P(p):
    """Ścieżka niezależna od systemu: akceptuje separatory Windows i POSIX."""
    return Path(str(p).replace(chr(92),'/'))

def local_root(windows_path, env_name):
    """Pozwala wskazać kopię katalogu zmienną środowiskową (np. na Linuksie)."""
    override=os.environ.get(env_name)
    return P(override) if override else P(windows_path)

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def rows(name):
    with (DATA/name).open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f,delimiter=';'))

required = ['01_DECYZJE_I_AKTUALIZACJE.md','02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md',
            '03_PLAN_WYKONAWCZY.md','04_INSTRUKCJE_DLA_AGENTOW.md',
            '05_ASSETY_I_IMPORT.md','06_QA_I_ODBIOR.md','07_KONTEKST_UNITY.md',
            '08_ZRODLA_I_WERYFIKACJA.md','STATE.md']
check('Wszystkie wymagane dokumenty',all((ROOT/n).is_file() for n in required)
      and (BASE/'00_ZACZNIJ_TUTAJ.md').is_file() and (BASE/'AGENTS.md').is_file(),
      '8 dokumentów tematycznych, STATE, indeks i instrukcje folderu')
texts = {name:(ROOT/name).read_text(encoding='utf-8') for name in required}
bible=texts['02_BIBLIA_GRY_I_PLAN_PRODUKCJI.md']
tasks=texts['03_PLAN_WYKONAWCZY.md']
decisions=texts['01_DECYZJE_I_AKTUALIZACJE.md']
chapters=re.findall(r'^## (\d+)\. (.+)$',bible,re.M)
check('Rozdziały 1–30 bez luk', [int(n) for n,_ in chapters]==list(range(1,31)),len(chapters))
toc=bible.split('## Spis treści',1)[1].split('## 1.',1)[0]
check('Spis treści zgodny z rozdziałami',re.findall(r'^(\d+)\. (.+)$',toc,re.M)==chapters)
check('Zakończenie dokumentu',bible.rstrip().endswith('**KONIEC DOKUMENTU**'))
check('Brak niewypełnionych pól generacji',not re.search(r'<!-- GENERATED:[A-Z]+ -->',bible))
check('26 wymaganych propozycji w odpowiednich rozdziałach',all(
    all(f'**P{n:02}{letter} [PROPOZYCJA ASTRY]' in
        re.search(rf'^## {n}\. .*?(?=^## \d+\.|\Z)',bible,re.M|re.S).group(0)
        for letter in 'AB') for n in [2,3,4,5,6,7,8,9,12,13,14,20,21]))
check('28 decyzji, 10 otwartych rozstrzygnięć i Aktualizacja 14.10',all(f'| D{i:02} |' in decisions for i in range(1,29))
      and all(f'| O{i:02} |' in decisions for i in range(1,11)) and '## Aktualizacja 14.10' in decisions)

sections=re.findall(r'^### (T\d{2}) — (.*?)(?=^### T\d{2} — |\Z)',tasks,re.M|re.S)
check('54 karty T00–T53 bez luk i duplikatów',sorted(t for t,_ in sections)==[f'T{i:02}' for i in range(0,54)])
missing_fields=[]
graph={}
for task,body in sections:
    for field in ['**Autor:**','**Koszt:**','**Pliki:**','**Wykonaj:**','**Odbiór:**']:
        if field not in body: missing_fields.append(task+':'+field)
    author_line=next((line for line in body.splitlines() if '**Autor:**' in line),'')
    if not any(x in author_line for x in ['średnia','wysoka','maksymalna']):
        missing_fields.append(task+':moc')
    if '**Zakres:**' not in body:
        missing_fields.append(task+':zakres wydania')
    dep=re.search(r'\*\*Zależnoś(?:ci|ć):\*\*(.*?)\*\*Koszt:',body,re.S)
    if not dep:
        missing_fields.append(task+':zależności');graph[task]=[];continue
    value=dep.group(1)
    deps=set(re.findall(r'T\d{2}',value))
    for a,b in re.findall(r'T(\d{2})[–-]T?(\d{2})',value):
        deps.update(f'T{i:02}' for i in range(int(a),int(b)+1))
    graph[task]=sorted(deps)
check('Każda karta ma autora, moc, pliki, kroki, odbiór i zależności',not missing_fields,', '.join(missing_fields))
unknown=[f'{t}->{d}' for t,deps in graph.items() for d in deps if d not in graph]
check('Wszystkie zależności wskazują istniejące karty',not unknown,', '.join(unknown))
visiting=set();visited=set();order=[];cycles=[]
def visit(task,chain):
    if task in visiting:
        cycles.append(' → '.join(chain+[task]));return
    if task in visited or task not in graph:return
    visiting.add(task)
    for dep in graph[task]:visit(dep,chain+[task])
    visiting.remove(task);visited.add(task);order.append(task)
for task in graph:visit(task,[])
check('Zależności nie tworzą cykli',not cycles,', '.join(cycles))
release_deps=set()
def release_visit(task):
    for dep in graph.get(task,[]):
        if dep not in release_deps:
            release_deps.add(dep);release_visit(dep)
release_visit('T42')
check('MVP nie jest blokowane kartami po premierze',not (release_deps & {'T29','T33','T38','T44','T46','T47','T48'}))
check('Pasieka wymaga playtestu T40','T40' in graph.get('T29',[]))
(DATA/'zaleznosci-zadan.json').write_text(json.dumps({'dependencies':graph,'oneValidOrder':order,
    'note':'Kolejność technicznie dopuszczalna. Blokady plików, fazy i decyzje Oxx nadal obowiązują.'},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

catalog=json.loads((DATA/'katalog-zrodlowy.json').read_text(encoding='utf-8'))
plants=list(catalog['plants'].values());levels=catalog['levels']
check('Pełny eksport 66 gatunków',len(plants)==66 and len({p['id'] for p in plants})==66)
check('Gatunki obecne w obu tabelach biblii',all(f"(`{p['id']}`)" in bible and f"| {p['id']} |" in bible for p in plants))
check('100 kolejnych poziomów z rosnącymi progami',[l['level'] for l in levels]==list(range(1,101))
      and all(levels[i]['reqPoints']<levels[i+1]['reqPoints'] for i in range(99)))
check('Wszystkie poziomy i tytuły obecne w biblii',all(f"| {l['level']} | {l['reqPoints']} | {l['title']} | {l['epoch']} |" in bible for l in levels))
check('4 parcele, 4 poziomy domu i 3 szklarni',len(catalog['land'])==4 and len(catalog['house'])==4
      and [g['price'] for g in catalog['greenhouseLevels']]==[420,950,2400])
check('6 minigier i 10 kanonicznych placementów',len(catalog['minigames'])==6
      and len(catalog['adsConfig']['placements'])==10
      and all(f'`{x}`' in bible for x in catalog['minigames'])
      and all(f'`{x}`' in bible for x in catalog['adsConfig']['placements']))
drift=json.loads((DATA/'porownanie-katalogow.json').read_text(encoding='utf-8'))
check('Odczytane ID i pięć pól JS / Unity bez różnic',drift['sourcePlantCount']==drift['unityRulesCount']==66
      and not drift['onlySource'] and not drift['onlyUnity'] and not drift['changed'],
      'Porównanie danych, nie test wykonania reguł C#')
counts={name:len(rows(name)) for name in ['rosliny.csv','madrosc-1-100.csv','unity-png.csv',
        'kandydaci-do-importu.csv','materialy-wejsciowe.csv','symulacja-uproszczona.csv','pokrycie-wymagan.csv']}
expected={'rosliny.csv':66,'madrosc-1-100.csv':100,'unity-png.csv':524,'kandydaci-do-importu.csv':1316,
          'materialy-wejsciowe.csv':15,'symulacja-uproszczona.csv':18,'pokrycie-wymagan.csv':90}
check('Liczba wierszy siedmiu rejestrów CSV',counts==expected,json.dumps(counts,ensure_ascii=False))
sim=rows('symulacja-uproszczona.csv')
check('Bilans uproszczonej symulacji',all(int(r['balance'])==120+int(r['revenue'])-int(r['seed_expenses']) and int(r['offline_income'])==0 for r in sim))
check('Równe zasoby dla kosmetyku przy tym samym czasie',all(a['balance']==b['balance'] and a['harvested_beds']==b['harvested_beds'] for a,b in zip(sim[:6],sim[12:])))
coverage=rows('pokrycie-wymagan.csv')
check('Macierz wymagań wskazuje istniejące dokumenty i karty',all((ROOT/r['document']).is_file()
      and all(t in graph for t in re.findall(r'T\d{2}',r['tasks'])) and r['planning_evidence'] for r in coverage),
      '90 przypisań; pokrycie semantyczne oceniono przy redakcji, nie automatycznie z samego CSV')
budget=rows('budzet-unity-ai.csv')
check('Pełny budżet 1000 = 3 zużyte + 997 pozostałe',sum(int(r['credits']) for r in budget)==1000
      and int(budget[0]['credits'])==3 and sum(int(r['credits']) for r in budget[1:])==997
      and int(next(r for r in budget if r['id']=='A12')['credits'])==197)
check('Usunięta produkcja wycofanej postaci', 'Rig dziewczynki można zachować' not in bible
      and 'Ewentualna przyszła mieszkanka' not in decisions
      and 'Usunięta całkowicie z obsady' in decisions)
check('Cały Inbox i pominięte rodziny opisane',all(x in texts['05_ASSETY_I_IMPORT.md']
      for x in ['Assets/ImportedEmber/Inbox','a2-04','a5-02ar2','w7-cr-','art-composition','art-scale','house-l2-default','.tint','PR #714']))
check('T45 przeniesione do F2',tasks.index('## F2')<tasks.index('### T45')<tasks.index('## F3'))
check('Wersja 1.0, produkty, role i Canvas mają instrukcje',all(x in bible for x in ['22 gatunki','24 gruntowe','4–6 miesięcy','Karnet sezonowy','Klub Ogrodniczki','5/15/40','Codex 1','Grok Build (zapas: Cursor)','Gemini 4 Argon Canvas'])
      and 'maksymalnie 2 powiadomienia' in tasks)

input_changed=[r['path'] for r in rows('materialy-wejsciowe.csv')
               if not (BASE/P(r['path'])).is_file() or sha(BASE/P(r['path']))!=r['sha256']]
check('15 oryginalnych wejść zachowało SHA256',not input_changed,', '.join(input_changed))
state=json.loads((DATA/'stan-odczytu-aktualizacja-14-10.json').read_text(encoding='utf-8'))
unity=local_root(state['unityRoot'],'OGRODEK_UNITY_ROOT')
unity_changed=[p for p,h in state['sourceHashes'].items() if not (unity/P(p)).is_file() or sha(unity/P(p))!=h]
check('8 kontrolowanych plików Unity zachowało SHA256',not unity_changed,', '.join(unity_changed)
      or 'Scena, instrukcje, NativeGarden, SaveRepository, manifest i ustawienia; nie jest to pełny audyt wszystkich plików Unity')
source=local_root(catalog['sourceDirectory'],'OGRODEK_SOURCE_DIR')
source_changed=[p for p,h in catalog['sourceHashes'].items() if not (source/P(p)).is_file() or sha(source/P(p))!=h]
check('Źródła wyeksportowanych danych zachowały SHA256',not source_changed,', '.join(source_changed)
      or f"{len(catalog['sourceHashes'])} modułów JS")
input_images=[P(r['path']).name for r in rows('materialy-wejsciowe.csv') if P(r['path']).suffix.lower() in ['.png','.jpg','.jfif']]
check('Wszystkie 10 obrazów ma wpis w instrukcji assetów',len(input_images)==10
      and all(n in texts['05_ASSETY_I_IMPORT.md'] for n in input_images))

docs=[BASE/'00_ZACZNIJ_TUTAJ.md',BASE/'AGENTS.md']+[ROOT/n for n in required]
broken=[];link_count=0;bad_tables=[]
for doc in docs:
    content=doc.read_text(encoding='utf-8')
    for target in re.findall(r'\[[^\]]+\]\(([^)]+)\)',content):
        target=target.strip('<>').split('#',1)[0]
        if not target or re.match(r'^[a-zA-Z]+://',target):continue
        link_count+=1
        full=(doc.parent/target).resolve()
        if full!=REPORT.resolve() and not full.exists():broken.append(f'{doc.name}: {target}')
    width=None
    in_code=False
    for number,line in enumerate(content.splitlines(),1):
        if line.startswith('```'):in_code=not in_code
        if in_code:continue
        if line.startswith('|') and line.endswith('|'):
            cells=len(re.split(r'(?<!\\)\|',line))-2
            if width is None:width=cells
            elif cells!=width:bad_tables.append(f'{doc.name}:{number} ({cells}/{width})')
        else:width=None
check('Wewnętrzne odnośniki prowadzą do plików',not broken,f'{link_count} odnośników; '+', '.join(broken))
check('Liczba kolumn tabel Markdown jest spójna',not bad_tables,', '.join(bad_tables))
bad_unicode=[]
for doc in docs+[p for p in DATA.iterdir() if p.suffix in ['.json','.csv']]:
    content=doc.read_text(encoding='utf-8-sig')
    if '\ufffd' in content or '\x00' in content:bad_unicode.append(doc.name)
check('Pliki UTF-8 bez utraconych znaków U+FFFD/NUL',not bad_unicode,', '.join(bad_unicode))

failed=[r for r in results if not r['pass']]
status='PASS' if not failed else 'WYMAGA POPRAWY'
when=datetime.now().astimezone().isoformat(timespec='seconds')
lines=['# Walidacja pakietu planowania','',f'Wynik: **{status}**. Odczyt: {when}.',
       '',f"{len(results)-len(failed)}/{len(results)} kontroli technicznych dokumentacji zakończonych poprawnie.",
       '', 'Zakres: dokumenty i tabele w tym folderze. Nie uruchomiono gry, testów Unity ani buildów. Wynik nie potwierdza gotowości gry, jakości animacji na telefonie, licencji wszystkich zasobów ani działania usług.',
       '', '| Kontrola | Wynik | Szczegóły |','|---|---|---|']
for result in results:
    detail=result['detail'].replace('|','/').replace('\n',' ')
    lines.append(f"| {result['check']} | {'PASS' if result['pass'] else 'BŁĄD'} | {detail or 'Zgodne'} |")
lines += ['', '## Odbiór redakcyjny i granice dowodu', '',
          '- Porównano końcowe dopiski z pierwotnymi wymaganiami. Plan usuwa sterowanie awatarem, zachowuje istniejące dobre zasoby i kieruje pracę na animacje, logikę oraz dotyk.',
          '- Aktualizacja 14.10 obejmuje osiem punktów właściciela i nową koncepcję. Zachowano rozdziały 1–30 i stare ID zadań, dopisano T49–T51, T45 przeniesiono do F2. Macierz 90 wymagań wskazuje dokument, rozdział i przyszłe zadanie.',
          '- Spis wejściowy D urywa się przy rozdziale 4; rekonstrukcja 5–30 i kontroli E7 jest jawna. Liczby 66 gatunków, 100 poziomów i 524 PNG pochodzą z aktualnego odczytu, nie ze starszego opisu.',
          '- Model ekonomii jest uproszczony i odtwarzalny. Pełny balans, nowe testy JS/C#, prawdziwy telefon, animacje A/B, IAP, chmura i licencje pozostają zadaniami implementacji.',
          '- Hash wejść dowodzi zachowania 15 dostarczonych plików, w tym dopisanej koncepcji. Stare 14 hashy zachowano. Hash ośmiu plików Unity jest nowym punktem odniesienia na czas tej edycji; nie jest kontrolą normalnego profilu ani całego dysku.',
          '', '## Odtworzenie', '',
          '```powershell','node PLAN_PRODUKCJI/narzedzia/eksport_danych.mjs',
          'python PLAN_PRODUKCJI/narzedzia/uzupelnij_tabele.py',
          'python PLAN_PRODUKCJI/narzedzia/waliduj_plan.py','```','',
          'Skrypty zapisują tylko pliki planu. Nie uruchamiaj ponownie inwentaryzacji jako sposobu ukrycia różnic źródłowych: `stan-odczytu.json` i hashe wejść są punktem odniesienia z tej sesji.',
          '', '## Pliki dokumentacji', '', '| Plik | Bajty | SHA256 |','|---|---:|---|']
for doc in docs:
    lines.append(f'| {doc.relative_to(BASE).as_posix()} | {doc.stat().st_size} | `{sha(doc)}` |')
REPORT.write_text('\n'.join(lines)+'\n',encoding='utf-8')
(DATA/'wynik-walidacji.json').write_text(json.dumps({'status':status,'checkedAt':when,'checks':results,
    'scope':'dokumentacja; bez testów runtime gry'},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'status':status,'passed':len(results)-len(failed),'total':len(results),
                  'failed':failed,'report':str(REPORT)},ensure_ascii=False))
sys.exit(1 if failed else 0)
