"""Exercise the W2-only lint policy; upstream fixtures retain their old rules."""
import copy
import json
from pathlib import Path
import sys
import unittest

HERE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(HERE/'Validation/Tools/SceneLogicLint'))
import scene_logic_lint as lint


class R10LintTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plan=json.loads((HERE/'Composition/w2.plan.json').read_text())
        cls.registry=json.loads((HERE/'Composition/w2.registry.json').read_text())

    def check_mutation(self,mutate,rule):
        p=copy.deepcopy(self.plan)
        stall=next(o for o in p['layout_ogrodu']['obiekty'] if o['id']=='S')
        mutate(p,stall)
        errors=lint.lint(p,self.registry,0).bledy
        self.assertTrue(any(e['regula']==rule and e.get('obiekt')=='S' for e in errors),errors[:5])

    def test_current_contract_passes(self):
        self.assertEqual(lint.lint(self.plan,self.registry,0).bledy,[])

    def test_old_stall_between_coop_and_well_rejected(self):
        self.check_mutation(lambda p,s:s.update(x=4.7,y=13.2),'stragan_odstep')

    def test_far_from_west_road_rejected(self):
        self.check_mutation(lambda p,s:s.update(klient=[-40,1.6]),'stragan_przy_drodze')

    def test_front_away_from_road_rejected(self):
        self.check_mutation(lambda p,s:s['rezerwacja_W4'].update(front='-y'),'stragan_podstawa')

    def test_wrong_road_rejected(self):
        self.check_mutation(lambda p,s:s['rezerwacja_W4'].update(droga='P01'),'stragan_przy_drodze')

    def test_missing_own_spur_rejected(self):
        self.check_mutation(lambda p,s:p['layout_ogrodu'].update(sciezki=[q for q in p['layout_ogrodu']['sciezki'] if q['id']!='P-stall']),'stragan_przy_drodze')

    def test_missing_customer_rejected(self):
        self.check_mutation(lambda p,s:s.pop('klient'),'stragan_przy_drodze')

    def test_r10_policy_does_not_disable_legacy_rules(self):
        self.check_mutation(lambda p,s:p['w2_budowa'].update(runda=9),'stragan_odstep')


if __name__=='__main__':unittest.main()
