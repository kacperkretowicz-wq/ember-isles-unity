#!/usr/bin/env python3
"""Run PR #49 SceneLogicLint against ten W1 lifecycle states (r4–r7).

The old tool predates do_zakupu. Export each state by omitting only decorations that
ScenePlan.Parse no longer draws, then lint with the original purchase number.
Both snapshots and pinned originals are retained. The explicit reservation contract is
ported into its L3 pair check; paths, feet, other objects and all thresholds stay checked.
"""
import copy
import argparse
import difflib
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess
import sys

ROOT=Path(__file__).resolve().parents[2]
REV='a0ecd2c490499d77fcc983238d3acdec6623c4ee'

def main():
 cli=argparse.ArgumentParser()
 cli.add_argument('out');cli.add_argument('--plan',default='Tools/SceneLoop/Composition/w1-r4.plan.json')
 cli.add_argument('--registry',default='Tools/SceneLoop/Composition/w1-r4.registry.json')
 cli.add_argument('--roadside',action='store_true',help='Port the 16.10 13:14 roadside rule, retaining original and diff')
 args=cli.parse_args()
 out=Path(args.out).resolve();sources=out/'SceneLogicLint-source';snapshots=out/'lint-states'
 sources.mkdir(parents=True,exist_ok=True);snapshots.mkdir(exist_ok=True)
 manifest={}
 for name in ['scene_logic_lint.py','zgodnosc_cs.py']:
  path='Tools/SceneLogicLint/'+name
  data=subprocess.check_output(['git','show',REV+':'+path],cwd=ROOT)
  (sources/name).write_bytes(data)
  manifest[path]={'commit':REV,'sha256':hashlib.sha256(data).hexdigest()}
 # r8's locked market has its own size/sign/tutorial contract, retaining ready-stall checks.
 plan_input=json.loads((ROOT/args.plan).read_text())
 if 'zmiany_W1_r8' in plan_input:
  adapter=ROOT/'Tools/SceneLoop/market-lint.py'
  spec=importlib.util.spec_from_file_location('market_lint',adapter)
  market=importlib.util.module_from_spec(spec);spec.loader.exec_module(market)
  target_market=sources/'scene_logic_lint.py';before=target_market.read_text()
  target_market.with_suffix('.original.py').write_text(before)
  after=market.adapt(before);target_market.write_text(after)
  (out/'SceneLogicLint-market.patch').write_text(''.join(difflib.unified_diff(before.splitlines(True),after.splitlines(True))))
  manifest['market_adapter']={'path':str(adapter.relative_to(ROOT)),'sha256':hashlib.sha256(adapter.read_bytes()).hexdigest(),'adapted_sha256':hashlib.sha256(after.encode()).hexdigest(),'decision':'Kacper 22:39: large locked market replaces ready stall only in W1-r8'}
 # A closed spot is reserved ground, not a standing sprite. Only its explicitly named,
 # fully contained temporary decoration is allowed to share it (same rule as C#).
 target=sources/'zgodnosc_cs.py';original=target.read_text()
 marker='            a, b = solid[i], solid[j]\n'
 assert original.count(marker)==1
 predicate='''    def reserved(child, parent):
        return (child.o["typ"] == "dekoracja" and child.o["raw"].get("w_rezerwacji") == parent.o["id"]
                and parent.o["raw"].get("stan") == "zamkniete" and parent.o["typ"] in ("odblokowanie", "obrys")
                and child.x0 >= parent.x0 - 1e-6 and child.y0 >= parent.y0 - 1e-6
                and child.x1 <= parent.x1 + 1e-6 and child.y1 <= parent.y1 + 1e-6)
    for child in bodies:
        name = child.o["raw"].get("w_rezerwacji")
        if name is None:
            continue
        parent = next((b for b in bodies if b.o["id"] == name), None)
        if parent is None or not reserved(child, parent):
            fail("rezerwacja_dekoracji", "L3", child.o["id"] + " rezerwacja", "Ozdoba poza swoim zamkniętym miejscem.", (child.cx, child.cy), child.o["id"])
'''
 skip='''            if reserved(a, b) or reserved(b, a):
                continue
'''
 body_marker='    blocking = [b for b in bodies if b.blocks]\n'
 assert original.count(body_marker)==1
 patched=original.replace(marker,marker+skip).replace(body_marker,predicate+body_marker)
 if args.roadside:
  adapter=ROOT/'Tools/SceneLoop/roadside-lint.py'
  spec=importlib.util.spec_from_file_location('roadside_lint',adapter)
  roadside=importlib.util.module_from_spec(spec);spec.loader.exec_module(roadside)
  patched=roadside.adapt(patched)
  manifest['roadside_adapter']={'path':str(adapter.relative_to(ROOT)),'sha256':hashlib.sha256(adapter.read_bytes()).hexdigest(),'source':'Decyzje 16.10: droga klientów; W1-r7 jawnie zachód/NW; zgodność z C# Stall'}
 target.with_suffix('.original.py').write_text(original);target.write_text(patched)
 (out/'SceneLogicLint-reservations.patch').write_text(''.join(difflib.unified_diff(original.splitlines(True),patched.splitlines(True),fromfile='PR49/zgodnosc_cs.py',tofile=('W1r5' if args.roadside else 'W1r4')+'/zgodnosc_cs.py')))
 manifest['Tools/SceneLogicLint/zgodnosc_cs.py']['adapted_sha256']=hashlib.sha256(patched.encode()).hexdigest()
 manifest['Tools/SceneLogicLint/zgodnosc_cs.py']['adaptation']='L3: contained temporary decoration inside its named closed reservation; all other overlap checks unchanged'+('; Stragan: roadside rule with explicit r7 west/NW branch, same as C#' if args.roadside else '')
 (out/'lint-tool-sources.json').write_text(json.dumps(manifest,indent=2)+'\n')
 sys.path.insert(0,str(sources))
 spec=importlib.util.spec_from_file_location('scene_logic_lint',sources/'scene_logic_lint.py')
 lint=importlib.util.module_from_spec(spec);spec.loader.exec_module(lint)
 plan=json.loads((ROOT/args.plan).read_text())
 registry=json.loads((ROOT/args.registry).read_text())
 result={};failed=0
 for stage in range(10):
  state=copy.deepcopy(plan)
  state['layout_ogrodu']['obiekty']=[o for o in state['layout_ogrodu']['obiekty'] if stage<o.get('do_zakupu',100)]
  (snapshots/f'stage-{stage}.plan.json').write_text(json.dumps(state,ensure_ascii=False,indent=2)+'\n')
  report=lint.lint(state,registry,stage)
  lint.drukuj(report,stage)
  result[str(stage)]=report.wpisy
  failed+=len(report.bledy)
 (out/'SceneLogicLint-all.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n')
 print(f'RAZEM: 10 etapów, {failed} FAIL')
 regressions=[]
 for key,value,expected in [('x',-10,['L3','W407 rezerwacja']),('w_rezerwacji','G01',['L3','W407 rezerwacja']),('x',2.6,['L3','W407/W408'])]:
  broken=copy.deepcopy(plan)
  target_id='W408' if expected[1]=='W407/W408' else 'W407'
  next(o for o in broken['layout_ogrodu']['obiekty'] if o['id']==target_id)[key]=value
  negative=lint.lint(broken,registry,0)
  caught=any(w.get('cs')==expected for w in negative.bledy)
  regressions.append({'object':target_id,'field':key,'value':value,'expected':expected,'pass':caught})
  assert caught,regressions[-1]
 (out/'lint-reservation-regressions.json').write_text(json.dumps(regressions,ensure_ascii=False,indent=2)+'\n')
 print('Regresje rezerwacji: 3/3 PASS (wyjście poza miejsce, błędny właściciel, kolizja ozdób)')
 if plan['layout_ogrodu'].get('stragan_strona')=='zachod':
  west_cases=[]
  for field,value,expected in [('brama_klientow','NE','G03 widoczny z drogi'),('droga','P09','G03 widoczny z drogi'),('dojscie','P404','G03 widoczny z drogi')]:
   broken=copy.deepcopy(plan)
   stall=next(o for o in broken['layout_ogrodu']['obiekty'] if o['id']=='G03')
   stall['rezerwacja_W4'][field]=value
   caught=any(w.get('cs')==['Stragan',expected] for w in lint.lint(broken,registry,0).bledy)
   west_cases.append(dict(field=field,value=value,expected=expected,pass_=caught))
   assert caught,west_cases[-1]
  (out/'lint-west-regressions.json').write_text(json.dumps(west_cases,ensure_ascii=False,indent=2)+'\n')
  print('Regresje zachodniego straganu: 3/3 PASS (brama NE, droga P09, brak dojścia)')
 return int(failed>0)

if __name__=='__main__':sys.exit(main())
