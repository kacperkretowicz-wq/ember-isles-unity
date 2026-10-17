"""Regression cases for r2 noise filters and the #9 contact port."""
import numpy as np
from PIL import Image, ImageDraw

from Tools.Polish.contact import contact_gaps
from Tools.Polish.data import _field, sprite_matrix
from Tools.Polish.detectors import ground
from Tools.Polish.tests.test_polish import TempTest, obj, scene


class CalibrationTests(TempTest):
    def pair(self, gap=None, alpha=100):
        sprite = Image.new('RGBA', (40, 30))
        ImageDraw.Draw(sprite).rectangle((5, 3, 34, 20), fill=(100, 80, 50, 255))
        shadow = Image.new('RGBA', sprite.size)
        d = ImageDraw.Draw(shadow)
        d.rectangle((5, 20, 34, 26), fill=(40, 40, 40, alpha))
        if gap:
            d.rectangle((gap[0], 20, gap[1], 26), fill=(0, 0, 0, 0))
        sp, sh = self.path/'sprite.png', self.path/'shadow.png'
        sprite.save(sp); shadow.save(sh)
        o = obj(sprite=str(sp))
        matrix = sprite_matrix([0, 0], [.5, 0], sprite.size, .1).tolist()
        o['matrix'] = matrix
        o['shadow'] = {'asset': str(sh), 'matrix': matrix, 'center': [0, 0]}
        return o

    def test_contact_port_accepts_continuous_shadow(self):
        o = self.pair()
        result = contact_gaps(o, o['shadow'])
        self.assertEqual(result['coverage'], 1)
        self.assertEqual(result['gaps'], [])

    def test_five_column_gap_survives_high_average_coverage(self):
        o = self.pair((15, 19))
        result = contact_gaps(o, o['shadow'])
        self.assertGreater(result['coverage'], .6)
        self.assertEqual(result['gaps'][0]['columns'], 5)
        self.assertIn('shadow_contact_gap', [f['rule'] for f in ground(scene([o]))['findings']])

    def test_four_column_gap_is_tolerated(self):
        o = self.pair((15, 18))
        self.assertEqual(contact_gaps(o, o['shadow'])['gaps'], [])

    def test_translucent_shadow_uses_effective_alpha(self):
        o = self.pair()
        o['shadow']['tint'] = [1, 1, 1, .1]
        self.assertEqual(contact_gaps(o, o['shadow'])['coverage'], 0)

    def test_contact_is_invariant_to_shared_world_transform(self):
        o = self.pair((15, 19))
        before = contact_gaps(o, o['shadow'])
        world = np.array([[0, -3, 7], [3, 0, -2], [0, 0, 1]])
        o['matrix'] = (world @ o['matrix']).tolist()
        o['shadow']['matrix'] = (world @ o['shadow']['matrix']).tolist()
        self.assertEqual(before, contact_gaps(o, o['shadow']))

    def test_explicit_ignored_contact_range(self):
        o = self.pair((15, 19)); o['contact_ignore_x'] = [[15, 19]]
        self.assertEqual(contact_gaps(o, o['shadow'])['gaps'], [])

    def test_unknown_shadow_is_unmeasurable(self):
        o = obj(); o['shadow'] = {'center': [0, 0]}
        self.assertIn('shadow_unmeasurable', [f['rule'] for f in ground(scene([o]))['findings']])

    def test_inactive_shadow_is_missing(self):
        o = obj(); o['shadow']['active'] = False
        self.assertIn('shadow_missing', [f['rule'] for f in ground(scene([o]))['findings']])

    def test_surface_container_does_not_collide_with_its_obstacle(self):
        parcel, obstacle = obj('parcel'), obj('rock')
        parcel.update(type='odblokowanie', shadow=None)
        self.assertEqual(ground(scene([parcel, obstacle]))['findings'], [])

    def test_canopy_bounds_are_diagnostic_but_solid_collision_remains(self):
        a, b = obj(), obj('b', (.5, 0))
        b['footprint'] = [4, 4, 5, 5]
        result = ground(scene([a, b]))
        self.assertEqual(result['findings'], [])
        self.assertEqual(result['diagnostics'][0]['rule'], 'sprite_bounds_overlap')
        b['footprint'] = a['footprint']
        self.assertIn('footprints_overlap', [f['rule'] for f in ground(scene([a, b]))['findings']])

    def test_gate_spans_path_but_tree_on_same_path_still_alarms(self):
        o = obj(); o['type'] = 'brama'; s = scene([o])
        s['paths'] = [{'id':'road', 'punkty':[[-3, 0], [3, 0]], 'szerokosc_kafelki':1}]
        self.assertNotIn('base_on_path', [f['rule'] for f in ground(s)['findings']])
        o['type'] = 'dekoracja'
        self.assertIn('base_on_path', [f['rule'] for f in ground(s)['findings']])

    def test_road_below_projected_house_does_not_enter_ground(self):
        o = obj(); o['footprint'] = [3, 3, 5, 5]; s = scene([o])
        s['paths'] = [{'id':'road', 'punkty':[[-3, 0], [3, 0]], 'szerokosc_kafelki':1}]
        self.assertNotIn('base_on_path', [f['rule'] for f in ground(s)['findings']])

    def test_registered_base_center_is_not_a_levitation_proof(self):
        o = obj(); o.update(position=[0, 1], anchor_kind='srodek_podstawy')
        self.assertNotIn('pivot_above_base', [f['rule'] for f in ground(scene([o]))['findings']])
        o['shadow']['bounds'] = [-1, -4, 1, -3]
        self.assertIn('shadow_detached', [f['rule'] for f in ground(scene([o]))['findings']])

    def test_empty_yaml_field_does_not_consume_following_field(self):
        body = '  landscapeGroup:\n  sourceAsset: tree.png\n'
        self.assertEqual(_field(body, 'landscapeGroup'), '')
        self.assertEqual(_field(body, 'sourceAsset'), 'tree.png')
