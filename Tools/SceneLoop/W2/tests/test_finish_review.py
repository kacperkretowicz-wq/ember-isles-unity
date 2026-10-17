"""Offline regression of the evidence gate; no synthetic Unity PASS claims."""
import json
from pathlib import Path
import sys
import tempfile
import unittest
import xml.etree.ElementTree as ET
from PIL import Image

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from finish_review import check_editmode, check_render_identity


class BoundedPixelGateTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup)
        self.out=Path(self.temp.name)
        image=Image.new('RGB',(1080,2340),'#ACD276')
        for stage in ('','-saved','-reload','-prefab'):
            image.save(self.out/f'telefon{stage}.png')

    def test_identical_images_pass(self):
        self.assertTrue(all(c['equal'] and c['within_tolerance'] for c in check_render_identity(self.out).values()))

    def alter(self,stage,pixels,delta):
        path=self.out/f'telefon-{stage}.png'
        image=Image.new('RGB',(1080,2340),'#ACD276')
        for i in range(pixels):image.putpixel((i%1080,i//1080),(172+delta,210,118))
        image.save(path)

    def test_r7_one_pixel_noise_passes_without_claiming_exact_equality(self):
        for stage in ('saved','reload','prefab'):
            with self.subTest(stage=stage):
                self.alter(stage,1,1)
                result=check_render_identity(self.out)[stage]
                self.assertEqual(result,{'equal':False,'changed_pixels':1,'max_channel_delta':1,'within_tolerance':True})

    def test_252_pixels_delta_two_passes_every_stage(self):
        for stage in ('saved','reload','prefab'):
            self.alter(stage,252,2)
        results=check_render_identity(self.out)
        self.assertTrue(all(c=={'equal':False,'changed_pixels':252,'max_channel_delta':2,'within_tolerance':True}
                            for c in results.values()))

    def test_one_channel_delta_three_fails_every_stage(self):
        for stage in ('saved','reload','prefab'):
            with self.subTest(stage=stage):
                self.alter(stage,1,3)
                with self.assertRaisesRegex(AssertionError,'Reload zmienił render'):
                    check_render_identity(self.out)
                result=json.loads((self.out/'reload-pixels.json').read_text())[stage]
                self.assertEqual(result,{'equal':False,'changed_pixels':1,'max_channel_delta':3,'within_tolerance':False})
                self.alter(stage,0,0)

    def test_253_pixels_delta_one_fails_every_stage(self):
        for stage in ('saved','reload','prefab'):
            with self.subTest(stage=stage):
                self.alter(stage,253,1)
                with self.assertRaisesRegex(AssertionError,'Reload zmienił render'):
                    check_render_identity(self.out)
                result=json.loads((self.out/'reload-pixels.json').read_text())[stage]
                self.assertFalse(result['within_tolerance'])
                self.assertEqual(result['changed_pixels'],253)
                self.alter(stage,0,0)

    def test_wrong_dimensions_fail(self):
        Image.new('RGB',(108,234)).save(self.out/'telefon-reload.png')
        with self.assertRaisesRegex(AssertionError,'rozmiar reload'):check_render_identity(self.out)

    def test_missing_prefab_render_fails(self):
        (self.out/'telefon-prefab.png').unlink()
        with self.assertRaises(FileNotFoundError):check_render_identity(self.out)

    def test_old_19_case_evidence_is_rejected(self):
        xml=ET.Element('test-run',result='Passed',failed='0',total='19')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_old_25_case_evidence_is_rejected(self):
        xml=self.metadata();xml.set('total','25')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_old_28_case_evidence_is_rejected(self):
        xml=self.metadata();xml.set('total','28')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_missing_sorting_regression_fails(self):
        xml=self.metadata()
        for case in xml.findall('.//test-case'):
            if case.attrib.get('methodname')=='BuiltWorldSortingIsTotalBeforeTheFirstRender':
                case.set('methodname','OldSorting')
        with self.assertRaises(AssertionError):check_editmode(xml)

    @staticmethod
    def metadata():
        # Metadata only: verifies the gate's NUnit nesting, not Unity execution.
        xml=ET.Element('test-run',result='Passed',failed='0',total='81')
        suite=ET.SubElement(xml,'test-suite',type='TestFixture',name='W2FarmGeneratorTests')
        nested=ET.SubElement(suite,'test-suite',type='ParameterizedMethod')
        methods=['UntitledInputIsRejectedWithoutSavingClosingOrReplacingIt',
                 'RenderIsolatesW2AndRestoresCameraWithoutChangingAnotherScene',
                 'GeneratorKeepsSavedScenesAndTheirDirtyState',
                 'ParcelSignValidationStillRejectsMissingLevelNumber',
                 'ParcelSignValidationRejectsAnOversizedMisplacedOrWrongNumber',
                 'LayoutValidatorRejectsLegacyWorldText',
                 'CameraSettingsAreRestoredWhenW2RootIsReenabled',
                 'SavedSceneAndPrefabKeepExactPhonePixels',
                 'BuiltWorldSortingIsTotalBeforeTheFirstRender',
                 'LayoutValidatorRejectsWorldSortingDrift',
                 'R9LevelsScheduleBedsAndObstaclesMatchPinnedR8',
                 'LayoutValidatorRejectsClippedParcelOrSignAtEveryPhoneEdge',
                 'LayoutValidatorRejectsDuplicateSceneLevel',
                 'LayoutValidatorRejectsChangedObstacleContract',
                 'R10SceneHasNoObstacleCostLabels',
                 'R10RejectsCostLabelEvenInactiveOrUnreferenced',
                 'R10CoreDistanceLevelsAreStrictlyIncreasing',
                 'R10StallRejectsHouseCornerAndDistanceFromWestRoad',
                 'R11EveryLockSignHasNumberAndParcel',
                 'R11RejectsOrphanLockSpriteEvenInactiveOrUnreferenced',
                 'R11RejectsLockWithoutVisibleParcelTrace',
                 'R12RejectsFloatingOrMissingContactShadow',
                 'R12GroundTextureNeverOccupiesMeasuredGrass',
                 'R12MarketIsASeparateEarlyLockedPlaceWithAccess',
                 'R13FunctionalZonesHaveOrchardRowsAndTwoMeadows',
                 'R13MarketFurnitureAndShorelinesAreRenderedInPhone',
                 'R13RejectsInvisibleMarketOrShorelineEquipment',
                 'R14NaturalLandscapeContractUsesRealSourcesAndPhoneMargin',
                 'R14RejectsIdenticalNearestMeadowSources',
                 'R15RejectsConfettiScale','R15RejectsEmptyInterior','R15RejectsUnlockedSecondStall',
                 'R16LandscapeGeometryPasses','R16RejectsPavingAgainstParcelTen',
                 'R16RejectsSolitaryMeadowPawns','R16RejectsBareShoreline',
                 'R16RejectsActiveApiaryAndWrongDistanceLevel','R16ApiaryIsDormantInBuiltScene']
        for i in range(81):ET.SubElement(nested if i<len(methods) else suite,'test-case',result='Passed',methodname=methods[i] if i<len(methods) else f'Other{i}')
        return xml

    def test_historical_r14_69_cases_rejected(self):
        xml=self.metadata();xml.set('total','69')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_complete_nested_metadata_passes(self):
        check_editmode(self.metadata())

    def test_historical_r9_count_rejected(self):
        xml=self.metadata();xml.set('total','41')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_historical_r10_48_cases_rejected(self):
        xml=self.metadata();xml.set('total','48')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_historical_r11_54_cases_rejected(self):
        xml=self.metadata();xml.set('total','54')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_historical_r12c_59_cases_rejected(self):
        xml=self.metadata();xml.set('total','59')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_historical_r13_64_cases_rejected(self):
        xml=self.metadata();xml.set('total','64')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_historical_r15c_75_cases_rejected(self):
        xml=self.metadata();xml.set('total','75')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_missing_r16_method_rejected(self):
        xml=self.metadata()
        for case in xml.findall('.//test-case'):
            if case.get('methodname')=='R16LandscapeGeometryPasses':case.set('methodname','OldCase')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_missing_r14_methods_rejected(self):
        for method in ('R14NaturalLandscapeContractUsesRealSourcesAndPhoneMargin','R14RejectsIdenticalNearestMeadowSources'):
            xml=self.metadata()
            for case in xml.findall('.//test-case'):
                if case.get('methodname')==method:case.set('methodname','OldCase')
            with self.assertRaises(AssertionError):check_editmode(xml)

    def test_missing_r13_methods_rejected(self):
        for method in ('R13FunctionalZonesHaveOrchardRowsAndTwoMeadows',
                       'R13MarketFurnitureAndShorelinesAreRenderedInPhone',
                       'R13RejectsInvisibleMarketOrShorelineEquipment'):
            xml=self.metadata()
            for case in xml.findall('.//test-case'):
                if case.get('methodname')==method:case.set('methodname','OldCase')
            with self.assertRaises(AssertionError):check_editmode(xml)

    def test_missing_r12_methods_rejected(self):
        for method in ('R12RejectsFloatingOrMissingContactShadow',
                       'R12GroundTextureNeverOccupiesMeasuredGrass',
                       'R12MarketIsASeparateEarlyLockedPlaceWithAccess'):
            xml=self.metadata()
            for case in xml.findall('.//test-case'):
                if case.get('methodname')==method:case.set('methodname','OldCase')
            with self.assertRaises(AssertionError):check_editmode(xml)

    def test_missing_r11_methods_rejected(self):
        for method in ('R11EveryLockSignHasNumberAndParcel',
                       'R11RejectsOrphanLockSpriteEvenInactiveOrUnreferenced',
                       'R11RejectsLockWithoutVisibleParcelTrace'):
            xml=self.metadata()
            for case in xml.findall('.//test-case'):
                if case.get('methodname')==method:case.set('methodname','OldRegression')
            with self.assertRaises(AssertionError,msg=method):check_editmode(xml)

    def test_missing_r10_methods_rejected(self):
        for method in ('R10SceneHasNoObstacleCostLabels','R10RejectsCostLabelEvenInactiveOrUnreferenced',
                       'R10CoreDistanceLevelsAreStrictlyIncreasing','R10StallRejectsHouseCornerAndDistanceFromWestRoad'):
            xml=self.metadata()
            for case in xml.findall('.//test-case'):
                if case.get('methodname')==method:case.set('methodname','OldRegression')
            with self.assertRaises(AssertionError,msg=method):check_editmode(xml)

    def test_skipped_regression_fails(self):
        xml=self.metadata();xml.find('.//test-case').set('result','Skipped')
        with self.assertRaises(AssertionError):check_editmode(xml)

    def test_missing_regression_fails(self):
        xml=self.metadata();xml.find('.//test-case').set('methodname','WrongMethod')
        with self.assertRaises(AssertionError):check_editmode(xml)


if __name__=='__main__':unittest.main()
