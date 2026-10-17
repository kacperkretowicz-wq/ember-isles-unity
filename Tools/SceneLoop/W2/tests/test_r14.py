"""Reject the reported r13 patterns, including different IDs of identical art."""
import copy
import math
from pathlib import Path
import sys
import unittest

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from prepare import DATA, read, center, inverse, project
from quality_r14 import inspect, intersects


class NaturalLandscapeTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plan=read(DATA/'w2.plan.json');cls.registry=read(DATA/'w2.registry.json')

    @staticmethod
    def objects(p):return p['layout_ogrodu']['obiekty']
    @staticmethod
    def meadow(p):return [o for o in NaturalLandscapeTests.objects(p) if o.get('strefa')=='LAKA-N']

    def bad(self,mutate,rule):
        p=copy.deepcopy(self.plan);r=copy.deepcopy(self.registry);mutate(p,r)
        self.assertIn(rule,{f['rule'] for f in inspect(p,r)})

    def test_current_r14_passes(self):self.assertEqual(inspect(self.plan,self.registry),[])

    def test_regular_grid_rejected_even_with_mixed_species(self):
        def change(p,r):
            for i,o in enumerate(self.meadow(p)):
                o.update(x=(i%12)*.3,y=(i//12)*.3)
        self.bad(change,'laka_odstepy')

    def test_identical_nearest_source_rejected_across_size_variants(self):
        def change(p,r):
            a,b=self.meadow(p)[:2];a.update(rejestr='r14-w2-11-0')
            b.update(x=a['x']+a['w']/2-b['w']/2+.001,y=a['y']+a['h']/2-b['h']/2,rejestr='r14-w2-11-2')
        self.bad(change,'laka_sasiedzi')

    def test_single_flower_source_rejected(self):
        self.bad(lambda p,r:[o.update(rejestr='r14-w2-11-0') for o in self.meadow(p)],'laka_gatunki')

    def test_large_identical_bushes_rejected(self):
        self.bad(lambda p,r:[o.update(rejestr='r14-r6-asset-28-2') for o in self.meadow(p)],'laka_gatunki')

    def test_ring_with_empty_centre_rejected(self):
        def change(p,r):
            f=self.meadow(p);zone=next(z for z in p['strefy_r13'] if z['id']=='LAKA-N')
            l,t,rr,_=p['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(rr-l)
            for i,o in enumerate(f):
                angle=2*math.pi*i/len(f);x=zone['center_px'][0]+.8*zone['radius_px'][0]*math.cos(angle)
                y=zone['center_px'][1]+.8*zone['radius_px'][1]*math.sin(angle);q=inverse((l+x/k,-t-y/k))
                o.update(x=q[0]-o['w']/2,y=q[1]-o['h']/2)
        self.bad(change,'laka_gestosc')

    def test_single_forest_species_rejected(self):
        self.bad(lambda p,r:[o.update(rejestr='r14-w2-19-0') for o in self.objects(p) if o.get('rola_slotu')=='gaj'],'las_gatunki')

    def test_single_forest_size_rejected(self):
        self.bad(lambda p,r:[e['skala'].update(wzgledem_domu=.28) for e in r['assety'] if e.get('rodzina_r14')=='tree'],'las_rozmiary')

    def test_no_understory_rejected(self):
        self.bad(lambda p,r:p['layout_ogrodu'].update(obiekty=[o for o in self.objects(p) if o.get('rola_slotu')!='krzak']),'las_podszyt')

    def test_market_whole_surface_at_phone_edge_rejected(self):
        self.bad(lambda p,r:p['strefa_targu']['wielokat'][0].__setitem__(0,-100),'targ_calosc_kadr')

    def test_paving_over_parcel_ten_rejected(self):
        def change(p,r):
            lot=next(o for o in self.objects(p) if o['id']=='X7-09');p['strefa_targu']['wielokat']=copy.deepcopy(lot['wielokat'])
        self.bad(change,'targ_poza_dzialka')

    def test_goods_on_only_one_side_rejected(self):
        def change(p,r):
            goods=[o for o in self.objects(p) if o.get('rola_slotu')=='towar_targu'];a=goods[0]
            for o in goods[1:]:o.update(x=a['x'],y=a['y'])
        self.bad(change,'targ_uklad')

    def test_furniture_walk_crossing_real_leg_rejected(self):
        def change(p,r):
            o=next(o for o in self.objects(p) if o['id']=='TARG-lawka')
            path=next(q for q in p['layout_ogrodu']['sciezki'] if q['id']=='P-targ-lawka')
            path['punkty'][-1]=[o['x']+o['w'],o['y']+o['h']/2]
        self.bad(change,'targ_nogi_na_drodze')

    def test_entry_marker_far_from_entrance_rejected(self):
        self.bad(lambda p,r:next(o for o in self.objects(p) if o['id']=='TARG-lock').update(x=0,y=50),'targ_2_wejscie')

    def test_entry_marker_covering_stall_rejected(self):
        def change(p,r):
            a=next(o for o in self.objects(p) if o['id']=='TARG-lock');s=next(o for o in self.objects(p) if o['id']=='S')
            a.update(x=s['x'],y=s['y'])
        self.bad(change,'targ_tabliczka_stoisko')

    def test_missing_clearing_landmark_rejected(self):
        self.bad(lambda p,r:p['akcenty_r14'].remove('R14-drogowskaz'),'polany_akcenty')

    def test_disconnected_pond_walk_rejected(self):
        self.bad(lambda p,r:next(q for q in p['layout_ogrodu']['sciezki'] if q['id']=='P-r14-staw-1')['punkty'].__setitem__(-1,[99,99]),'staw_dojscie')

    def test_polygon_checks_crossing_containment_touch_and_separation(self):
        a=[[0,0],[4,0],[4,4],[0,4]]
        for b in ([[1,1],[2,1],[2,2],[1,2]],[[3,-1],[5,-1],[5,1],[3,1]],[[4,0],[5,0],[5,1],[4,1]]):
            self.assertTrue(intersects(a,b));self.assertTrue(intersects(b,a))
        self.assertFalse(intersects(a,[[5,0],[6,0],[6,1],[5,1]]))


if __name__=='__main__':unittest.main()
