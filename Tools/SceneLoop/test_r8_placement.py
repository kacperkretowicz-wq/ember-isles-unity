"""Placement regressions use original sprite alpha and run without Unity."""
import importlib.util
import json
from pathlib import Path
import unittest

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('grounding_r8', HERE/'grounding-r8.py')
g = importlib.util.module_from_spec(spec)
spec.loader.exec_module(g)


class PlacementR8Tests(unittest.TestCase):
    def setUp(self):
        self.plan = json.loads((HERE/'Composition/w1-r8.plan.json').read_text())
        self.reg = json.loads((HERE/'Composition/w1-r8.registry.json').read_text())
        self.objects = {o['id']:o for o in self.plan['layout_ogrodu']['obiekty']}

    def findings(self):
        return g.placement.audit(self.plan,self.reg,g.units)

    def test_current_placement_clears_all_fence_parts_and_flower_bases(self):
        self.assertFalse([c for c in self.findings() if not c['pass_']])

    def test_r8d_positions_reproduce_both_fence_failures(self):
        self.objects['W419'].update(x=16.14,y=18.02)
        self.objects['R7-gaj-dolny-01'].update(x=20.35,y=22.25)
        failed = {c['id'] for c in self.findings() if c['rule']=='fence_clearance' and not c['pass_']}
        self.assertEqual(failed, {'W419','R7-gaj-dolny-01'})

    def test_all_four_fence_sides_are_checked(self):
        for x,y in [(-.8,8),(19,8),(8,-.8),(16.14,18.02)]:
            with self.subTest(x=x,y=y):
                self.objects['W419'].update(x=x,y=y)
                self.assertTrue(any(c['id']=='W419' and c['rule']=='fence_clearance' and not c['pass_']
                                    for c in self.findings()))

    def test_canopy_over_base_fails_independently_of_fence(self):
        self.objects['R7-gaj-dolny-01'].update(x=12.8,y=15.75)
        results = self.findings()
        self.assertTrue(next(c['pass_'] for c in results
                             if c['id']=='W419' and c['rule']=='fence_clearance'))
        self.assertTrue(any(c['id']=='R7-gaj-dolny-01/W419' and not c['pass_']
                            for c in results if c['rule']=='canopy_bed_base'))

    def test_near_miss_below_required_margin_is_rejected(self):
        self.objects['W419'].update(x=16.14,y=17.65)
        finding = next(c for c in self.findings() if c['rule']=='fence_clearance' and c['id']=='W419')
        self.assertGreater(finding['detail']['gap_tiles'],0)
        self.assertLess(finding['detail']['gap_tiles'],.3)
        self.assertFalse(finding['pass_'])

    def test_hiding_or_dropping_reviewed_object_cannot_pass(self):
        self.objects['W419']['rysuj'] = False
        self.assertTrue(any(c['rule']=='placement_present' and not c['pass_'] for c in self.findings()))
        self.plan['layout_ogrodu']['obiekty'].remove(self.objects['W419'])
        self.assertTrue(any(c['rule']=='placement_present' and not c['pass_'] for c in self.findings()))

    def test_fence_comes_from_boundary_not_larger_terrain(self):
        before = self.findings()
        self.plan['layout_ogrodu']['w'] += 10
        self.plan['layout_ogrodu']['h'] += 10
        self.assertEqual(before,self.findings())


if __name__=='__main__':
    unittest.main()
