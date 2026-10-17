import copy
import sys
import unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from prepare import DATA,read
from quality_r16 import inspect,components,polygon_distance


class R16Tests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plan=read(DATA/'w2.plan.json');cls.registry=read(DATA/'w2.registry.json')

    def rejected(self,mutate,rule):
        plan=copy.deepcopy(self.plan);mutate(plan)
        self.assertIn(rule,{f['rule'] for f in inspect(plan,self.registry)})

    def test_current_layout(self):
        self.assertEqual(inspect(self.plan,self.registry),[])

    def test_phone_margin_rejects_original_r16b_shrub(self):
        self.rejected(lambda p:next(o for o in p['layout_ogrodu']['obiekty']
            if o['id']=='R16-LAKA-N-krzew-1').update(x=-51.68512,y=-44.59218),'r16_wyposazenie_kadr')

    def test_equipment_full_alpha_margin_at_each_phone_edge(self):
        from prepare import visual_box,inverse
        entries={e['id']:e for e in self.registry['assety']}
        frame=self.plan['definicja_kadru']['granice_rzutowane_XY_u'];k=1080/(frame[2]-frame[0])
        for edge in range(4):
            for margin in (23,25):
                with self.subTest(edge=edge,margin=margin):
                    plan=copy.deepcopy(self.plan)
                    o=next(o for o in plan['layout_ogrodu']['obiekty'] if o['id']=='R16-LAKA-N-krzew-1')
                    a,b,c,d=visual_box(o,entries)
                    # Center the other axis so this probes one edge at a time,
                    # even when run against the original broken plan.
                    cx=(frame[0]+frame[2]-a-c)/2;cy=(-frame[1]-frame[3]-b-d)/2
                    dx,dy=[(frame[0]+margin/k-a,cy),(cx,-frame[1]-margin/k-d),
                           (frame[2]-margin/k-c,cy),(cx,-frame[3]+margin/k-b)][edge]
                    x,y=inverse((dx,dy));o['x']+=x;o['y']+=y
                    failures=[f for f in inspect(plan,self.registry)
                              if f['rule']=='r16_wyposazenie_kadr' and o['id'] in f['detail']]
                    self.assertEqual(bool(failures),margin<24)

    def test_generated_apiary_has_unobstructed_approach(self):
        from layout_r16 import apiary
        from layout_r12 import ground_box, box
        entries={e['id']:copy.deepcopy(e) for e in self.registry['assety']}
        hive=copy.deepcopy(next(o for o in self.plan['layout_ogrodu']['obiekty'] if o['id']=='R16-pasieka'))
        lot={'id':'X7-14','typ':'odblokowanie','x':30,'y':30,'w':6,'h':6,
             'sloty':[],'znacznik':'X7-14-lock','poziom_propozycja_W7':15}
        trunk={'id':'trunk','punkty':[[28,28],[28,38]],'szerokosc_kafelki':.5}
        plan={'layout_ogrodu':{'obiekty':[lot],'sciezki':[trunk]},
              'definicja_kadru':copy.deepcopy(self.plan['definicja_kadru'])}
        def at(o,q):
            o.update(x=q[0]-o['w']/2,y=q[1]-o['h']/2)
            return o
        apiary(plan,entries,lambda *args:copy.deepcopy(hive),at,None,None,
               lambda *args,**kwargs:True,plan['layout_ogrodu']['obiekty'].append)
        path=plan['layout_ogrodu']['sciezki'][-1];o=plan['layout_ogrodu']['obiekty'][-1]
        self.assertEqual(path['punkty'][-1],o['podejscie'])
        self.assertEqual(path['punkty'][0][0],28)
        self.assertGreater(len(path['punkty']),1)
        # Independent segment/rectangle check, including the router's clearance.
        margin=path['szerokosc_kafelki']/2+.075
        for rect in [box(o),ground_box(o,entries)]:
            x0,y0,x1,y1=rect
            for a,b in zip(path['punkty'],path['punkty'][1:]):
                self.assertFalse(min(a[0],b[0])<x1+margin and max(a[0],b[0])>x0-margin and
                                 min(a[1],b[1])<y1+margin and max(a[1],b[1])>y0-margin)

    def test_separated_pawns(self):
        def mutate(p):
            flowers=[o for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')=='laka_kwiatowa' and o.get('strefa')=='LAKA-N']
            for i,o in enumerate(flowers):o.update(x=i*4,y=0)
        self.rejected(mutate,'r16_kepy_3_7')

    def test_sign_inside_paving(self):
        def mutate(p):next(o for o in p['layout_ogrodu']['obiekty'] if o['id']=='X7-09-lock').update(x=-10,y=-2)
        self.rejected(mutate,'r16_targ_odstep')

    def test_missing_banks(self):
        self.rejected(lambda p:[o.update(rola_slotu='dekoracja') for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu')=='kamien_stawu'],'r16_staw_obie_strony')

    def test_active_or_low_level_hive(self):
        for changes in [dict(aktywny_w_starcie=True),dict(od_poziomu=2)]:
            self.rejected(lambda p:next(o for o in p['layout_ogrodu']['obiekty'] if o['id']=='R16-pasieka').update(**changes),'r16_miejsce_blokada')

    def test_missing_grass_and_shrubs(self):
        self.rejected(lambda p:[o.update(rola_slotu='dekoracja') for o in p['layout_ogrodu']['obiekty'] if o.get('rola_slotu') in ('podszyt_laki','krzew_kwitnacy_laki')],'r16_drobne_krzewy')

    def test_distance_and_groups_ignore_labels(self):
        self.assertEqual(polygon_distance([[0,0],[2,0],[2,2],[0,2]],[[3,0],[4,0],[4,1],[3,1]]),1)
        self.assertEqual(sorted(map(len,components([(0,0),(15,0),(30,0),(100,0),(115,0),(130,0)]))),[3,3])


if __name__=='__main__':unittest.main()
