"""Testy akceptacyjne heurystyk i CLI; uruchamialne przez pytest i unittest."""
import copy
import hashlib
import json
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from Tools.Polish.data import Camera, UnityScene, load_scene, profile, sprite_matrix, project
from Tools.Polish.detectors import ground, repetition, distance_to_segment, segment_rect_distance
from Tools.Polish.palette import lab, delta_e, clusters, palette_distance, compare, masks_for_render
from Tools.Polish.polish import main, validate
from Tools.Polish.visuals import zoom_sheets


def obj(ident='a', pos=(0,0), sprite='same.png'):
    x,y=pos
    return {'id':ident,'position':[x,y],'bounds':[x-1,y,x+1,y+2],
            'pivot':[.5,0],'sprite':sprite,'scale':[1,1],'tint':[1,1,1,1],
            'active':True,'profile':[[x-.5,y],[x,y],[x+.5,y]],
            'footprint':[x-.5,y-.5,x+.5,y+.5],
            'shadow':{'center':[x,y], 'bounds':[x-1,y-.5,x+1,y+.5],'active':True}}


def scene(objects):
    return {'objects':objects,'paths':[], 'terrain':[-100,-100,100,100],
            'camera':Camera((0,0),10,100,100)}


class TempTest(unittest.TestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory();self.path=Path(self.tmp.name)

    def tearDown(self):
        self.tmp.cleanup()

    def json(self, name, value):
        p=self.path/name;p.write_text(json.dumps(value));return p


class ContactTests(TempTest):
    def test_grounded_object_has_no_findings(self):
        self.assertEqual(ground(scene([obj()]))['findings'],[])

    def test_shadow_displaced_is_detected(self):
        o=obj();o['shadow'].update(center=[0,-3],bounds=[-1,-3.5,1,-2.5])
        result=ground(scene([o]))
        self.assertEqual(result['objects'][0]['shadow_center_offset_u'],[0,-3])
        self.assertIn('shadow_detached',[f['rule'] for f in result['findings']])

    def test_alpha_hole_is_not_supported_by_opaque_bounds(self):
        p=self.path/'shadow.png';im=Image.new('RGBA',(20,20),(0,0,0,0))
        ImageDraw.Draw(im).rectangle((0,0,19,3),fill=(0,0,0,255));im.save(p)
        o=obj();o['shadow']={'center':[0,0],'asset':str(p),'matrix':sprite_matrix([0,0],[.5,.5],[20,20],.1).tolist()}
        self.assertEqual(ground(scene([o]))['objects'][0]['shadow_support'],0)

    def test_alpha_contact_detects_support(self):
        p=self.path/'shadow.png';Image.new('RGBA',(20,20),(0,0,0,255)).save(p)
        o=obj();o['shadow']={'center':[0,0],'asset':str(p),'matrix':sprite_matrix([0,0],[.5,.5],[20,20],.1).tolist()}
        self.assertEqual(ground(scene([o]))['objects'][0]['shadow_support'],1)

    def test_missing_shadow_and_high_pivot(self):
        o=obj();o['shadow']=None;o['position']=[0,1]
        self.assertEqual({f['rule'] for f in ground(scene([o]))['findings']},{'shadow_missing','pivot_above_base'})

    def test_shadow_without_alpha_or_bounds_is_unmeasurable(self):
        o=obj();o['shadow']={'center':[0,0],'active':True}
        self.assertIn('shadow_unmeasurable',[f['rule'] for f in ground(scene([o]))['findings']])

    def test_outside_terrain_and_path_contact(self):
        s=scene([obj()]);s['terrain']=[0,0,5,5]
        s['paths']=[{'id':'road','punkty':[[-3,0],[3,0]],'szerokosc_kafelki':1}]
        rules={f['rule'] for f in ground(s)['findings']}
        self.assertIn('outside_terrain',rules);self.assertIn('base_on_path',rules)

    def test_diagonal_path_uses_segment_not_bounding_rectangle(self):
        self.assertAlmostEqual(distance_to_segment([1,0],[0,0],[2,2]),2**-.5)
        s=scene([obj(pos=(.75,-.375))])
        s['paths']=[{'id':'diagonal','punkty':[[0,0],[2,2]],'szerokosc_kafelki':.2}]
        self.assertNotIn('base_on_path',[f['rule'] for f in ground(s)['findings']])

    def test_overlap_and_parent_exemption(self):
        a,b=obj(),obj('b',(.5,0));s=scene([a,b])
        self.assertIn('footprints_overlap',[f['rule'] for f in ground(s)['findings']])
        b['parent']='a'
        self.assertEqual(ground(s)['findings'],[])

    def test_touching_edges_are_not_overlap(self):
        a,b=obj(),obj('b',(2,0))
        self.assertEqual(ground(scene([a,b]))['findings'],[])

    def test_footprint_crossing_path_is_distinct_from_contact(self):
        o=obj(pos=(1,-1));o['footprint']=[-1,-1,1,1]
        s=scene([o]);s['paths']=[{'id':'p','punkty':[[-2,0],[2,0]],'szerokosc_kafelki':.2}]
        rules=[f['rule'] for f in ground(s)['findings']]
        self.assertIn('footprint_on_path',rules);self.assertNotIn('base_on_path',rules)

    def test_segment_rect_distance_avoids_diagonal_bounding_false_positive(self):
        self.assertGreater(segment_rect_distance([0,0],[3,3],[0,2,.5,3]),1)
        self.assertEqual(segment_rect_distance([0,0],[3,3],[1,1,2,2]),0)

    def test_dense_polyline_keeps_contact_detection(self):
        s=scene([obj()]);s['paths']=[{'id':'dense','punkty':[[x/10,0] for x in range(-500,501)],'szerokosc_kafelki':.4}]
        self.assertIn('base_on_path',[f['rule'] for f in ground(s)['findings']])


class RepetitionTests(TempTest):
    def test_radius_and_variant_are_respected(self):
        s=scene([obj(),obj('b',(2,0)),obj('c',(20,0)),obj('d',(1,1))])
        s['objects'][3]['tint']=[.7,1,1,1]
        r=repetition(s,Image.new('RGB',(100,100)),radius=3)
        self.assertEqual([p['ids'] for p in r['identical_neighbours']],[['a','b']])

    def test_different_scale_is_a_variant(self):
        a,b=obj(),obj('b',(1,0));b['scale']=[2,2]
        self.assertEqual(repetition(scene([a,b]),Image.new('RGB',(100,100)))['identical_neighbours'],[])

    def test_sprite_hash_matches_different_filenames(self):
        p=self.path/'one.png';q=self.path/'two.png'
        Image.new('RGB',(10,10),'red').save(p);q.write_bytes(p.read_bytes())
        r=repetition(scene([obj(sprite=str(p)),obj('b',(1,0),str(q))]),Image.new('RGB',(100,100)))
        self.assertEqual(len(r['identical_neighbours']),1)

    def test_translated_group_is_detected(self):
        objects=[obj('a',(0,0),'a'),obj('b',(1,0),'b'),obj('c',(0,1),'c'),
                 obj('d',(10,0),'a'),obj('e',(11,0),'b'),obj('f',(10,1),'c')]
        result=repetition(scene(objects),Image.new('RGB',(100,100)),radius=2)
        self.assertGreaterEqual(len(result['copied_clusters']),1)

    def test_repeated_render_crops_ignore_sprite_id(self):
        a,b=obj('a',(-5,0),'different-a'),obj('b',(5,0),'different-b')
        a['bounds']=[-8,-3,-2,3];b['bounds']=[2,-3,8,3]
        s=scene([a,b]);im=Image.new('RGB',(100,100),'green');draw=ImageDraw.Draw(im)
        for x in [10,60]:
            draw.rectangle((x,35,x+29,64),fill='red');draw.rectangle((x,35,x+14,64),fill='blue')
        result=repetition(s,im,similarity=.99)
        self.assertTrue(any(p['ids']==['a','b'] for p in result['image_pairs']))

    def test_flat_image_has_no_patch_repeats(self):
        r=repetition(scene([]),Image.new('RGB',(100,100),'green'))
        self.assertEqual(r['image_pairs'],[])

    def test_unknown_procedural_sprites_do_not_create_identical_pairs(self):
        r=repetition(scene([obj(sprite=''),obj('b',(1,0),'')]),Image.new('RGB',(100,100)))
        self.assertEqual(r['identical_neighbours'],[])


class PaletteTests(TempTest):
    def test_known_cielab_values(self):
        np.testing.assert_allclose(lab([255,255,255]),[100,0,0],atol=.02)
        np.testing.assert_allclose(lab([255,0,0]),[53.24,80.09,67.20],atol=.03)
        self.assertAlmostEqual(float(delta_e([0,0,0],[255,255,255])),100,places=3)

    def test_palette_identical_distance_zero(self):
        a=clusters(np.array([[255,0,0]]*20+[[0,255,0]]*80))
        self.assertAlmostEqual(palette_distance(a,a),0)
        self.assertAlmostEqual(max(a['weights']),.8)

    def test_empty_category_is_unavailable(self):
        self.assertIsNone(palette_distance(clusters([]),clusters([[100,200,50]])))

    def test_best_reference_and_tint_are_reported(self):
        im=Image.new('RGBA',(20,20),(100,180,60,255))
        good=self.path/'good.png';bad=self.path/'bad.png'
        im.save(good);Image.new('RGB',(20,20),(30,100,20)).save(bad)
        report,_,_=compare(im,[bad,good])
        self.assertEqual(report['groups']['grass']['best_reference'],str(good.resolve()))
        self.assertEqual(report['groups']['grass']['references'][0]['delta_e76'],0)

    def test_transparent_rgb_is_ignored(self):
        im=Image.new('RGBA',(20,20),(255,0,0,0));p=self.path/'ref.png';im.save(p)
        report,_,_=compare(im,[p])
        self.assertTrue(all(not r['render']['pixels'] for r in report['groups'].values()))

    def test_explicit_masks_validate_size_and_overlap(self):
        for g in ['grass','roads','objects']:
            Image.new('L',(20,20),255).save(self.path/(g+'.png'))
        with self.assertRaisesRegex(ValueError,'nachodzą'):
            masks_for_render(np.zeros((20,20,4),np.uint8),None,self.path)

    def test_grey_road_is_segmented_from_geometry(self):
        s=scene([]);s['paths']=[{'id':'p','punkty':[[-2,0],[2,0]],'szerokosc_kafelki':1}]
        im=np.array(Image.new('RGBA',(100,100),(150,150,150,255)))
        masks,method,_=masks_for_render(im,s)
        self.assertTrue(masks['roads'][50,50]);self.assertFalse(masks['roads'][10,10])
        self.assertIn('corridors',method)
        self.assertTrue(np.all(sum(m.astype(int) for m in masks.values())==1))

    def test_tint_is_bounded_and_finite(self):
        ref=self.path/'ref.png';Image.new('RGB',(20,20),(120,190,80)).save(ref)
        r,_,_=compare(Image.new('RGB',(20,20),(50,120,30)),[ref])
        tint=r['groups']['grass']['tint_suggestion']
        self.assertTrue(all(.8<=v<=1.2 for v in tint['rgb_multiplier']))
        self.assertLess(tint['centroid_delta_e_after'],tint['centroid_delta_e_before'])
        Image.new('L',(5,5)).save(self.path/'grass.png')
        with self.assertRaisesRegex(ValueError,'wymiary'):
            masks_for_render(np.zeros((20,20,4),np.uint8),None,self.path)


class DataTests(TempTest):
    def test_camera_coordinates_and_isometric_axes(self):
        c=Camera((1,2),5,100,200)
        self.assertEqual(c.pixel((1,2)),[50,100])
        self.assertEqual(c.pixel((2,3)),[70,80])
        np.testing.assert_allclose(project(2,0),[1,-.5])
        np.testing.assert_allclose(project(2,0,1,.65),[1,-.65])

    def test_alpha_profile_excludes_transparent_padding(self):
        p=self.path/'sprite.png';im=Image.new('RGBA',(10,10));ImageDraw.Draw(im).rectangle((2,1,7,7),fill='red');im.save(p)
        points=profile(p,sprite_matrix((0,0),(.5,0),(10,10),1))
        self.assertEqual(len(points),6)
        self.assertTrue(all(abs(y-2.5)<.001 for x,y in points))

    def test_unity_parent_transform_and_inactive_hierarchy(self):
        p=self.path/'scene.unity'
        p.write_text('''%YAML 1.1
--- !u!1 &1
GameObject:
  m_IsActive: 0
--- !u!4 &2
Transform:
  m_GameObject: {fileID: 1}
  m_LocalPosition: {x: 10, y: 2, z: 0}
  m_LocalScale: {x: 2, y: 2, z: 1}
  m_Father: {fileID: 0}
--- !u!1 &3
GameObject:
  m_IsActive: 1
--- !u!4 &4
Transform:
  m_GameObject: {fileID: 3}
  m_LocalPosition: {x: 3, y: 4, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Father: {fileID: 2}
''')
        m,active=UnityScene(p).transform(4)
        np.testing.assert_allclose(m[:2,2],[16,10]);self.assertFalse(active)

    def test_unity_stripped_scene_fails_explicitly(self):
        p=self.path/'bad.unity';p.write_text('--- !u!4 &2 stripped\nTransform:\n')
        with self.assertRaisesRegex(ValueError,'stripped'):
            UnityScene(p)

    def test_duplicate_and_nonfinite_objects_rejected(self):
        with self.assertRaisesRegex(ValueError,'Powtórzony'):
            validate(scene([obj(),obj()]))
        o=obj();o['bounds'][0]=float('nan')
        with self.assertRaisesRegex(ValueError,'geometria'):
            validate(scene([o]))

    def test_serialized_scene_only_object_and_sprite_transform(self):
        asset=self.path/'house.png';Image.new('RGBA',(10,10),'red').save(asset)
        Path(str(asset)+'.meta').write_text('  spriteMode: 1\n  spritePivot: {x: 0.5, y: 0}\n  spritePixelsToUnits: 10\n')
        plan=self.json('plan.json',{'layout_ogrodu':{'x':0,'y':0,'w':20,'h':20,'obiekty':[]}})
        registry=self.json('reg.json',{'assety':[{'id':'dom','sprite':'house.png','alfa_px':[0,0,9,9],
            'rozmiar_px':[10,10],'pivot':[.5,0],'skala':{'wymiar':'szerokosc','wzgledem_domu':1}}],
            'odniesienie':{'asset':'dom','szerokosc_kafelki':1},'siatka':{'tile_width':1,'tile_height':.5}})
        unity=self.path/'scene.unity';unity.write_text('''--- !u!1 &1
GameObject:
  m_IsActive: 1
--- !u!4 &2
Transform:
  m_GameObject: {fileID: 1}
  m_LocalPosition: {x: 10, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Father: {fileID: 0}
--- !u!114 &3
MonoBehaviour:
  m_GameObject: {fileID: 1}
  m_EditorClassIdentifier: Ember.W2Farm.Runtime::Ember.W2Farm.W2SceneItem
  id: b
  kind: budynek
  registryId: dom
  sourceAsset: house.png
  visual: {fileID: 6}
  footprint:
    x: 2
    y: 3
    width: 1
    height: 2
--- !u!1 &4
GameObject:
  m_IsActive: 1
--- !u!4 &5
Transform:
  m_GameObject: {fileID: 4}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Father: {fileID: 2}
--- !u!212 &6
SpriteRenderer:
  m_GameObject: {fileID: 4}
  m_Enabled: 1
''')
        s=load_scene(self.path,plan,registry,Camera((0,0),10,100,100),unity)
        self.assertEqual(len(s['objects']),1);o=s['objects'][0]
        self.assertEqual(o['position'],[10,0]);self.assertEqual(o['footprint'],[2,3,3,5])
        np.testing.assert_allclose(o['bounds'],[9.5,0,10.5,1]);self.assertTrue(o['active'])

    def test_w1_procedural_measured_bounds_are_kept(self):
        plan=self.json('p.json',{'layout_ogrodu':{'x':0,'y':0,'w':20,'h':20,
            'obiekty':[{'id':'lot','typ':'odblokowanie','x':1,'y':1,'w':2,'h':2}]}})
        reg=self.json('r.json',{'assety':[{'id':'house','alfa_px':[0,0,9,9]}],
            'odniesienie':{'asset':'house','szerokosc_kafelki':1},'siatka':{'tile_width':1,'tile_height':.65}})
        measured=self.json('m.json',{'kadr_start':{'srodek':[0,0],'ortho':10},
            'obiekty':[{'Id':'lot','px':[540,1170],'bounds_px':[530,1160,20,20],'ShadowAlpha':0}]})
        s=load_scene(self.path,plan,reg,Camera((0,0),10,1080,2340),measurements=measured)
        self.assertEqual(s['objects'][0]['position'],[0,0]);self.assertTrue(s['objects'][0]['active'])


class OutputTests(TempTest):
    def test_zoom_covers_all_pixels_including_uneven_edges(self):
        im=Image.new('RGB',(73,91),'red')
        frames=zoom_sheets(im,im,self.path,32)
        counts=np.zeros((91,73),int)
        for tile in frames['tiles']:
            l,t,r,b=tile['rect_px'];counts[t:b,l:r]+=1
        self.assertTrue(np.all(counts==1));self.assertEqual(frames['zooms'],[2,3])
        self.assertTrue(all((self.path/p).is_file() for p in frames['pages']))
        with Image.open(self.path/'zoom-3x/page-01.png') as sheet:
            self.assertEqual(sheet.width,32*3*3)

    def test_cli_end_to_end_and_refuses_overwrite(self):
        render=self.path/'telefon.png';ref=self.path/'ref.png';out=self.path/'wynik-żółty'
        Image.new('RGB',(64,96),'#8cbb72').save(render);ref.write_bytes(render.read_bytes())
        s=scene([obj()]);s['camera']={'center':[0,0],'ortho':10}
        data=self.json('scene.json',s);before=hashlib.sha256(render.read_bytes()).hexdigest()
        args=['--scene','W2','--render',str(render),'--out',str(out),'--data',str(data),'--reference',str(ref),'--tile','32']
        self.assertEqual(main(args),0)
        for name in ['ground.json','repetition.json','palette.json','frames.json','manifest.json','scene-data.json',
                     'ground-mask.png','repetition-heatmap.png','palette-heatmap.png','annotated.png','palette-strips.png','contact-sheet.png']:
            self.assertTrue((out/name).is_file(),name)
        manifest=json.loads((out/'manifest.json').read_text())
        self.assertFalse(manifest['unity_started']);self.assertEqual(manifest['status'],'REVIEW_REQUIRED')
        self.assertEqual(before,hashlib.sha256(render.read_bytes()).hexdigest())
        with self.assertRaises(SystemExit) as error:main(args)
        self.assertEqual(error.exception.code,2)

    def test_direct_script_help_from_another_directory(self):
        cli=Path(__file__).resolve().parents[1]/'polish.py'
        r=subprocess.run([sys.executable,str(cli),'--help'],cwd=self.path,capture_output=True,text=True)
        self.assertEqual(r.returncode,0);self.assertIn('--render',r.stdout)

    def test_invalid_cli_parameters_fail_without_output(self):
        for extra in [['--radius','nan'],['--contact-tolerance','-1']]:
            with self.assertRaises(SystemExit) as error:
                main(['--scene','W2','--render','none.png','--out',str(self.path/'bad'),*extra])
            self.assertEqual(error.exception.code,2)
        self.assertFalse((self.path/'bad').exists())

    def test_changed_input_aborts_publication(self):
        render=self.path/'r.png';ref=self.path/'ref.png';out=self.path/'out'
        Image.new('RGB',(32,32),'green').save(render);ref.write_bytes(render.read_bytes())
        s=scene([]);s['camera']={'center':[0,0],'ortho':10};data=self.json('s.json',s)
        def concurrent_edit(*args,**kwargs):
            result=compare(*args,**kwargs)
            Image.new('RGB',(32,32),'red').save(render)
            return result
        with patch('Tools.Polish.polish.compare',side_effect=concurrent_edit):
            with self.assertRaises(SystemExit) as error:
                main(['--scene','W2','--render',str(render),'--out',str(out),'--data',str(data),'--reference',str(ref),'--tile','32'])
        self.assertEqual(error.exception.code,2);self.assertFalse(out.exists())


if __name__=='__main__':
    unittest.main()
