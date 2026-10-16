"""Offline regression checks for report consistency and frame-specific annotations."""
import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

from PIL import Image, ImageChops

SCRIPT = Path(__file__).with_name('raport.py')


class ReportTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory(prefix='w1-report-')
        self.addCleanup(self.tmp.cleanup)
        self.out = Path(self.tmp.name)
        for name in ('w1-start.png', 'w1-calosc.png'):
            Image.new('RGB', (1080, 2340), 'white').save(self.out / name)
        self.report = {'kontrole': [], 'walidator': {'findings': []},
                       'kadr_start': {'skala_wzgledem_makiety': 1}, 'nakladki': [],
                       'safe_band_px': [319, 2035], 'obiekty': [], 'pass': True, 'fail': 0}

    def run_report(self):
        return subprocess.run([sys.executable, str(SCRIPT), str(self.out)],
                              capture_output=True, text=True)

    def save(self):
        (self.out / 'renderchek.json').write_text(json.dumps(self.report))

    def test_overlay_failure_is_in_json_numbered_list_and_exit_code(self):
        self.report['kontrole'] = [{'rule': 'etykieta', 'id': 'locked', 'pass': True,
                                    'x': 400, 'y': 330, 'kadr': 'start'}]
        self.report['obiekty'] = [{'Id': 'block', 'ShadowAlpha': .18, 'Type': 'budynek', 'bounds_px': [0, 0, 1080, 2340]}]
        self.save()
        self.assertEqual(self.run_report().returncode, 1)
        result = json.loads((self.out / 'renderchek.json').read_text())
        self.assertFalse(result['pass'])
        self.assertEqual(result['fail'], 1)
        self.assertIn('1. [etykieta-uklad]', (self.out / 'bledy.txt').read_text())
        self.assertEqual(self.run_report().returncode, 1)
        repeated = json.loads((self.out / 'renderchek.json').read_text())
        self.assertEqual(len(repeated['kontrole']), 2)
        self.assertEqual(repeated['fail'], 1)

    def test_offscreen_pair_is_placed_and_cannot_overlap_beds_or_another_label(self):
        self.report['kontrole'] = [
            {'rule': 'etykieta', 'id': 'LABEL_PAIR', 'pass': True, 'x': -700, 'y': 1200},
            {'rule': 'etykieta', 'id': 'other', 'pass': True, 'x': -600, 'y': 1200}]
        self.report['nakladki'] = [{'id': 'LABEL_PAIR', 'tekst': '2 grządki · 40'}]
        self.report['obiekty'] = [{'Id': 'bed', 'ShadowAlpha': .18, 'Type': 'grzadka', 'bounds_px': [100, 1800, 700, 180]}]
        self.save()
        self.assertEqual(self.run_report().returncode, 0)
        result = json.loads((self.out / 'renderchek.json').read_text())
        labels = result['etykiety']
        self.assertEqual(len(labels), 2, 'negative screen X must not drop the label')
        for label in labels:
            self.assertTrue(label['anchor_offscreen'])
            self.assertTrue(label['pass'])
            x, y, w, h = label['bounds_px']
            self.assertGreaterEqual(x, 0)
            self.assertLessEqual(x + w, 1080)
            self.assertGreaterEqual(y, 319)
            self.assertLessEqual(y + h, 2035)
        self.assertNotEqual(labels[0]['bounds_px'], labels[1]['bounds_px'])

    def test_whole_plot_error_is_marked_only_on_whole_plot(self):
        self.report['kontrole'] = [{'rule': 'sciezka-ciagla', 'id': 'calosc/1',
                                    'pass': False, 'x': 500, 'y': 900, 'kadr': 'calosc',
                                    'message': 'przerwa'}]
        self.save()
        self.assertEqual(self.run_report().returncode, 1)
        for frame, changed in [('start', False), ('calosc', True)]:
            with Image.open(self.out / f'w1-{frame}.png') as original, \
                    Image.open(self.out / f'w1-{frame}-bledy.png') as marked:
                self.assertEqual(ImageChops.difference(original, marked).getbbox() is not None, changed)
        self.assertIn('w1-calosc.png', (self.out / 'bledy.txt').read_text())

    def test_blocked_preferred_positions_cannot_swap_greenhouse_and_pair(self):
        self.report['kontrole'] = [
            {'rule': 'etykieta', 'id': 'LABEL_GH', 'pass': True, 'x': 186, 'y': 458},
            {'rule': 'etykieta', 'id': 'LABEL_PAIR', 'pass': True, 'x': -79, 'y': 1779}]
        self.report['obiekty'] = [{'Id': 'house-and-beds', 'ShadowAlpha': .18,
                                  'Type': 'budynek', 'bounds_px': [0, 450, 1080, 1300]}]
        self.save()
        self.assertEqual(self.run_report().returncode, 0)
        labels = {l['id']: l for l in json.loads((self.out / 'renderchek.json').read_text())['etykiety']}
        self.assertLess(labels['LABEL_GH']['bounds_px'][1], 450)
        self.assertGreater(labels['LABEL_PAIR']['bounds_px'][1], 1750)


if __name__ == '__main__':
    unittest.main()
