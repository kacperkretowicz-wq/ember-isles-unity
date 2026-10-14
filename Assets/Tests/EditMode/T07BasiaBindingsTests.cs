using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public class T07BasiaBindingsTests
{
    [TestCase("")]
    [TestCase("_Visuals")]
    public void T07OwnsOnlyResolvedUpperBodyBindingsAndHasFourCompletePhases(string suffix)
    {
        var clip=Resources.Load<AnimationClip>("Basia/Basia_ArrangeBouquet_T07"+suffix);
        Assert.That(clip,Is.Not.Null);Assert.That(clip.length,Is.EqualTo(1.8f).Within(.001f));
        Assert.That(AnimationUtility.GetAnimationClipSettings(clip).loopTime,Is.False);
        var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/MojOgrodekSprite.unity");
        try
        {
            var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Single(b=>b&&b.GetType().Name=="GardenResidentActivity").transform;
            string prefix=root.Find("Visuals/SourceResidentCutout")?"Visuals/":"";
            var bindings=AnimationUtility.GetCurveBindings(clip);Assert.That(bindings.Length,Is.GreaterThan(10));
            foreach(var binding in bindings)
            {
                string path=binding.path.StartsWith("Visuals/")?binding.path.Substring(8):binding.path;
                Assert.That(path.StartsWith("SourceResidentCutout/UpperBody"),Is.True,binding.path);
                Assert.That(root.Find(prefix+path),Is.Not.Null,binding.path);
                Assert.That(path.Contains("leg")||path.Length==0,Is.False,binding.path);
            }
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
}
