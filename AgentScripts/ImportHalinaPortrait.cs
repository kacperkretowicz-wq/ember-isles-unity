using UnityEngine;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.Linq;
public static class ImportHalinaPortrait
{
 public static string Main(){
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  string path="Assets/ImportedEmber/HalinaR01.jpg";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
  importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=100;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
  var cap=provider.GetDataProvider<ISpriteFrameEditCapability>();if(cap==null||!cap.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite)||!cap.GetEditCapability().HasCapability(EEditCapability.EditPivot))throw new Exception("Sprite rectangle capabilities unavailable");
  var id=GUID.Generate();var rect=new SpriteRect{name="Halina · oryginalny portret R01",rect=new Rect(82,1376-325-216,212,216),alignment=SpriteAlignment.Center,pivot=new Vector2(.5f,.5f),spriteID=id};
  provider.SetSpriteRects(new[]{rect});var names=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();names.SetNameFileIdPairs(new[]{new SpriteNameFileIdPair(rect.name,id)});provider.Apply();importer.SaveAndReimport();
  var sprite=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();var g=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();g.sheetPortrait.sprite=sprite;g.sheetPortrait.rectTransform.anchoredPosition=new Vector2(-145,72);g.sheetPortrait.rectTransform.sizeDelta=new Vector2(142,144);g.dialogue.rectTransform.anchoredPosition=new Vector2(70,15);g.dialogue.rectTransform.sizeDelta=new Vector2(290,310);g.dialogue.fontSize=24;
  EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return "Original R01 portrait framed with the same 82 325 212 216 rectangle used by letterIllustrations.js";
 }
}
