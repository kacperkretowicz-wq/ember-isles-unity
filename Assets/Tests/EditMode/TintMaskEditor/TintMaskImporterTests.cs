using System;
using System.Collections.Generic;
using System.IO;
using Ember.TintMask;
using Ember.TintMask.Editor;
using Ember.TintMask.Rendering;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class TintMaskImporterTests
{
    string cache, destination;
    TintMaskImporter.Entry entry;
    [SetUp] public void Setup()
    {
        var id = Guid.NewGuid().ToString("N");
        cache = "Library/T49Tests/" + id; destination = TintMaskImporter.Destination + "/Tests-" + id;
        Directory.CreateDirectory(cache);
        var bytes = new byte[] { 0,0,0,255, 255,0,0,0, 0,128,0,0, 0,0,255,0 };
        File.WriteAllBytes(cache + "/fixture.rgba", bytes);
        entry = new TintMaskImporter.Entry { status="ready", assetId="fixture", cachePath="fixture.rgba", payloadSha256=TintMaskImporter.Hash(bytes), width=2,height=2,stride=8,channels=4,colorSpace="linear-data" };
    }
    [TearDown] public void Cleanup()
    {
        // Back up generated fixtures before deleting only this test's directory.
        if (!Directory.Exists(destination)) return;
        foreach (var file in Directory.GetFiles(destination)) File.Copy(file, cache + "/" + Path.GetFileName(file), true);
        if (File.Exists(destination + ".meta")) File.Copy(destination + ".meta", cache + "/folder.meta", true);
        AssetDatabase.DeleteAsset(destination);
    }
    TintMaskImporter.Row Convert(bool dry=false) => TintMaskImporter.ConvertOne(entry, cache, destination, dry, new Dictionary<string,string>());
    [Test] public void DryRunCreatesNoAssetAndReportsReady()
    {
        var row=Convert(true); Assert.That(row.status,Is.EqualTo("ready")); Assert.That(Directory.Exists(destination),Is.False); Assert.That(row.guid,Is.Null.Or.Empty);
    }
    [Test] public void RepeatedConversionKeepsGuidMetaAndLinearDataBytes()
    {
        var first=Convert(); Assert.That(first.status,Is.EqualTo("imported"),first.error);
        var meta=File.ReadAllBytes(first.path+".meta"); var png=File.ReadAllBytes(first.path);
        var second=Convert(); Assert.That(second.status,Is.EqualTo("duplicate"),second.error);
        Assert.That(second.guid,Is.EqualTo(first.guid)); Assert.That(File.ReadAllBytes(first.path+".meta"),Is.EqualTo(meta));
        Assert.That(File.ReadAllBytes(first.path),Is.EqualTo(png)); Assert.That(TintPng.Decode(png,2,2),Is.EqualTo(File.ReadAllBytes(cache+"/fixture.rgba")));
        TintMaskImporter.ValidateImporter(first.path,2,2);
    }
    [Test] public void WrongSizeRejectedBeforeWritingAnything()
    {
        entry.height=3; var row=Convert(); Assert.That(row.status,Is.EqualTo("blocked")); Assert.That(Directory.Exists(destination),Is.False);
    }
    [Test] public void WrongStrideAndSrgbRejected()
    {
        entry.stride=9; Assert.That(Convert().status,Is.EqualTo("blocked")); entry.stride=8;entry.colorSpace="sRGB"; Assert.That(Convert().status,Is.EqualTo("blocked")); Assert.That(Directory.Exists(destination),Is.False);
    }
    [Test] public void CorruptHashAndTraversalRejected()
    {
        entry.payloadSha256=new string('0',64); Assert.That(Convert().status,Is.EqualTo("blocked"));
        entry.cachePath="../fixture.rgba"; Assert.That(Convert().status,Is.EqualTo("blocked"));
        Assert.That(Directory.Exists(destination),Is.False);
    }
    [Test] public void DuplicateRowsShareOneAssetAndGuid()
    {
        var known=new Dictionary<string,string>(); var first=TintMaskImporter.ConvertOne(entry,cache,destination,false,known);
        entry.assetId="alias"; var second=TintMaskImporter.ConvertOne(entry,cache,destination,false,known);
        Assert.That(second.status,Is.EqualTo("duplicate")); Assert.That(second.guid,Is.EqualTo(first.guid)); Assert.That(Directory.GetFiles(destination,"*.png").Length,Is.EqualTo(1));
    }
    [TestCase("flower")] [TestCase("house")] [TestCase("greenhouse")] [TestCase("stall")]
    public void ShaderMatchesMergedOracleIncludingAlphaAndZeroMask(string family)
    {
        if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) Assert.Ignore("GPU unavailable; CPU/import tests still run in CI");
        var bytes=new byte[]{91,61,46,255, 200,160,130,128, 90,160,70,0, 240,220,210,200};
        var maskBytes=new byte[]{0,0,0,0, 255,100,30,200, 200,0,0,255, 0,0,0,255};
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false,false);source.LoadImage(TintPng.Encode(2,2,bytes));
        var mask=new Texture2D(2,2,TextureFormat.RGBA32,false,true);mask.LoadImage(TintPng.Encode(2,2,maskBytes));
        var sprite=Sprite.Create(source,new Rect(0,0,2,2),Vector2.zero);
        var zones=new[]{"#b46275","#d4ba81","#567d5a","#a06446"};
        var material=TintMaskMaterials.Create(sprite,mask,family,zones);
        Texture2D rendered=null;
        try
        {
            double[] linear=new double[12]; for(int i=0;i<4;i++)for(int c=0;c<3;c++)linear[i*3+c]=TintColor.HexToLinearChannel(zones[i],c);
            var expected=family=="flower"?TintBlend.ApplyFlower(bytes,maskBytes,2,2,zones[0]):TintBlend.ApplyBuilding(family,bytes,maskBytes,2,2,linear,0,null);
            rendered=TintMaskPreview.Render(source,material,2,2); var check=TintMaskPreview.Compare(family,expected,rendered);
            Assert.That(check.alphaErrors,Is.Zero);Assert.That(check.maxRgbError,Is.LessThanOrEqualTo(2));
        }
        finally { if(rendered)UnityEngine.Object.DestroyImmediate(rendered);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(mask); }
    }
}
