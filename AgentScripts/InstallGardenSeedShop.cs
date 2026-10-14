using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEditor.SceneManagement;

public static class InstallGardenSeedShop
{
 static Color Ink=new Color(.28f,.17f,.09f);
 static RectTransform Panel(string name,Transform parent,Vector2 position,Vector2 size,Color color,float radius=16){var o=new GameObject(name,typeof(RectTransform),typeof(RoundedGardenPanel));o.transform.SetParent(parent,false);var rect=(RectTransform)o.transform;rect.anchoredPosition=position;rect.sizeDelta=size;var image=o.GetComponent<RoundedGardenPanel>();image.color=color;image.radius=radius;image.border=2;image.raycastTarget=false;return rect;}
 static UnityEngine.UI.Text Text(string value,Transform parent,Vector2 position,Vector2 size,int fontSize,Font font){var o=new GameObject(value,typeof(RectTransform),typeof(UnityEngine.UI.Text));o.transform.SetParent(parent,false);var text=o.GetComponent<UnityEngine.UI.Text>();text.text=value;text.font=font;text.fontSize=fontSize;text.color=Ink;text.alignment=TextAnchor.MiddleCenter;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;text.rectTransform.anchoredPosition=position;text.rectTransform.sizeDelta=size;return text;}
 public static string Apply(){
  var garden=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();if(garden.sheet.GetComponent<GardenSeedShop>())throw new Exception("Shop already installed; modify its existing hierarchy");
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);var library=AssetDatabase.LoadAssetAtPath<EmberSpriteLibrary>("Assets/ImportedEmber/EmberLibrary.asset");var records=library.entries.ToList();var sprites=new Sprite[6];
  for(int i=0;i<6;i++){string species=garden.beds[i].rule.id,path="Assets/ImportedEmber/seed-packet-"+species+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
   var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var cap=provider.GetDataProvider<ISpriteFrameEditCapability>();if(cap==null||!cap.GetEditCapability().HasCapability(EEditCapability.EditPivot))throw new Exception("Sprite pivot capability unavailable");var rectangles=provider.GetSpriteRects();foreach(var r in rectangles){r.pivot=new Vector2(.5f,.5f);r.alignment=SpriteAlignment.Center;}provider.SetSpriteRects(rectangles);provider.Apply();importer.SaveAndReimport();sprites[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);records.RemoveAll(r=>r.id=="seed-packet:"+species);records.Add(new ImportedSpriteRecord{id="seed-packet:"+species,source="public/assets/icons/sprite25/seed-"+species+"@2x.webp",sprite=sprites[i]});}
  library.entries=records.ToArray();EditorUtility.SetDirty(library);
  var root=new GameObject("Sklep · karty nasion",typeof(RectTransform));root.transform.SetParent(garden.sheet.transform,false);var rootRect=(RectTransform)root.transform;rootRect.anchorMin=Vector2.zero;rootRect.anchorMax=Vector2.one;rootRect.offsetMin=rootRect.offsetMax=Vector2.zero;
  var shop=garden.sheet.AddComponent<GardenSeedShop>();shop.garden=garden;shop.content=root;shop.cards=new UnityEngine.UI.Button[6];shop.stockLabels=new UnityEngine.UI.Text[6];shop.priceLabels=new UnityEngine.UI.Text[6];shop.priceBadges=new UnityEngine.UI.Image[6];var font=garden.dialogue.font;
  var heading=Panel("Nagłówek sklepu",root.transform,new Vector2(0,220),new Vector2(362,60),new Color(1,.92f,.74f));Text("Sklep z nasionami",heading,Vector2.zero,new Vector2(350,56),28,font);
  for(int i=0;i<6;i++){var card=Panel("Nasiona · "+garden.beds[i].rule.id,root.transform,new Vector2((i%3-1)*153,i<3?90:-98),new Vector2(144,176),new Color(.98f,.94f,.84f));var button=card.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=card.GetComponent<UnityEngine.UI.Image>();button.targetGraphic.raycastTarget=true;card.gameObject.AddComponent<GardenButtonPress>();shop.cards[i]=button;
   Text(garden.beds[i].rule.name.Split(' ')[0],card,new Vector2(0,66),new Vector2(130,28),19,font);
   var icon=new GameObject("Oryginalna saszetka",typeof(RectTransform),typeof(UnityEngine.UI.Image));icon.transform.SetParent(card,false);var image=icon.GetComponent<UnityEngine.UI.Image>();image.sprite=sprites[i];image.preserveAspect=true;image.raycastTarget=false;image.rectTransform.anchoredPosition=new Vector2(0,12);image.rectTransform.sizeDelta=new Vector2(90,84);
   var price=Panel("Cena nasion",card,new Vector2(0,-46),new Vector2(122,36),new Color(.70f,.82f,.46f),12);shop.priceBadges[i]=price.GetComponent<UnityEngine.UI.Image>();shop.priceLabels[i]=Text("Kup",price,Vector2.zero,new Vector2(116,34),18,font);shop.stockLabels[i]=Text("Masz: 0",card,new Vector2(0,-74),new Vector2(132,20),15,font);
  }
  shop.message=Text("Dotknij karty, aby kupić 1 paczkę nasion.",root.transform,new Vector2(0,-220),new Vector2(450,42),16,font);
  var close=garden.sheet.GetComponent<GardenChronicle>();close.focusButton.transform.SetAsLastSibling();var closeButton=garden.sheet.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b!=close.focusButton&&!shop.cards.Contains(b));closeButton.transform.SetAsLastSibling();root.SetActive(false);garden.sheet.SetActive(false);
  PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/UI/SeedShopCards.prefab");PrefabUtility.SaveAsPrefabAsset(garden.sheet,"Assets/Prefabs/UI/HalinaChronicle.prefab");EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "Six original seed cards imported, bound and saved";
 }
}
