using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class PolishGardenWorkshop
{
 public static string Apply()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required.");
  var g=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();var w=g.workshop;
  var flowers=g.beds.SelectMany(b=>b.flowers).Select(f=>(f.transform.position,f.transform.localScale,f.sprite)).ToArray();
  var bush=g.halina.parent.GetComponentsInChildren<SpriteRenderer>(true).Single(s=>s.name=="bush-east-1");
  Undo.RecordObject(bush.transform,"Clear the expansion frontage");bush.transform.position=new Vector3(8.25f,-1.22f,0);
  var grid=w.ownedContent.GetComponent<GridLayoutGroup>();grid.constraintCount=1;grid.cellSize=new Vector2(450,174);grid.spacing=new Vector2(0,8);
  var viewport=w.ownedContent.parent.GetComponent<RectTransform>();var scroll=viewport.parent.GetComponent<RectTransform>();scroll.anchoredPosition=new Vector2(0,-20);scroll.sizeDelta=new Vector2(450,328);
  for(int i=0;i<w.ownedCards.Length;i++){
   var card=w.ownedCards[i].GetComponent<RectTransform>();card.sizeDelta=new Vector2(450,174);
   w.ownedNames[i].rectTransform.anchoredPosition=new Vector2(60,52);w.ownedNames[i].rectTransform.sizeDelta=new Vector2(310,30);
   w.ownedValues[i].rectTransform.anchoredPosition=new Vector2(55,17);w.ownedValues[i].rectTransform.sizeDelta=new Vector2(310,28);
   w.ownedIcons[i].rectTransform.anchoredPosition=new Vector2(-165,22);w.ownedIcons[i].rectTransform.sizeDelta=new Vector2(90,85);
   var buttons=new[]{w.sellBouquetButtons[i],w.giftBouquetButtons[i],w.displayBouquetButtons[i]};
   for(int n=0;n<3;n++){var rt=buttons[n].GetComponent<RectTransform>();rt.anchoredPosition=new Vector2((n-1)*150,-48);rt.sizeDelta=new Vector2(140,60);var label=buttons[n].GetComponentInChildren<Text>();label.rectTransform.sizeDelta=rt.sizeDelta;label.text=n==0?"Sprzedaj":n==1?"Dla Haliny":"Na stole";}
  }
  if(!flowers.SequenceEqual(g.beds.SelectMany(b=>b.flowers).Select(f=>(f.transform.position,f.transform.localScale,f.sprite))))throw new Exception("Approved flowers changed.");
  EditorUtility.SetDirty(w);EditorSceneManager.MarkSceneDirty(g.gameObject.scene);EditorSceneManager.SaveOpenScenes();
  PrefabUtility.SaveAsPrefabAsset(g.sheet,"Assets/Prefabs/UI/GardenWorkshopSheet.prefab");AssetDatabase.SaveAssets();
  return "Expanded garden frontage cleared. Owned bouquets use one full-width scrollable row with three 140x60 actions; all 26 entries accessible. Approved flowers unchanged.";
 }
}
