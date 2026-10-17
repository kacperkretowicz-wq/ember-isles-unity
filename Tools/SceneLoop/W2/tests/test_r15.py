"""Regressions for the three visual defects reported at r14 acceptance."""
import copy
import sys
import unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from prepare import DATA, read
from quality_r14 import inspect


class R15Tests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plan=read(DATA/'w2.plan.json');cls.registry=read(DATA/'w2.registry.json')

    def rejected(self,mutate,rule):
        p=copy.deepcopy(self.plan);mutate(p)
        self.assertIn(rule,{f['rule'] for f in inspect(p,self.registry)})

    def test_confetti_is_rejected(self):
        self.rejected(lambda p:[o.update(rejestr='r14-w2-11-0') for o in p['layout_ogrodu']['obiekty'] if o.get('strefa')=='LAKA-N'],'laka_skala')

    def test_empty_interior_is_rejected(self):
        self.rejected(lambda p:p['layout_ogrodu'].update(obiekty=[o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')!='drzewo_zagajnika']),'srodek_strefy')

    def test_missing_harvest_station_is_rejected(self):
        self.rejected(lambda p:p['layout_ogrodu'].update(obiekty=[o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')!='snop_zboza']),'srodek_zbiory')

    def test_second_stall_must_be_locked(self):
        self.rejected(lambda p:next(o for o in p['layout_ogrodu']['obiekty'] if o['id']=='TARG-rezerwa').update(zablokowany=False),'targ_rezerwa')

    def test_baskets_are_required(self):
        self.rejected(lambda p:[o.update(rejestr='r13-crate') for o in p['layout_ogrodu']['obiekty'] if o.get('rejestr')=='r15-basket'],'targ_zycie')


if __name__=='__main__':unittest.main()
