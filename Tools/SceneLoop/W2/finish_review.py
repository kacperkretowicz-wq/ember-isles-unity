#!/usr/bin/env python3
"""Reject missing/failed Unity evidence; compare only newly rendered artifacts."""
import argparse
import json
from pathlib import Path
import xml.etree.ElementTree as ET
from PIL import Image, ImageChops, ImageDraw
from prepare import ROOT, read, write


# r7 editmode.xml: reload == cold no-operation noise (1 px, 1/255 at
# [537,1338]); warm pair identical. Warm-up alone still failed reload.
# Match the EditMode RGBA limit; this PNG gate measures RGB. Both caps apply.
MAX_CHANNEL_DELTA=2
CHANGED_PIXEL_DENOMINATOR=10000  # 0.01%; at 1080x2340 at most 252 pixels.


def compare(left,right,path):
    a=Image.open(left).convert('RGB');b=Image.open(right).convert('RGB')
    height=1200
    a=a.resize((round(a.width*height/a.height),height));b=b.resize((round(b.width*height/b.height),height))
    image=Image.new('RGB',(a.width+b.width+12,height+40),'#F5EEDC')
    image.paste(a,(0,40));image.paste(b,(a.width+12,40));d=ImageDraw.Draw(image)
    d.text((10,10),'W2 — Unity',fill='#5C3D2E');d.text((a.width+22,10),'Wzorzec — '+right.name,fill='#5C3D2E')
    image.save(path)


def check_editmode(xml):
    assert xml.attrib.get('result')=='Passed' and int(xml.attrib.get('failed',0))==0,xml.attrib
    assert int(xml.attrib.get('total',0))>=81,xml.attrib
    cases=xml.findall(".//test-suite[@type='TestFixture'][@name='W2FarmGeneratorTests']//test-case")
    assert len(cases)>=81 and all(c.attrib.get('result')=='Passed' for c in cases),'Brak pełnego odbioru testów W2 r16'
    methods={c.attrib.get('methodname') for c in cases}
    assert {'UntitledInputIsRejectedWithoutSavingClosingOrReplacingIt',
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
            'R15RejectsConfettiScale','R15RejectsEmptyInterior','R15RejectsUnlockedSecondStall','R16LandscapeGeometryPasses','R16RejectsPavingAgainstParcelTen',
            'R16RejectsSolitaryMeadowPawns','R16RejectsBareShoreline','R16RejectsActiveApiaryAndWrongDistanceLevel','R16ApiaryIsDormantInBuiltScene'}<=methods,methods


def check_render_identity(out):
    a=Image.open(out/'telefon.png').convert('RGB')
    assert a.size==(1080,2340),'Nieprawidłowy rozmiar telefonu'
    comparisons={}
    for stage in ('saved','reload','prefab'):
        b=Image.open(out/f'telefon-{stage}.png').convert('RGB')
        assert b.size==a.size,f'Nieprawidłowy rozmiar {stage}'
        difference=ImageChops.difference(a,b)
        pixels=sum(pixel!=(0,0,0) for pixel in difference.getdata())
        delta=max(hi for lo,hi in difference.getextrema())
        comparisons[stage]={'equal':pixels==0,'changed_pixels':pixels,
                            'max_channel_delta':delta,
                            'within_tolerance':delta<=MAX_CHANNEL_DELTA and pixels*CHANGED_PIXEL_DENOMINATOR<=a.width*a.height}
    write(out/'reload-pixels.json',comparisons)
    assert all(c['within_tolerance'] for c in comparisons.values()),f'Reload zmienił render ponad 2/255 na 0.01% pikseli: {comparisons}'
    return comparisons


def main():
    parser=argparse.ArgumentParser();parser.add_argument('out',type=Path);out=parser.parse_args().out
    xml=ET.parse(out/'editmode.xml').getroot()
    check_editmode(xml)
    for name in ('LayoutValidator.json','reload.json','wynik-unity.json','gestosc.json'):
        assert read(out/name)['pass'],name
    visibility=read(out/'stragan-widocznosc.json')
    assert visibility['inFrame'] and visibility['westOfHouse'] and visibility['obscuredPixels']==0 and visibility['opaquePixels']>100,visibility
    reload=read(out/'reload.json')
    assert reload['numbers']==reload['prefabNumbers']==21,reload
    assert reload['costs']==reload['prefabCosts']==0,reload
    states=[reload[key] for key in ('beforeCamera','savedCamera','reloadedCamera','prefabCamera')]
    assert all(state==states[0] for state in states),states
    assert states[0]['sortMode']=='CustomAxis' and states[0]['sortAxis']==[0,1,0],states
    comparisons=check_render_identity(out)
    assert Image.open(out/'calosc.png').size==(1080,2340)
    refs=[ROOT/'Tools/SceneLoop/W2/Source/telefon-r7.png',ROOT/'Docs/Plan/Architektura_mapy_v3/makieta-v3-mapa-oddalona.png',ROOT/'Docs/Plan/Referencje/T52/07-owner-ref.jpg']
    for i,ref in enumerate(refs,1):compare(out/'telefon.png',ref,out/f'compare-{i:02}.png')
    write(out/'odbior-automat.json',{'pass':True,'editmode':dict(xml.attrib),'visibility':visibility,
        'reload_pixels_equal':all(c['equal'] for c in comparisons.values()),'reload_pixels_within_tolerance':True,
        'pixel_tolerance':{'max_channel_delta':MAX_CHANNEL_DELTA,'max_changed_pixel_fraction':1/CHANGED_PIXEL_DENOMINATOR},
        'pixel_comparisons':comparisons,'visualAcceptance':'WYMAGA OCENY KOORDYNATORA; automat nie ocenia wyglądu'})
    (out/'CHECKLISTA.md').write_text('''# W2 — odbiór batch

- PASS: EditMode, LayoutValidator, stragan na zachodzie i wszystkie jego piksele widoczne.
- PASS: 20 zamkniętych obrysów w pełnym kadrze; poziomy rosnące z odległością w kratkach od środka rdzenia; 24 miejsca rabat, 50 przeszkód r8 z kosztem wyłącznie w danych; 6/36/stół zachowane.
- PASS: stały telefon, Całość, zapis sceny i prefabu; po rozgrzewce różnica <=2/255 na <=0,01% pikseli (maks. 252), uzasadnienie: zimna para bez operacji w odbior-r7-render/editmode.xml. Dokładna równość osobno w reload-pixels.json.
- PASS: pusta trawa 45–60% w pełnym telefonie, bez cieni, tintów i tekstu.
- DO OCENY: naturalność gajów i asymetria dróg na PNG, czytelność tabliczek, kontakt/miękkość cieni.
- DO OCENY: porównania stylu do r7/OWN/v3; W2 ma własny układ i skalę z r7.
- NIE ODEBRANO: UI, mechanika odblokowań, ekonomia i wydajność telefonu poza zakresem budowy.
''')
    print('Odbiór automatyczny W2: 0 FAIL. Obraz pozostaje do oceny koordynatora.')


if __name__=='__main__':main()
