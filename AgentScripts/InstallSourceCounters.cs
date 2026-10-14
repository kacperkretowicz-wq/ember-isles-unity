using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class InstallSourceCounters
{
 static RectTransform Capsule(string name,Transform parent,Vector2 position,Vector2 size,Color color){var o=new GameObject(name,typeof(RectTransform),typeof(RoundedGardenPanel));o.transform.SetParent(parent,false);var r=(RectTransform)o.transform;r.anchoredPosition=position;r.sizeDelta=size;var panel=o.GetComponent<RoundedGardenPanel>();panel.color=color;panel.radius=30;panel.border=2.5f;return r;}
 public static string Apply()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
  var g=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  const string file="Assets/ImportedEmber/wisdom-star-outline.png";var importer=(TextureImporter)AssetImporter.GetAtPath(file);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  g.carePointSprite=AssetDatabase.LoadAssetAtPath<Sprite>(file);g.waterIcon=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/original-ui-water.png");g.drainIcon=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/original-ui-care.png");if(!g.drainIcon)g.drainIcon=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/original-ui-harvest.png");
  var top=g.coinsLabel.transform.parent;var coins=top.Find("Monety · kapsuła").GetComponent<RectTransform>();coins.anchoredPosition=new Vector2(-156,0);coins.sizeDelta=new Vector2(176,62);
  var wisdom=top.GetComponentsInChildren<RoundedGardenPanel>(true).Single(p=>p.name=="Woda · kapsuła"||p.name=="Mądrość · kapsuła").GetComponent<RectTransform>();wisdom.name="Mądrość · kapsuła";wisdom.anchoredPosition=new Vector2(6,0);wisdom.sizeDelta=new Vector2(132,62);
  var waterImage=top.GetComponentsInChildren<Image>(true).Single(i=>i.transform.parent==top&&(i.sprite==g.dropSprite||i.sprite==g.carePointSprite));waterImage.sprite=g.carePointSprite;waterImage.rectTransform.anchoredPosition=new Vector2(-31,0);waterImage.rectTransform.sizeDelta=new Vector2(40,40);
  g.coinDestination.anchoredPosition=new Vector2(-210,0);g.coinsLabel.rectTransform.anchoredPosition=new Vector2(-136,0);g.coinsLabel.rectTransform.sizeDelta=new Vector2(90,50);g.waterLabel.rectTransform.anchoredPosition=new Vector2(25,-7);g.waterLabel.rectTransform.sizeDelta=new Vector2(75,35);g.waterLabel.fontSize=26;
  if(!top.Find("Opieka · jednostka licznika")){var o=new GameObject("Opieka · jednostka licznika",typeof(RectTransform),typeof(Text));o.transform.SetParent(top,false);var t=o.GetComponent<Text>();t.font=g.waterLabel.font;t.fontSize=12;t.text="pkt opieki";t.color=g.waterLabel.color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.rectTransform.anchoredPosition=new Vector2(24,19);t.rectTransform.sizeDelta=new Vector2(82,16);}
  var dew=top.Find("Krople Rosy · kapsuła") as RectTransform;if(!dew){dew=Capsule("Krople Rosy · kapsuła",top,new Vector2(123,0),new Vector2(86,62),new Color(.91f,.96f,.89f));dew.SetAsFirstSibling();var icon=new GameObject("Rosa · oryginalna kropla",typeof(RectTransform),typeof(Image));icon.transform.SetParent(dew,false);var ir=(RectTransform)icon.transform;ir.anchoredPosition=new Vector2(-19,0);ir.sizeDelta=new Vector2(34,36);var image=icon.GetComponent<Image>();image.sprite=g.dropSprite;image.preserveAspect=true;image.raycastTarget=false;var label=new GameObject("Rosa · liczba",typeof(RectTransform),typeof(Text));label.transform.SetParent(dew,false);var text=label.GetComponent<Text>();text.font=g.waterLabel.font;text.fontSize=22;text.fontStyle=FontStyle.Bold;text.color=g.waterLabel.color;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;text.rectTransform.anchoredPosition=new Vector2(18,0);text.rectTransform.sizeDelta=new Vector2(44,45);g.dewLabel=text;}
  EditorUtility.SetDirty(g);EditorSceneManager.MarkSceneDirty(g.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
  return "Source counters saved: coins, total Wisdom points (chapter+care legacy ledgers), actual Dew. Finite watering supply no longer represented. Wisdom vector star matches R01 line style; source dew artwork retained.";
 }
}
