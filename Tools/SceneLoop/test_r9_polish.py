"""Offline r9 scope, alpha/path contact and regression checks. No Unity."""
import copy
import importlib.util
import json
from pathlib import Path
import unittest
import numpy as np

HERE=Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('grounding',HERE/'grounding-r8.py')
g=importlib.util.module_from_spec(spec);spec.loader.exec_module(g)


def path_gap(plan,reg,obj):
    entries={e['id']:e for e in reg['assety']};e=entries[obj['rejestr']]
    at=g.placement.anchor(obj,e,reg['siatka']);w,h=e['rozmiar_px']
    pts=at+(np.array(e['kontakt_r8']['probki'],float)-[e['pivot'][0]*w,e['pivot'][1]*h])*g.units(e,entries)
    points=np.column_stack([pts[:,0]-pts[:,1]/.65,-pts[:,0]-pts[:,1]/.65])
    segments=[(tuple(a),tuple(b),s['szerokosc_kafelki']) for s in plan['layout_ogrodu']['sciezki']
              if s.get('od_zakupu',0)==0 for a,b in zip(s['punkty'],s['punkty'][1:])]
    # Junction rectangles extend by half width, as in PlanSceneBuilder.Paths.
    degree={v:sum(v in (a,b) for a,b,w in segments) for a,b,w in segments for v in (a,b)}
    gap=999
    for a,b,width in segments:
        a0=np.array(a);v=np.array(b)-a0;length=np.linalg.norm(v);u=v/length;rel=points-a0
        t=rel@u;side=np.abs(rel[:,0]*u[1]-rel[:,1]*u[0])-width/2
        end=np.maximum(-t-(width/2 if degree[a]>1 else 0),t-length-(width/2 if degree[b]>1 else 0))
        gap=min(gap,float(np.maximum(side,end).min()))
    return gap


class R9PolishTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plan=json.loads((HERE/'Composition/w1-r9.plan.json').read_text())
        cls.reg=json.loads((HERE/'Composition/w1-r9.registry.json').read_text())
        cls.old=json.loads((HERE/'Composition/w1-r8.plan.json').read_text())

    def test_only_two_existing_objects_hidden_and_five_added(self):
        before={o['id']:o for o in self.old['layout_ogrodu']['obiekty']}
        after={o['id']:o for o in self.plan['layout_ogrodu']['obiekty']}
        self.assertEqual(set(before)-set(after),set())
        self.assertEqual([id for id in before if before[id]!=after[id]],['R7-rabaty-obrzeza-05','R7-rabaty-obrzeza-06'])
        self.assertEqual(len(set(after)-set(before)),5)
        self.assertEqual(self.plan['layout_ogrodu']['sciezki'],self.old['layout_ogrodu']['sciezki'])

    def test_reservations_hidden_in_presentation_but_unlock_data_unchanged(self):
        entries={e['id']:e for e in self.reg['assety']}
        self.assertEqual(entries['fundament']['styl']['prezentacja'],'niewidoczna')
        for id in ['G03','G08','G09']:
            self.assertEqual(next(o for o in self.plan['layout_ogrodu']['obiekty'] if o['id']==id),
                             next(o for o in self.old['layout_ogrodu']['obiekty'] if o['id']==id))

    def test_new_basal_alpha_clears_path_surface(self):
        for o in self.plan['layout_ogrodu']['obiekty']:
            if o['id'].startswith('R9-'):
                self.assertGreater(path_gap(self.plan,self.reg,o),.02,o['id'])

    def test_pot_moved_onto_path_is_rejected(self):
        o=copy.deepcopy(next(o for o in self.plan['layout_ogrodu']['obiekty'] if o['id']=='R9-ganek-donica-lewa'))
        o.update(x=8,y=9.65)
        self.assertLess(path_gap(self.plan,self.reg,o),0)

    def test_interrupted_r9_pot_position_has_insufficient_path_margin(self):
        o=copy.deepcopy(next(o for o in self.plan['layout_ogrodu']['obiekty'] if o['id']=='R9-ganek-donica-lewa'))
        o.update(y=8.85)
        self.assertLess(path_gap(self.plan,self.reg,o),.02)

    def test_temporary_flowers_leave_before_c03_c04_are_purchased(self):
        o=next(o for o in self.plan['layout_ogrodu']['obiekty'] if o['id']=='R9-sciezka-kwiaty-02')
        self.assertEqual(o['do_zakupu'],5)

    def test_new_details_have_original_alpha_contact(self):
        checks=g.audit(self.plan,self.reg)
        new=[c for c in checks if c['id'].startswith('R9-') and '/' not in c['id']]
        self.assertEqual(len([c for c in new if c['rule']=='contact_coverage']),5)
        self.assertTrue(all(c['pass_'] for c in new),[c for c in new if not c['pass_']])


if __name__=='__main__':unittest.main()
