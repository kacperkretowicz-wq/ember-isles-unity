"""Functional regressions: reject the r12 scatter, sparse market and pond thicket."""
import copy
from pathlib import Path
import sys
import unittest
HERE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(HERE))
from prepare import read,center
from quality_r13 import inspect


class FunctionalZoneTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plan=read(HERE/'Composition/w2.plan.json');cls.registry=read(HERE/'Composition/w2.registry.json')

    def bad(self,mutate,rule):
        p=copy.deepcopy(self.plan);mutate(p)
        self.assertIn(rule,{f['rule'] for f in inspect(p,self.registry)})

    @staticmethod
    def item(p,role):return next(o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')==role)

    def test_current_functional_layout_passes(self):self.assertEqual(inspect(self.plan,self.registry),[])

    def test_missing_zones_rejected(self):self.bad(lambda p:p.pop('strefy_r13'),'strefy')

    def test_flower_scatter_between_parcels_rejected(self):
        self.bad(lambda p:self.item(p,'laka_kwiatowa').update(x=10,y=40),'rozsyp_kwiatow')

    def test_orchard_row_drift_rejected(self):
        def change(p):
            o=self.item(p,'drzewo_sadu');o['x']+=.4
        self.bad(change,'rzedy_sadu')

    def test_orchard_in_second_parcel_rejected(self):
        self.bad(lambda p:self.item(p,'drzewo_sadu').update(parent='X7-03'),'rzedy_sadu')

    def test_forest_in_open_lawn_rejected(self):
        self.bad(lambda p:self.item(p,'gaj').update(x=30,y=30),'las_na_polanie')

    def test_pond_thicket_rejected(self):
        def change(p):
            pond=next(o for o in p['layout_ogrodu']['obiekty'] if o['id']=='STAW-1')
            x,y=center(pond);self.item(p,'krzak').update(x=x,y=y)
        self.bad(change,'gaszcz_stawu')

    def test_missing_reeds_rejected(self):
        self.bad(lambda p:p['layout_ogrodu'].update(obiekty=[o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')!='trzciny_stawu']),'oprawa_stawu')

    def test_nonremovable_tree_inside_locked_parcel_rejected(self):
        def change(p):
            o=next(o for o in p['layout_ogrodu']['obiekty'] if o.get('rodzaj_przeszkody')=='drzewo');o.pop('oczyszczanie');o['rola_slotu']='gaj'
        self.bad(change,'przeszkody_dzialek')

    def test_small_market_rejected(self):
        self.bad(lambda p:p['strefa_targu'].update(wielokat=[[0,0],[1,0],[1,1],[0,0]]),'duzy_targ')

    def test_missing_vendor_rejected(self):
        self.bad(lambda p:p['layout_ogrodu'].update(obiekty=[o for o in p['layout_ogrodu']['obiekty'] if o['id']!='TARG-sprzedawca']),'wyposazenie_targu')

    def test_vendor_hidden_in_furniture_rejected(self):
        def change(p):
            a=self.item(p,'sprzedawca_targu');b=next(o for o in p['layout_ogrodu']['obiekty'] if o['id']=='TARG-stol');a.update(x=b['x'],y=b['y'])
        self.bad(change,'sprzedawca_przesloniety')

    def test_missing_seeds_rejected(self):
        self.bad(lambda p:p['layout_ogrodu'].update(obiekty=[o for o in p['layout_ogrodu']['obiekty'] if o['id']!='TARG-nasiona']),'wyposazenie_targu')

    def test_market_at_frame_edge_rejected(self):
        self.bad(lambda p:self.item(p,'nasiona_targu').update(x=-100),'kadr_targu')

    def test_market_props_sharing_base_rejected(self):
        def change(p):
            a=self.item(p,'towar_targu');b=self.item(p,'nasiona_targu');b.update(x=a['x'],y=a['y'])
        self.bad(change,'podstawy_targu')


if __name__=='__main__':unittest.main()
