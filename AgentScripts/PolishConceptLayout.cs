using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class PolishConceptLayout
{
 public static string Apply(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play first");var g=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();var j=g.journal;
  foreach(var t in j.content.GetComponentsInChildren<Text>(true))t.verticalOverflow=VerticalWrapMode.Overflow;foreach(var b in g.tabs)foreach(var t in b.GetComponentsInChildren<Text>(true))t.verticalOverflow=VerticalWrapMode.Overflow;
  j.heading.resizeTextForBestFit=true;j.heading.resizeTextMinSize=22;j.heading.resizeTextMaxSize=29;
  if(!j.letterScroll){var o=new GameObject("List · przewijanie",typeof(RectTransform),typeof(RectMask2D),typeof(ScrollRect));o.transform.SetParent(j.content.transform,false);var r=(RectTransform)o.transform;r.anchoredPosition=new Vector2(59,109);r.sizeDelta=new Vector2(327,149);var scroll=o.GetComponent<ScrollRect>();j.letterScroll=scroll;scroll.viewport=r;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=25;scroll.inertia=true;var rt=j.letter.rectTransform;rt.SetParent(r,false);rt.anchorMin=new Vector2(0,1);rt.anchorMax=Vector2.one;rt.pivot=new Vector2(.5f,1);rt.anchoredPosition=Vector2.zero;rt.sizeDelta=new Vector2(-8,149);j.letter.fontSize=18;j.letter.alignment=TextAnchor.UpperLeft;j.letter.raycastTarget=true;var fit=j.letter.gameObject.AddComponent<ContentSizeFitter>();fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=rt;}
  for(int i=0;i<j.taskTexts.Length;i++){((RectTransform)j.taskTexts[i].transform.parent).anchoredPosition=new Vector2(0,7-i*43);((RectTransform)j.taskTexts[i].transform.parent).sizeDelta=new Vector2(450,39);}
  j.reward.rectTransform.anchoredPosition=new Vector2(0,-163);
  if(j.progressHint.transform.parent==g.safeArea){var o=new GameObject("Śledzone zadanie · etykieta",typeof(RectTransform),typeof(RoundedGardenPanel));o.transform.SetParent(g.safeArea,false);var r=(RectTransform)o.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(-38,-162);r.sizeDelta=new Vector2(422,31);var img=o.GetComponent<RoundedGardenPanel>();img.color=new Color(.99f,.95f,.84f,.95f);img.radius=14;img.border=1.5f;img.raycastTarget=false;j.progressHint.rectTransform.SetParent(r,false);j.progressHint.rectTransform.anchorMin=j.progressHint.rectTransform.anchorMax=new Vector2(.5f,.5f);j.progressHint.rectTransform.anchoredPosition=Vector2.zero;j.progressHint.rectTransform.sizeDelta=new Vector2(408,30);}
  foreach(var p in g.coinsLabel.transform.parent.GetComponentsInChildren<RoundedGardenPanel>())if(p.name.Contains("kapsuła")){p.radius=30;p.border=2.5f;}
  if(!g.gardenCamera.GetComponent<GardenCameraGesture>())g.gardenCamera.gameObject.AddComponent<GardenCameraGesture>();
  EditorUtility.SetDirty(j);EditorSceneManager.MarkSceneDirty(g.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "Saved readable labels, scrollable letters, four-task spacing, tracked task chip, source pan/pinch contract.";
 }
}
