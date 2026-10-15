using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
public class T12AudioIntegrationTests {
 const BindingFlags Any=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static object Get(object o,string n)=>o.GetType().GetField(n,Any).GetValue(o);
 static object Prop(object o,string n)=>o.GetType().GetProperty(n,Any).GetValue(o);
 static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,Any).Invoke(o,args);
 Scene scene;string previous;Component audio,garden;string key;bool hadMute,hadEffects,hadUi;int oldMute;float oldEffects,oldUi;
 Component Find(string name)=>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Single(c=>c&&c.GetType().Name==name);
 [UnitySetUp] public IEnumerator Setup(){
#if UNITY_EDITOR
 previous=UnityEditor.SessionState.GetString("MojOgrodek.ValidationSavePath","");UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath",Path.Combine(Application.temporaryCachePath,"T12-"+Guid.NewGuid().ToString("N")+".json"));
#endif
 yield return SceneManager.LoadSceneAsync("MojOgrodekSprite",LoadSceneMode.Additive);scene=SceneManager.GetSceneByName("MojOgrodekSprite");yield return null;yield return null;
 audio=Find("GardenAudioFeedback");garden=Find("NativeGarden");((Behaviour)garden).enabled=false;
 key=(string)Prop(audio,"PreferenceKey");hadMute=PlayerPrefs.HasKey(key);hadEffects=PlayerPrefs.HasKey(key+".Effects");hadUi=PlayerPrefs.HasKey(key+".Interface");oldMute=PlayerPrefs.GetInt(key,1);oldEffects=PlayerPrefs.GetFloat(key+".Effects",1);oldUi=PlayerPrefs.GetFloat(key+".Interface",1);Call(audio,"SetSoundEnabled",true);Call(audio,"SetEffectsVolume",1f);Call(audio,"SetInterfaceVolume",1f);yield return new WaitForSecondsRealtime(.06f);
 }
 [UnityTearDown] public IEnumerator Cleanup(){if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
 if(key!=null){if(hadMute)PlayerPrefs.SetInt(key,oldMute);else PlayerPrefs.DeleteKey(key);if(hadEffects)PlayerPrefs.SetFloat(key+".Effects",oldEffects);else PlayerPrefs.DeleteKey(key+".Effects");if(hadUi)PlayerPrefs.SetFloat(key+".Interface",oldUi);else PlayerPrefs.DeleteKey(key+".Interface");PlayerPrefs.Save();}
#if UNITY_EDITOR
 UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath",previous);
#endif
 }
 [UnityTest] public IEnumerator SharedFourVoiceLimitCooldownMuteAndIndependentSliders(){
  Assert.That(key,Does.Contain("Validation"));
  Assert.That(Call(audio,"TryPlay","water"),Is.True);Assert.That(Call(audio,"TryPlay","water"),Is.False,"same-frame cooldown");
  Assert.That(Call(audio,"TryPlay","plant"),Is.True);Assert.That(Call(audio,"TryPlay","harvest"),Is.True);Assert.That(Call(audio,"TryPlay","open"),Is.True);
  Assert.That(Prop(audio,"ActiveVoiceCount"),Is.EqualTo(4));Assert.That(Call(audio,"TryPlay","unlock"),Is.False,"fifth signal dropped");
  var voices=(AudioSource[])Get(audio,"voices");var water=voices.Single(v=>v.clip==(AudioClip)Get(audio,"waterClip"));var open=voices.Single(v=>v.clip==(AudioClip)Get(audio,"openClip"));
  var controls=Find("GardenAudioSettings");((Slider)Prop(controls,"EffectsSlider")).value=.2f;Assert.That(water.volume,Is.EqualTo(.5f*.55f*.2f).Within(.0001f));Assert.That(open.volume,Is.EqualTo(.5f*.28f).Within(.0001f));
  ((Slider)Prop(controls,"InterfaceSlider")).value=.3f;Assert.That(open.volume,Is.EqualTo(.5f*.28f*.3f).Within(.0001f));Assert.That(water.volume,Is.EqualTo(.5f*.55f*.2f).Within(.0001f));
  Call(audio,"SetSoundEnabled",false);Assert.That(Prop(audio,"ActiveVoiceCount"),Is.EqualTo(0));Assert.That(voices.All(v=>!v.isPlaying),Is.True);Assert.That(Call(audio,"TryPlay","close"),Is.False);
  var reload=new GameObject("T12 preferences reload");var restored=reload.AddComponent(audio.GetType());Assert.That(Prop(restored,"SoundEnabled"),Is.False);Assert.That(Prop(restored,"EffectsVolume"),Is.EqualTo(.2f).Within(.0001f));Assert.That(Prop(restored,"InterfaceVolume"),Is.EqualTo(.3f).Within(.0001f));UnityEngine.Object.Destroy(reload);
  Call(audio,"SetSoundEnabled",true);yield return new WaitForSecondsRealtime(.06f);Assert.That(Call(audio,"TryPlay","water"),Is.True);yield return new WaitForSecondsRealtime(.06f);Assert.That(Call(audio,"TryPlay","water"),Is.True,"same kind allowed after cooldown");
  Call(audio,"SetEffectsVolume",0f);Assert.That(Call(audio,"TryPlay","harvest"),Is.False);Assert.That(Call(audio,"TryPlay","close"),Is.True);
  Call(audio,"SetInterfaceVolume",0f);Assert.That(Call(audio,"TryPlay","tap"),Is.False);Assert.That(voices.All(v=>!v.isPlaying),Is.True);
 }
 [UnityTest] public IEnumerator CommitSignalsIncludeOverwateringAndDuplicateNeverReplays(){
  Call(garden,"CloseSheet");yield return null;Call(audio,"SetSoundEnabled",false);Call(audio,"SetSoundEnabled",true);yield return new WaitForSecondsRealtime(.06f);
  var state=Get(garden,"state");var plant=((Array)Get(state,"plants")).GetValue(0);plant.GetType().GetField("planted").SetValue(plant,true);plant.GetType().GetField("moisture").SetValue(plant,85f);
  int played=(int)Prop(audio,"PlayedEffects");Call(garden,"ReceiveCareCallback","t12-flood","water",0,true);
  Assert.That(Prop(audio,"PlayedEffects"),Is.EqualTo(played+1));Assert.That(Prop(audio,"LastEffect"),Is.EqualTo("overwater"));Assert.That(((Canvas)Get(garden,"hud")).GetComponentsInChildren<Text>(true).Any(t=>t.text=="Przelane"),Is.True);
  Call(garden,"ReceiveCareCallback","t12-flood","water",0,true);Assert.That(Prop(audio,"PlayedEffects"),Is.EqualTo(played+1));
  yield return new WaitForSecondsRealtime(.06f);Call(audio,"SetSoundEnabled",false);plant.GetType().GetField("growth").SetValue(plant,1f);int before=(int)Prop(garden,"CompletedActions");Call(garden,"ReceiveCareCallback","t12-harvest-muted","harvest",0,true);Assert.That(Prop(garden,"CompletedActions"),Is.EqualTo(before+1),"muted audio cannot veto harvest");Assert.That(Prop(audio,"PlayedEffects"),Is.EqualTo(played+1));
  Call(audio,"SetSoundEnabled",true);audio.GetType().GetField("waterClip").SetValue(audio,null);plant.GetType().GetField("planted").SetValue(plant,true);plant.GetType().GetField("moisture").SetValue(plant,20f);before=(int)Prop(garden,"CompletedActions");Call(garden,"ReceiveCareCallback","t12-water-missing-audio","water",0,true);Assert.That(Prop(garden,"CompletedActions"),Is.EqualTo(before+1),"missing clip cannot veto watering");Assert.That(Prop(audio,"PlayedEffects"),Is.EqualTo(played+1));
 }
 [UnityTest] public IEnumerator VfxReuseCooldownAndCancellationNeverAwardAnything(){
  var vfx=Find("CozyVfxController");string before=JsonUtility.ToJson(Get(garden,"state"));int bursts=(int)Prop(vfx,"HeartBursts"),systemsBefore=vfx.GetComponentsInChildren<ParticleSystem>(true).Length;
  for(int i=0;i<20;i++)Call(vfx,"Celebrate",Vector3.zero);
  Assert.That(Prop(vfx,"HeartBursts"),Is.EqualTo(bursts+1));Assert.That(vfx.GetComponentsInChildren<ParticleSystem>(true).Length,Is.EqualTo(systemsBefore),"bursts reuse the pool; other garden effect systems are siblings under this owner");
  yield return new WaitForSecondsRealtime(.14f);Call(vfx,"Celebrate",Vector3.one);Assert.That(Prop(vfx,"HeartBursts"),Is.EqualTo(bursts+2));
  ((Behaviour)vfx).enabled=false;Call(vfx,"Celebrate",Vector3.zero);Assert.That(Prop(vfx,"HeartBursts"),Is.EqualTo(bursts+2));Call(garden,"CancelPresentation");
  Assert.That(JsonUtility.ToJson(Get(garden,"state")),Is.EqualTo(before));
 }
}



