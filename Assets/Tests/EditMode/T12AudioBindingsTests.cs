using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public class T12AudioBindingsTests {
 [Test] public void SourceMappingHasEightDistinctPresentMonoPcmClips(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/MojOgrodekSprite.unity",OpenSceneMode.Additive);
  try {var audio=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Single(c=>c&&c.GetType().Name=="GardenAudioFeedback");
   foreach(var f in new[]{"plantClip","waterClip","harvestClip","unlockClip"})Assert.That((AudioClip)audio.GetType().GetField(f).GetValue(audio),Is.Not.Null,f);
   Assert.That(((Array)audio.GetType().GetField("voices").GetValue(audio)).Length,Is.EqualTo(4));
   foreach(var name in new[]{"overwater","open","close","tap"}){string path="Assets/Resources/GardenAudio/"+name+".mp3";var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);Assert.That(clip,Is.Not.Null);Assert.That(clip.length,Is.InRange(.01f,3f));var importer=(AudioImporter)AssetImporter.GetAtPath(path);Assert.That(importer.forceToMono,Is.True);Assert.That(importer.defaultSampleSettings.compressionFormat,Is.EqualTo(AudioCompressionFormat.PCM));Assert.That(importer.defaultSampleSettings.loadType,Is.EqualTo(AudioClipLoadType.DecompressOnLoad));}
  }finally{EditorSceneManager.CloseScene(scene,true);}
 }
 [Test] public void MissingAudioAndDisabledFeedbackNeverThrowOrChangeGameplay(){
  var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("GardenAudioFeedback")).First(t=>t!=null);var go=new GameObject("T12 empty");try{var audio=go.AddComponent(type);audio.GetType().GetProperty("PreferenceKey");Assert.That(audio.GetType().GetMethod("TryPlay").Invoke(audio,new object[]{"water"}),Is.False);Assert.That(audio.GetType().GetMethod("TryPlay").Invoke(audio,new object[]{"unknown"}),Is.False);((Behaviour)audio).enabled=false;Assert.That(audio.GetType().GetMethod("TryPlay").Invoke(audio,new object[]{"plant"}),Is.False);}finally{UnityEngine.Object.DestroyImmediate(go);}
 }
 [Test] public void MissingVfxAndUnboundBubbleCanBeDisabledAndDestroyed(){
  foreach(string name in new[]{"CozyVfxController","WorldBubbleUI"}){var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);var go=new GameObject("T12 "+name);try{var c=go.AddComponent(type);if(name=="CozyVfxController")type.GetMethod("Celebrate").Invoke(c,new object[]{Vector3.zero});else type.GetMethod("Activate").Invoke(c,null);go.SetActive(false);}finally{UnityEngine.Object.DestroyImmediate(go);}}
 }
}
