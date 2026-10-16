"""Negative scene examples for the close-view quality gate, without Unity."""
import copy
from pathlib import Path
import sys
import tempfile
import unittest
from PIL import Image
HERE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(HERE))
from prepare import read, center
from quality_r12 import inspect


class R12QualityTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plan=read(HERE/'Composition/w2.plan.json')
        cls.registry=read(HERE/'Composition/w2.registry.json')
        cls.manifest=read(HERE/'Composition/build.json')

    def bad(self,mutate,rule):
        p,r,m=map(copy.deepcopy,(self.plan,self.registry,self.manifest))
        mutate(p,r,m)
        self.assertIn(rule,{f['rule'] for f in inspect(p,r,m)})

    def test_current_scene_has_no_close_view_failures(self):
        self.assertEqual(inspect(self.plan,self.registry,self.manifest),[])

    def test_shadow_displaced_from_ground_rejected(self):
        self.bad(lambda p,r,m:m['shadows']['r6-asset-27']['contact'].__setitem__(1,4),'lewitacja_offset')

    def test_missing_shadow_rejected(self):
        self.bad(lambda p,r,m:m['shadows'].pop('w2-20'),'brak_kontaktu')

    def test_empty_shadow_mask_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            file=Path(tmp)/'empty.png';Image.new('RGBA',(64,64)).save(file)
            self.bad(lambda p,r,m:m['shadows']['r6-asset-27'].update(asset=str(file)),'brak_kontaktu')

    def test_plant_on_path_rejected(self):
        def change(p,r,m):
            o=next(o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')=='krzak')
            x,y=p['layout_ogrodu']['sciezki'][0]['punkty'][0];o.update(x=x-o['w']/2,y=y-o['h']/2)
        self.bad(change,'natura_na_drodze')

    def test_plant_in_fence_rejected(self):
        def change(p,r,m):
            o=next(o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')=='krzak')
            f=next(o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')=='plot_dzialki')
            x,y=center(f);o.update(x=x-o['w']/2,y=y-o['h']/2)
        self.bad(change,'natura_w_plocie')

    def test_fence_off_parcel_edge_rejected(self):
        def change(p,r,m):
            f=next(o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')=='plot_dzialki')
            f['y']+=.4
        self.bad(change,'plot_poza_krawedzia')

    def test_historical_fence_end_pivot_rejected(self):
        self.bad(lambda p,r,m:next(e for e in r['assety'] if e['id']=='r7-asset-33').update(pivot=[.1239,.0312]),'plot_pivot')

    def test_overlapping_ground_contacts_rejected(self):
        def change(p,r,m):
            objects=[o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')=='krzak']
            objects[1].update(x=objects[0]['x'],y=objects[0]['y'])
        self.bad(change,'nakladanie_podstaw')

    def test_object_outside_real_ground_rejected(self):
        self.bad(lambda p,r,m:m['ground'].update(size_u=[.1,.1]),'poza_terenem')

    def test_missing_market_rejected(self):
        self.bad(lambda p,r,m:p.pop('strefa_targu'),'targ')

    def test_market_available_at_start_rejected(self):
        def change(p,r,m):
            o=next(o for o in p['layout_ogrodu']['obiekty'] if o['id']=='S');o['dostepny_w_starcie']=True
        self.bad(change,'targ')

    def test_late_market_rejected(self):
        self.bad(lambda p,r,m:p['strefa_targu'].update(poziom=20),'targ')

    def test_market_without_lock_rejected(self):
        self.bad(lambda p,r,m:p['strefa_targu'].update(tabliczka='missing'),'targ')

    def test_market_without_access_rejected(self):
        self.bad(lambda p,r,m:p['strefa_targu'].update(dojscie='missing'),'targ')

    def test_small_market_rejected(self):
        self.bad(lambda p,r,m:p['strefa_targu'].update(wielokat=[[0,0],[1,0],[1,1],[0,1]]),'targ')


if __name__=='__main__':unittest.main()
