using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;

public static class BuildSpriteGarden
{
 [Serializable] public class Entry {public string id,path,source,sha256;public int width,height;public float pivotX,pivotY,ppu;}
 [Serializable] public class Manifest {public Entry[] entries;}
 [Serializable] public class Point {public float x,z;}
 [Serializable] public class Scenery {public string id,asset;public float x,z,width,height;}
 [Serializable] public class Layout {public Point house;public Point[] plots;public Scenery[] scenery;}
 static Dictionary<string,Sprite> sprites=new(); static Font font;
 static Vector3 P(float x,float z){return new Vector3(Mathf.Cos(.76f)*x-Mathf.Sin(.76f)*z,-Mathf.Sin(.72f)*(Mathf.Sin(.76f)*x+Mathf.Cos(.76f)*z),0);}
 static GameObject Group(string name,Transform parent=null){var o=new GameObject(name);if(parent)o.transform.SetParent(parent,false);return o;}
 static SpriteRenderer Sprite(string name,string id,Transform parent,Vector3 pos,float scale,int order){var o=Group(name,parent);o.transform.localPosition=pos;o.transform.localScale=Vector3.one*scale;var sr=o.AddComponent<SpriteRenderer>();sr.sprite=sprites[id];sr.sortingOrder=order;return sr;}
 static int Depth(float x,float z){return 5000+Mathf.RoundToInt((Mathf.Sin(.76f)*x+Mathf.Cos(.76f)*z)*100);}
 public static string Import(){return ImportBatch(0,int.MaxValue);}
 public static string ImportBatch(int start,int length){
   var manifest=Newtonsoft.Json.JsonConvert.DeserializeObject<Manifest>(File.ReadAllText("Assets/ImportedEmber/ImportManifest.json"));
   var factory=new SpriteDataProviderFactories();factory.Init();int count=0;
   foreach(var e in manifest.entries.Skip(start).Take(length)){
    var imp=AssetImporter.GetAtPath(e.path) as TextureImporter;if(!imp)throw new Exception("Missing imported texture "+e.path);
    imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.spritePixelsPerUnit=e.ppu;
    imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.filterMode=FilterMode.Bilinear;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.maxTextureSize=2048;imp.SaveAndReimport();
    var provider=factory.GetSpriteEditorDataProviderFromObject(imp);provider.InitSpriteEditorDataProvider();
    var cap=provider.GetDataProvider<ISpriteFrameEditCapability>();if(cap==null||!cap.GetEditCapability().HasCapability(EEditCapability.EditPivot))throw new Exception("Pivot editing unavailable: "+e.path);
    var rects=provider.GetSpriteRects();foreach(var rect in rects){rect.alignment=SpriteAlignment.Custom;rect.pivot=new Vector2(e.pivotX,e.pivotY);}provider.SetSpriteRects(rects);provider.Apply();imp.SaveAndReimport(); count++;
   }return "Imported "+count+" original sprites with original pivots and PPU.";
 }
 static void Load(){sprites.Clear();foreach(var e in Newtonsoft.Json.JsonConvert.DeserializeObject<Manifest>(File.ReadAllText("Assets/ImportedEmber/ImportManifest.json")).entries){var s=AssetDatabase.LoadAssetAtPath<Sprite>(e.path);if(!s)throw new Exception("Sprite missing: "+e.path);sprites[e.id]=s;}font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Baloo2-Bold.ttf") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");}
 public static string Library(){Load();var manifest=Newtonsoft.Json.JsonConvert.DeserializeObject<Manifest>(File.ReadAllText("Assets/ImportedEmber/ImportManifest.json"));var library=AssetDatabase.LoadAssetAtPath<EmberSpriteLibrary>("Assets/ImportedEmber/EmberLibrary.asset");if(!library){library=ScriptableObject.CreateInstance<EmberSpriteLibrary>();AssetDatabase.CreateAsset(library,"Assets/ImportedEmber/EmberLibrary.asset");}library.entries=manifest.entries.Select(e=>new ImportedSpriteRecord{id=e.id,source=e.source,sha256=e.sha256,sprite=sprites[e.id]}).ToArray();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();return "Library ready: "+library.entries.Length+" sprite references";}
 public static string Enhance(){
  Load();var game=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();if(!game)throw new Exception("Original sprite scene is not open");
  var arm=game.halina.Find("right-arm");if(arm.Find("Konewka · nowy rekwizyt")==null){var can=Sprite("Konewka · nowy rekwizyt","watering-can",arm,new Vector3(.05f,-.58f,0),.52f,11008);can.transform.localRotation=Quaternion.Euler(0,0,-12);game.wateringCan=can.transform;game.wateringSpout=Group("Dzióbek",can.transform).transform;game.wateringSpout.localPosition=new Vector3(.66f,-.1f,0);can.gameObject.SetActive(false);}
  foreach(var pair in new[]{("Pan Zdzisław","a5-zdzislaw-whole",-7.4f,-.4f),("Basia","a5-basia-whole",1.7f,-6.0f)})if(GameObject.Find(pair.Item1)==null){var sr=Sprite(pair.Item1,pair.Item2,game.halina.parent,P(pair.Item3,pair.Item4),.78f,Depth(pair.Item3,pair.Item4)+15);sr.gameObject.AddComponent<CozyResident>().home=sr.transform.position;}
  var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Imported/Halina_Idle.anim");if(idle){var key=new[]{new Keyframe(0,0),new Keyframe(3.22f,1),new Keyframe(3.35f,0),new Keyframe(3.5f,0)};for(int i=0;i<key.Length;i++){key[i].inTangent=float.PositiveInfinity;key[i].outTangent=float.PositiveInfinity;}AnimationUtility.SetEditorCurve(idle,EditorCurveBinding.FloatCurve("eyelids/art",typeof(GameObject),"m_IsActive"),new AnimationCurve(key));}
  var toolButton=game.waterButton;var label=toolButton.GetComponentInChildren<Text>();label.rectTransform.anchoredPosition=new Vector2(18,0);label.rectTransform.sizeDelta=new Vector2(100,50);Icon("watering-can",toolButton.transform,new Vector2(-51,0),new Vector2(35,42));
  PrefabUtility.SaveAsPrefabAsset(game.halina.gameObject,"Assets/Prefabs/Imported/Halina.prefab");EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();return "Original residents placed. Watering prop, tool icon and Halina blink added.";
 }
 public static string Build(){
   if(EditorApplication.isPlaying)throw new Exception("Stop play first");Load();
   var layout=Newtonsoft.Json.JsonConvert.DeserializeObject<Layout>(File.ReadAllText("Assets/ImportedEmber/SourceData.json"));
   var rules=JsonUtility.FromJson<RuleCollection>(File.ReadAllText("Assets/ImportedEmber/PlantRules.json"));
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var root=Group("Mój Ogródek · oryginalne sprite’y Ember Isles");var game=root.AddComponent<NativeGarden>();root.AddComponent<GardenNavigation>();
   var world=Group("Świat 2.5D",root.transform);
   var camera=Group("Camera · original orthographic projection").AddComponent<Camera>();camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=10.5f;camera.transform.position=P(-2.82f,-3.15f)+new Vector3(0,1,-20);camera.backgroundColor=new Color(.60f,.73f,.39f);camera.clearFlags=CameraClearFlags.SolidColor;game.gardenCamera=camera;
   // Original grass textures; flat repeated surface keeps the painted projection.
   var ground=Sprite("Malowana trawa","grass-a",world.transform,new Vector3(0,-32.5f,2),1,-5000);ground.drawMode=SpriteDrawMode.Tiled;ground.size=new Vector2(65,65);ground.color=new Color(.91f,.96f,.80f);
   foreach(var item in layout.scenery){string id=item.asset!=null?item.asset:item.id;if(id=="deciduous"||id=="conifer")id="gold-tree";if(id=="round"||id=="flowering"||id=="long")id="gold-bush";if(!sprites.ContainsKey(id))continue;var sr=Sprite(item.id,id,world.transform,P(item.x,item.z),1,Depth(item.x,item.z));}
   var house=Group("Domek · house-l2-default · 7 oryginalnych warstw",world.transform);house.transform.position=P(layout.house.x,layout.house.z);house.transform.localScale=Vector3.one*.88f;int ho=Depth(layout.house.x,layout.house.z);
   string[] parts={"walls","trim","door","shutters","porch","roof","details"};for(int i=0;i<parts.Length;i++)Sprite(parts[i],"house-"+parts[i],house.transform,Vector3.zero,1,ho+i);
   game.beds=new GardenBed[6];game.drySoil=sprites["bed-soil-dry"];game.normalSoil=sprites["bed-soil-ok"];game.wetSoil=sprites["bed-soil-wet"];
   for(int i=0;i<6;i++){
    var slot=layout.plots[i];var bed=Group("Rabatka "+(i+1)+" · "+rules.rules[i].name,world.transform);bed.transform.position=P(slot.x,slot.z);int d=Depth(slot.x,slot.z);
    var soil=Sprite("Ziemia","bed-soil-ok",bed.transform,Vector3.zero,.94f,d);Sprite("Drewniane obramowanie","bed-frame",bed.transform,Vector3.zero,.94f,d+2);
    var col=bed.AddComponent<BoxCollider2D>();col.size=new Vector2(3.2f,1.65f);col.offset=new Vector2(0,.35f);
    var flowers=new SpriteRenderer[6];for(int j=0;j<6;j++){float x=(j%3-1)*.74f,z=(j/3==0?-.48f:.48f);flowers[j]=Sprite("Kwiat "+j,rules.rules[i].id+"-ready",bed.transform,P(x,z)+Vector3.up*.05f,.4f,d+10+(j/3)*3);}
    var phases=new Sprite[4];string[] names={"sprout","growing","bud","ready"};for(int j=0;j<4;j++)phases[j]=sprites[rules.rules[i].id+"-"+names[j]];
    game.beds[i]=new GardenBed{root=bed.transform,soil=soil,flowers=flowers,phases=phases,rule=rules.rules[i]};
   }
   var fence=Group("Płot · malowane przęsła",world.transform);for(int i=0;i<6;i++){float x=-6.3f+i*1.61f,z=1.45f-i*.288f;Sprite("Przęsło "+i,"fence",fence.transform,P(x,z),1,Depth(x,z)+20);}
   var halina=Group("Pani Halina · oryginalna wycinanka A5",world.transform);halina.transform.position=P(-5.15f,1.3f);game.halina=halina.transform;halina.AddComponent<GardenResidentDepth>();
   string[] limbs={"left-leg","right-leg","torso","left-arm","right-arm","head","eyelids"};Vector2[] pivots={new(37,59),new(43,59),new(40,50),new(33,34),new(47,34),new(40,30),new(40,24)};
   for(int i=0;i<limbs.Length;i++){var bone=Group(limbs[i],halina.transform);var offset=new Vector3((pivots[i].x-40)/30.7142857f,(72-pivots[i].y)/30.7142857f,0);bone.transform.localPosition=offset;var sr=Sprite("art","a5-halina-"+limbs[i],bone.transform,-offset,1,11000+i);if(limbs[i]=="eyelids")sr.gameObject.SetActive(false);}
   halina.AddComponent<BoxCollider2D>().offset=new Vector2(0,.95f);halina.GetComponent<BoxCollider2D>().size=new Vector2(1.25f,2.25f);
   game.halinaAnimator=halina.AddComponent<Animator>();game.halinaAnimator.runtimeAnimatorController=Animations();
   var guest=Group("Królik · oryginalny sprite",world.transform);guest.transform.position=P(2.45f,1.55f);Sprite("art","rabbit",guest.transform,Vector3.zero,.85f,12000);guest.AddComponent<BoxCollider2D>().size=new Vector2(1.2f,1.2f);guest.GetComponent<BoxCollider2D>().offset=new Vector2(0,.55f);game.visitor=guest.transform;
   game.rain=MakeRain(camera.transform.position,root.transform);game.coinSprite=sprites["coin"];game.dropSprite=sprites["drop"];
   UI(game);game.ResetState();
   Directory.CreateDirectory("Assets/Prefabs/Imported");PrefabUtility.SaveAsPrefabAsset(house,"Assets/Prefabs/Imported/Cottage.prefab");PrefabUtility.SaveAsPrefabAsset(halina,"Assets/Prefabs/Imported/Halina.prefab");PrefabUtility.SaveAsPrefabAsset(guest,"Assets/Prefabs/Imported/Rabbit.prefab");PrefabUtility.SaveAsPrefabAsset(game.beds[0].root.gameObject,"Assets/Prefabs/Imported/RoseBed.prefab");
   PlayerSettings.defaultScreenWidth=540;PlayerSettings.defaultScreenHeight=960;PlayerSettings.defaultIsNativeResolution=false;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
   EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),"Assets/Scenes/MojOg rodekSprite.unity".Replace(" ",""));EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/MojOg rodekSprite.unity".Replace(" ",""),true)};AssetDatabase.SaveAssets();
   Selection.activeGameObject=root;var view=SceneView.lastActiveSceneView;if(view){view.in2DMode=true;view.LookAt(new Vector3(0,3,0),Quaternion.identity,12);}
   SetPhoneView(0);return "Original sprite garden saved: 67 assets, 6 beds, layered Halina, prefabs and Animator.";
 }
 static RuntimeAnimatorController Animations(){
  Directory.CreateDirectory("Assets/Animations/Imported");string folder="Assets/Animations/Imported/";
  var controller=AnimatorController.CreateAnimatorControllerAtPath(folder+"Halina.controller");controller.AddParameter("Water",AnimatorControllerParameterType.Trigger);controller.AddParameter("Walking",AnimatorControllerParameterType.Bool);
  AnimationClip Clip(string name,float duration,bool loop){var clip=new AnimationClip{name=name,frameRate=30};var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);AssetDatabase.CreateAsset(clip,folder+name+".anim");return clip;}
  void Curve(AnimationClip clip,string path,string property,float[] t,float[] v){var keys=new Keyframe[t.Length];for(int i=0;i<t.Length;i++)keys[i]=new Keyframe(t[i],v[i]);clip.SetCurve(path,typeof(Transform),property,new AnimationCurve(keys));}
  var idle=Clip("Halina_Idle",3.5f,true);Curve(idle,"head","localEulerAnglesRaw.z",new[]{0f,1.75f,3.5f},new[]{-1f,1f,-1f});Curve(idle,"torso","localScale.y",new[]{0f,1.75f,3.5f},new[]{1f,1.008f,1f});
  var water=Clip("Halina_Water",1.4f,false);Curve(water,"right-arm","localEulerAnglesRaw.z",new[]{0f,.25f,.65f,1.1f,1.4f},new[]{0f,-16f,-22f,-16f,0f});Curve(water,"head","localEulerAnglesRaw.z",new[]{0f,.35f,1.1f,1.4f},new[]{0f,-4f,-4f,0f});
  var walk=Clip("Halina_Walk",.7f,true);Curve(walk,"left-leg","localEulerAnglesRaw.z",new[]{0f,.35f,.7f},new[]{-7f,7f,-7f});Curve(walk,"right-leg","localEulerAnglesRaw.z",new[]{0f,.35f,.7f},new[]{7f,-7f,7f});
  var sm=controller.layers[0].stateMachine;var a=sm.AddState("Idle");a.motion=idle;sm.defaultState=a;var b=sm.AddState("Water");b.motion=water;var c=sm.AddState("Walk");c.motion=walk;
  var ab=a.AddTransition(b);ab.hasExitTime=false;ab.duration=.15f;ab.AddCondition(AnimatorConditionMode.If,0,"Water");var ba=b.AddTransition(a);ba.hasExitTime=true;ba.exitTime=.95f;ba.duration=.12f;
  var ac=a.AddTransition(c);ac.hasExitTime=false;ac.duration=.12f;ac.AddCondition(AnimatorConditionMode.If,0,"Walking");var ca=c.AddTransition(a);ca.hasExitTime=false;ca.duration=.1f;ca.AddCondition(AnimatorConditionMode.IfNot,0,"Walking");return controller;
 }
 static ParticleSystem MakeRain(Vector3 center,Transform parent){var o=Group("Deszcz · Particle System",parent);o.transform.position=new Vector3(center.x,center.y+12,-1);var ps=o.AddComponent<ParticleSystem>();var main=ps.main;main.playOnAwake=false;main.startLifetime=2;main.startSpeed=0;main.startSize=.1f;main.maxParticles=300;main.startColor=new Color(.80f,.9f,1f,.7f);main.simulationSpace=ParticleSystemSimulationSpace.World;
  var emission=ps.emission;emission.rateOverTime=70;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(14,1,.1f);var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=-1;velocity.y=-12;velocity.z=0;var texture=ps.textureSheetAnimation;texture.enabled=true;texture.mode=ParticleSystemAnimationMode.Sprites;texture.AddSprite(sprites["drop"]);var r=ps.GetComponent<ParticleSystemRenderer>();r.material=new Material(Shader.Find("Sprites/Default"));r.sortingOrder=25000;return ps;
 }
 static Color Ink=new Color(.28f,.17f,.09f),Cream=new Color(.98f,.94f,.82f);
 static RectTransform Panel(string name,Transform p,Vector2 anchor,Vector2 pivot,Vector2 pos,Vector2 size,Color color){var o=new GameObject(name,typeof(RectTransform),typeof(RoundedGardenPanel));o.transform.SetParent(p,false);var rt=(RectTransform)o.transform;rt.anchorMin=rt.anchorMax=anchor;rt.pivot=pivot;rt.anchoredPosition=pos;rt.sizeDelta=size;o.GetComponent<Image>().color=color;return rt;}
 static Text Text(string value,Transform p,Vector2 pos,Vector2 size,int fontsize,TextAnchor align=TextAnchor.MiddleCenter){var o=new GameObject(value,typeof(RectTransform),typeof(Text));o.transform.SetParent(p,false);var rt=(RectTransform)o.transform;rt.sizeDelta=size;rt.anchoredPosition=pos;var t=o.GetComponent<Text>();t.font=font;t.fontSize=fontsize;t.fontStyle=FontStyle.Normal;t.text=value;t.color=Ink;t.alignment=align;t.raycastTarget=false;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
 static Image Icon(string id,Transform p,Vector2 pos,Vector2 size){var rt=Panel(id,p,new Vector2(.5f,.5f),new Vector2(.5f,.5f),pos,size,Color.white);var image=rt.GetComponent<Image>();image.sprite=sprites[id];image.preserveAspect=true;image.raycastTarget=false;return image;}
 static Button Button(string name,Transform p,Vector2 anchor,Vector2 pos,Vector2 size,Color color){var rt=Panel(name,p,anchor,new Vector2(.5f,.5f),pos,size,color);var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=rt.GetComponent<Image>();var colors=b.colors;colors.pressedColor=new Color(.76f,.83f,.70f);colors.disabledColor=new Color(.8f,.8f,.72f);b.colors=colors;Text(name,rt,Vector2.zero,size,24);return b;}
 static void UI(NativeGarden g){var c=new GameObject("HUD · płótno mobilne",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));g.hud=c.GetComponent<Canvas>();g.hud.renderMode=RenderMode.ScreenSpaceCamera;g.hud.worldCamera=g.gardenCamera;g.hud.planeDistance=8;g.hud.sortingOrder=32000;var scaler=c.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(540,960);scaler.matchWidthOrHeight=0;
  var safe=Panel("Safe Area",c.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(540,960),Color.clear);safe.GetComponent<Image>().raycastTarget=false;g.safeArea=safe;
  var top=Panel("Waluty",safe,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-18),new Vector2(500,68),Cream);Icon("coin",top,new Vector2(-211,0),new Vector2(50,50));g.coinsLabel=Text("120",top,new Vector2(-120,0),new Vector2(115,55),30);g.coinDestination=(RectTransform)top.GetChild(0);Icon("drop",top,new Vector2(35,0),new Vector2(45,50));g.waterLabel=Text("24",top,new Vector2(85,0),new Vector2(65,50),28);Text("Pani Halina",top,new Vector2(176,0),new Vector2(110,48),19);
  var selection=Panel("Wybrana rabatka",safe,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,170),new Vector2(500,70),Cream);g.bedLabel=Text("Róża Angielska",selection,new Vector2(0,14),new Vector2(470,32),25);g.actionLabel=Text("Wilgotność",selection,new Vector2(0,-17),new Vector2(470,28),20);
  var notice=Panel("Wiadomość",safe,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-58,-98),new Vector2(382,57),new Color(.98f,.94f,.82f,.96f));g.statusLabel=Text("Dotknij rabatki. Halina czeka przy furtce.",notice,Vector2.zero,new Vector2(364,49),18);
  g.waterButton=Button("Podlej",safe,new Vector2(.5f,0),new Vector2(-170,136),new Vector2(154,66),new Color(.70f,.86f,.90f));g.harvestButton=Button("Zbierz",safe,new Vector2(.5f,0),new Vector2(0,136),new Vector2(154,66),new Color(.86f,.91f,.65f));g.sellButton=Button("Sprzedaj",safe,new Vector2(.5f,0),new Vector2(170,136),new Vector2(154,66),new Color(1,.84f,.55f));
  g.weatherButton=Button("Deszcz",safe,new Vector2(1,1),new Vector2(-64,-137),new Vector2(105,62),Cream);
  var nav=Panel("Nawigacja z oryginalnymi ikonami",safe,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,15),new Vector2(510,72),Cream);string[] ids={"nav-shop","nav-pack","nav-tools","nav-album","nav-neighbors"};string[] labels={"Sklep","Koszyk","Narzędzia","Album","Sąsiedzi"};g.tabs=new Button[5];for(int i=0;i<5;i++){var rt=Panel(labels[i],nav,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2((i-2)*100,2),new Vector2(94,68),Color.clear);var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=rt.GetComponent<Image>();Icon(ids[i],rt,new Vector2(0,8),new Vector2(48,43));Text(labels[i],rt,new Vector2(0,-23),new Vector2(92,20),14);g.tabs[i]=b;}
  var sheet=Panel("Kronika · treść",safe,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,20),new Vector2(480,460),Cream);g.sheet=sheet.gameObject;g.dialogue=Text("Pani Halina",sheet,new Vector2(35,0),new Vector2(365,380),25);g.sheetPortrait=Icon("a5-halina-whole",sheet,new Vector2(-174,85),new Vector2(85,190));var close=Button("Zamknij",sheet,new Vector2(.5f,0),new Vector2(0,43),new Vector2(190,56),new Color(.91f,.79f,.62f));UnityEditor.Events.UnityEventTools.AddPersistentListener(close.onClick,g.CloseSheet);sheet.gameObject.SetActive(false);
  Group("EventSystem").AddComponent<EventSystem>().gameObject.AddComponent<StandaloneInputModule>();
 }
 public static string SetAndroidPreview()=>SetPhoneView(0);
 public static string SetIPhonePreview()=>SetPhoneView(1);
 public static string SetPhoneView(int index){
  var asm=typeof(Editor).Assembly;var sizes=asm.GetType("UnityEditor.GameViewSizes");var singleton=asm.GetType("UnityEditor.ScriptableSingleton`1").MakeGenericType(sizes);var instance=singleton.GetProperty("instance").GetValue(null);var group=sizes.GetMethod("GetGroup").Invoke(instance,new object[]{0});var sizeType=asm.GetType("UnityEditor.GameViewSizeType");var size=asm.GetType("UnityEditor.GameViewSize");var constructor=size.GetConstructor(new[]{sizeType,typeof(int),typeof(int),typeof(string)});int width=index==0?540:390,height=index==0?960:844;var custom=constructor.Invoke(new object[]{Enum.ToObject(sizeType,1),width,height,index==0?"Android · 540 × 960":"iPhone · 390 × 844"});group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{custom});int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);var view=EditorWindow.GetWindow(asm.GetType("UnityEditor.GameView"));asm.GetType("UnityEditor.GameView").GetProperty("selectedSizeIndex").SetValue(view,count-1);view.Show();return "Phone preview "+width+"x"+height;
 }
}






