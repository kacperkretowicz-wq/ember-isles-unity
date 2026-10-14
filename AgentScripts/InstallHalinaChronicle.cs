using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class InstallHalinaChronicle
{
 static Color Ink=new Color(.28f,.17f,.09f);
 static RectTransform Panel(string name,Transform parent,Vector2 position,Vector2 size,Color color,float radius=18,float border=2){var obj=new GameObject(name,typeof(RectTransform),typeof(RoundedGardenPanel));obj.transform.SetParent(parent,false);var rect=(RectTransform)obj.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;var image=obj.GetComponent<RoundedGardenPanel>();image.color=color;image.radius=radius;image.border=border;image.raycastTarget=false;return rect;}
 static UnityEngine.UI.Text Label(string value,Transform parent,Vector2 position,Vector2 size,int fontSize,Font font){var obj=new GameObject(value,typeof(RectTransform),typeof(UnityEngine.UI.Text));obj.transform.SetParent(parent,false);var text=obj.GetComponent<UnityEngine.UI.Text>();text.font=font;text.fontSize=fontSize;text.color=Ink;text.alignment=TextAnchor.MiddleCenter;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;text.text=value;text.rectTransform.anchoredPosition=position;text.rectTransform.sizeDelta=size;return text;}
 public static string Apply(){
  var garden=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();var view=garden.sheet.GetComponent<GardenChronicle>();if(view)throw new Exception("Chronicle already installed; edit existing hierarchy instead of rebuilding");
  var font=garden.dialogue.font;var sheetRect=(RectTransform)garden.sheet.transform;sheetRect.sizeDelta=new Vector2(500,500);sheetRect.anchoredPosition=new Vector2(0,30);var paper=garden.sheet.GetComponent<RoundedGardenPanel>();paper.radius=28;paper.border=4;paper.color=new Color(.99f,.95f,.84f);
  var close=garden.sheet.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single();var closeRect=(RectTransform)close.transform;closeRect.anchorMin=closeRect.anchorMax=new Vector2(.5f,.5f);closeRect.anchoredPosition=new Vector2(212,210);closeRect.sizeDelta=new Vector2(64,64);close.GetComponent<UnityEngine.UI.Image>().color=new Color(.86f,.42f,.33f);close.GetComponentInChildren<UnityEngine.UI.Text>().text="×";close.GetComponentInChildren<UnityEngine.UI.Text>().rectTransform.sizeDelta=new Vector2(64,64);close.GetComponentInChildren<UnityEngine.UI.Text>().color=new Color(1,.97f,.86f);close.GetComponentInChildren<UnityEngine.UI.Text>().fontSize=32;
  var decorations=new GameObject("Kronika Haliny · papier i wstęga",typeof(RectTransform));decorations.transform.SetParent(garden.sheet.transform,false);((RectTransform)decorations.transform).anchorMin=Vector2.zero;((RectTransform)decorations.transform).anchorMax=Vector2.one;((RectTransform)decorations.transform).offsetMin=((RectTransform)decorations.transform).offsetMax=Vector2.zero;decorations.transform.SetAsFirstSibling();
  var left=Panel("Lewa wstęga",decorations.transform,new Vector2(-178,210),new Vector2(75,40),new Color(.72f,.61f,.75f),6,2);left.localRotation=Quaternion.Euler(0,0,10);
  var right=Panel("Prawa wstęga",decorations.transform,new Vector2(178,210),new Vector2(75,40),new Color(.72f,.61f,.75f),6,2);right.localRotation=Quaternion.Euler(0,0,-10);
  var heading=Panel("Nagłówek kroniki",decorations.transform,new Vector2(0,220),new Vector2(362,60),new Color(1,.92f,.74f),16,3);Label("Kronika ogrodu",heading,Vector2.zero,new Vector2(350,56),30,font);Label("Pani Halina",decorations.transform,new Vector2(0,176),new Vector2(380,28),22,font);
  Panel("Ramka portretu",decorations.transform,new Vector2(-153,62),new Vector2(170,180),new Color(.85f,.66f,.43f),14,3);
  var bubble=Panel("Rozmowa",decorations.transform,new Vector2(80,60),new Vector2(270,190),new Color(.98f,.80f,.61f),18,0);var tail=Panel("Ogonek rozmowy",decorations.transform,new Vector2(-54,60),new Vector2(18,18),new Color(.98f,.80f,.61f),0,0);tail.localRotation=Quaternion.Euler(0,0,45);tail.SetSiblingIndex(bubble.GetSiblingIndex());
  garden.sheetPortrait.rectTransform.anchoredPosition=new Vector2(-153,62);garden.sheetPortrait.rectTransform.sizeDelta=new Vector2(154,158);garden.sheetPortrait.preserveAspect=true;
  var task=Panel("Zadanie sąsiedzkie",decorations.transform,new Vector2(0,-97),new Vector2(460,112),new Color(.97f,.92f,.79f),18,2);Label("Zadanie sąsiedzkie",task,new Vector2(0,34),new Vector2(420,28),19,font);
  var status=Label("Podlej róże  ·  0/1",task,new Vector2(24,-8),new Vector2(380,48),25,font);var icon=new GameObject("Woda · prośba Haliny",typeof(RectTransform),typeof(UnityEngine.UI.Image));icon.transform.SetParent(task,false);var drop=icon.GetComponent<UnityEngine.UI.Image>();drop.sprite=garden.dropSprite;drop.raycastTarget=false;drop.preserveAspect=true;drop.rectTransform.anchoredPosition=new Vector2(-190,-8);drop.rectTransform.sizeDelta=new Vector2(36,44);
  var focusRect=Panel("Przejdź do róż",garden.sheet.transform,new Vector2(0,-200),new Vector2(410,56),new Color(.69f,.81f,.43f),18,3);var focus=focusRect.gameObject.AddComponent<UnityEngine.UI.Button>();focus.targetGraphic=focusRect.GetComponent<UnityEngine.UI.Image>();focus.targetGraphic.raycastTarget=true;focusRect.gameObject.AddComponent<GardenButtonPress>();Label("Przejdź do róż",focusRect,Vector2.zero,new Vector2(400,52),25,font);focusRect.gameObject.SetActive(false);
  var backdrop=Panel("Kronika · osłona świata",garden.sheet.transform.parent,Vector2.zero,Vector2.zero,new Color(.20f,.17f,.11f,.15f),0,0);backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;backdrop.GetComponent<UnityEngine.UI.Image>().raycastTarget=true;backdrop.SetSiblingIndex(garden.sheet.transform.GetSiblingIndex());backdrop.gameObject.SetActive(false);
  view=garden.sheet.AddComponent<GardenChronicle>();view.reveal=garden.sheet.AddComponent<CanvasGroup>();view.garden=garden;view.decorations=decorations;view.taskStatus=status;view.focusButton=focus;view.backdrop=backdrop.gameObject;
  UnityEditor.Events.UnityEventTools.AddPersistentListener(focus.onClick,view.FocusRoses);
  decorations.SetActive(false);garden.sheet.SetActive(false);
  Directory.CreateDirectory("Assets/Prefabs/UI");AssetDatabase.Refresh();PrefabUtility.SaveAsPrefabAsset(garden.sheet,"Assets/Prefabs/UI/HalinaChronicle.prefab");EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "Existing sheet upgraded with portrait, speech card, task and rose focus";
 }
}
