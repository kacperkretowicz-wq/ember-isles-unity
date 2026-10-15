using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class AssetRegistryTests
{
    static AssetRegistry Real()=>AssetRegistry.Parse(File.ReadAllText(AssetRegistry.DefaultPath));
    static PlanObject Obj(string id,string type,string asset=null,string registry=null)=>new PlanObject { Id=id,Type=type,Asset=asset,Registry=registry,X=0,Y=0,W=1,H=1,Feet=new Point(.5,.5) };

    // Minimal registry: house reference + one approved and one conditional world sprite, one icon.
    public const string Mini="{\"schema_version\":1,\"siatka\":{\"tile_width\":1,\"tile_height\":0.65},\"odniesienie\":{\"asset\":\"dom\",\"szerokosc_kafelki\":4.4},"+
        "\"wzorce_ikon\":[\"Assets/ImportedEmber/Inbox/Icons/\"],\"assety\":["+
        "{\"id\":\"dom\",\"sprite\":\"Assets/ImportedEmber/Inbox/House/whole_2x-fdcd8e9f8f5e.png\",\"rola\":\"swiat\",\"do_sceny\":true,\"status\":\"zatwierdzony\",\"zrodlo_statusu\":\"test\",\"typy\":[\"budynek\"],\"rozmiar_px\":[504,450],\"alfa_px\":[4,4,499,445],\"skala\":{\"wymiar\":\"szerokosc\",\"wzgledem_domu\":1.0},\"pivot\":[0.481,0.361],\"kotwica\":\"srodek_podstawy\",\"podstawa\":[4,4],\"cien\":{\"tryb\":\"podstawa\"}},"+
        "{\"id\":\"rama\",\"sprite\":\"Assets/ImportedEmber/bed-frame.png\",\"rola\":\"swiat\",\"do_sceny\":true,\"status\":\"zatwierdzony\",\"zrodlo_statusu\":\"test\",\"typy\":[\"grzadka\"],\"rozmiar_px\":[208,160],\"alfa_px\":[4,4,203,155],\"skala\":{\"wymiar\":\"szerokosc\",\"wzgledem_domu\":0.4545},\"pivot\":[0.5,0.4375],\"kotwica\":\"srodek_podstawy\",\"podstawa\":[2,2],\"cien\":{\"tryb\":\"podstawa\"}},"+
        "{\"id\":\"stragan\",\"sprite\":\"Assets/ImportedEmber/estate_stall.png\",\"rola\":\"swiat\",\"do_sceny\":true,\"status\":\"warunkowy\",\"zrodlo_statusu\":\"test\",\"typy\":[\"budynek\"],\"rozmiar_px\":[460,380],\"alfa_px\":[4,4,455,375],\"skala\":{\"wymiar\":\"szerokosc\",\"wzgledem_domu\":0.41},\"pivot\":[0.533,0.184],\"kotwica\":\"srodek_podstawy\",\"podstawa\":[2,1.2]},"+
        "{\"id\":\"ikona\",\"sprite\":\"Assets/ImportedEmber/Inbox/Icons/stall-world_2x-0294ad44c7da.png\",\"rola\":\"ikona\",\"do_sceny\":false,\"status\":\"odrzucony\",\"zrodlo_statusu\":\"test\"}]}";

    [Test] public void RealRegistryParsesAndEveryWorldSpriteExists()
    {
        var r=Real();
        Assert.That(r.TileHeight/r.TileWidth,Is.EqualTo(.65).Within(.001));
        foreach(var e in r.Entries.Where(e=>e.IsSprite)) Assert.That(File.Exists(e.Sprite),e.Id+" "+e.Sprite);
        foreach(var e in r.Entries.Where(e=>e.Role=="swiat"&&e.InScene&&e.IsSprite))
            Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>(e.Sprite),Is.Not.Null,"Not imported as Sprite: "+e.Sprite);
    }
    [Test] public void StallIs041HouseWidthAndBasiaIs038HouseHeight()
    {
        var r=Real();
        Assert.That(r.VisibleWidth(r.Get("stragan"))/r.HouseWidth,Is.EqualTo(.41).Within(1e-6));
        Assert.That(r.VisibleHeight(r.Get("basia"))/r.HouseHeight,Is.EqualTo(.38).Within(1e-6));
        Assert.That(r.VisibleWidth(r.Get("grzadka-rama")),Is.EqualTo(2.0).Within(.01),"bed 2x2 must span 2 tiles: house = 2.2 beds");
        // Soil shares the frame canvas, so its world scale equals the frame's.
        Assert.That(r.UnitsPerPixel(r.Get("grzadka-ziemia")),Is.EqualTo(r.UnitsPerPixel(r.Get("grzadka-rama"))));
    }
    [Test] public void IconsAreNeverSceneObjects()
    {
        var r=Real();
        Assert.That(r.Entries.Where(e=>e.Role=="ikona").All(e=>!e.InScene),Is.True);
        var icon=r.Resolve(Obj("G03","budynek","Assets/ImportedEmber/Inbox/Icons/stall-world_2x-0294ad44c7da.png"),AssetGate.GeometryW1);
        Assert.That(icon.Ok,Is.False); StringAssert.Contains("L10",icon.Error);
        var anyIcon=r.Resolve(Obj("X","budynek","Assets/ImportedEmber/Inbox/UI/panel-wood-35c364004a89.png"),AssetGate.GeometryW1);
        Assert.That(anyIcon.Ok,Is.False,"path prefix rule covers icons missing from the registry");
    }
    [Test] public void UnknownRejectedAndConditionalAssetsAreGated()
    {
        var r=AssetRegistry.Parse(Mini);
        Assert.That(r.Resolve(Obj("X","budynek","Assets/ImportedEmber/nope.png"),AssetGate.GeometryW1).Ok,Is.False);
        var stallFinal=r.Resolve(Obj("G03","budynek","Assets/ImportedEmber/estate_stall.png"),AssetGate.Final);
        Assert.That(stallFinal.Ok,Is.False);
        var stallW1=r.Resolve(Obj("G03","budynek","Assets/ImportedEmber/estate_stall.png"),AssetGate.GeometryW1);
        Assert.That(stallW1.Ok,Is.True); Assert.That(stallW1.Warning,Does.Contain("warunkowy"));
        Assert.That(r.Resolve(Obj("A01","budynek","Assets/ImportedEmber/bed-frame.png"),AssetGate.Final).Ok,Is.False,"asset type must match plan type");
        Assert.That(r.Resolve(Obj("A01","grzadka","Assets/ImportedEmber/bed-frame.png"),AssetGate.Final).Ok,Is.True);
    }
    [Test] public void MalformedRegistriesAreRejected()
    {
        Assert.Throws<FormatException>(()=>AssetRegistry.Parse(Mini.Replace("\"id\":\"rama\"","\"id\":\"dom\"")));
        Assert.Throws<FormatException>(()=>AssetRegistry.Parse(Mini.Replace("\"rola\":\"ikona\",\"do_sceny\":false","\"rola\":\"ikona\",\"do_sceny\":true")));
        Assert.Throws<FormatException>(()=>AssetRegistry.Parse(Mini.Replace("[4,4,203,155]","[4,4,260,155]")));
        Assert.Throws<FormatException>(()=>AssetRegistry.Parse(Mini.Replace("\"zrodlo_statusu\":\"test\",\"typy\":[\"grzadka\"]","\"typy\":[\"grzadka\"]")));
        Assert.Throws<FormatException>(()=>AssetRegistry.Parse(Mini.Replace("\"wzgledem_domu\":0.41","\"wzgledem_domu\":-1")));
    }
    [Test] public void RealPlanStartObjectsResolveForW1Geometry()
    {
        var r=Real(); var plan=ScenePlan.Parse(File.ReadAllText(PlanSceneBuilder.Example));
        var errors=plan.Objects.Where(o=>o.Draw).Select(o=>r.Resolve(o,AssetGate.GeometryW1)).Where(x=>!x.Ok).Select(x=>x.Error).ToList();
        Assert.That(errors,Is.Empty,string.Join("\n",errors));
    }

    const string Plan="{\"schema_version\":2,\"zatwierdzenie\":{\"apply_allowed\":true},\"layout_ogrodu\":{\"obiekty\":[{\"id\":\"G01\",\"typ\":\"budynek\",\"x\":0,\"y\":0,\"w\":4,\"h\":4,\"asset\":\"Assets/ImportedEmber/Inbox/House/whole_2x-fdcd8e9f8f5e.png\"},{\"id\":\"G03\",\"typ\":\"budynek\",\"x\":6,\"y\":0,\"w\":3,\"h\":2,\"asset\":\"Assets/ImportedEmber/estate_stall.png\"}],\"sciezki\":[]}}";
    static PlanGridSettings Settings() { var s=ScriptableObject.CreateInstance<PlanGridSettings>(); s.calibrated=true; s.tileWidth=1; s.tileHeight=.65f; return s; }

    [Test] public void BuildRefusesConditionalAssetInFinalGateAndChangesNothing()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); var settings=Settings();
        try
        {
            var ex=Assert.Throws<InvalidOperationException>(()=>PlanSceneBuilder.Build(ScenePlan.Parse(Plan),settings,AssetRegistry.Parse(Mini),new PlanBuildOptions()));
            StringAssert.Contains("G03",ex.Message);
            Assert.That(scene.GetRootGameObjects().Any(g=>g.GetComponent<GeneratedPlanRoot>()),Is.False);
        }
        finally { UnityEngine.Object.DestroyImmediate(settings); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    }
    [Test] public void BuildTakesScaleOnlyFromRegistry()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); var settings=Settings();
        try
        {
            // Plan footprint 3x2 for the stall must not change its size: width stays 0.41 of the house.
            var options=new PlanBuildOptions { Gate=AssetGate.GeometryW1 };
            var result=PlanSceneBuilder.Build(ScenePlan.Parse(Plan),settings,AssetRegistry.Parse(Mini),options);
            var house=result.Objects.Single(o=>o.Id=="G01"); var stall=result.Objects.Single(o=>o.Id=="G03");
            Assert.That(stall.Visual.size.x/house.Visual.size.x,Is.EqualTo(.41).Within(.02));
            Assert.That(house.Visual.size.x,Is.EqualTo(4.4).Within(.05));
            Assert.That(options.Warnings.Count,Is.EqualTo(1));
            Assert.That(house.ShadowAlpha,Is.InRange(.12f,.28f));
            Assert.That(house.ShadowSize.y,Is.GreaterThanOrEqualTo(.12f));
        }
        finally { UnityEngine.Object.DestroyImmediate(settings); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    }
    [Test] public void BuildRejectsGridDifferentFromRegistry()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); var settings=Settings(); settings.tileHeight=.5f;
        try { Assert.Throws<InvalidOperationException>(()=>PlanSceneBuilder.Build(ScenePlan.Parse(Plan),settings,AssetRegistry.Parse(Mini),new PlanBuildOptions { Gate=AssetGate.GeometryW1 })); }
        finally { UnityEngine.Object.DestroyImmediate(settings); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    }
}
