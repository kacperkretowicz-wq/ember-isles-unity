using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
public sealed class T08ZdzislawBindingsTests
{
    [Test]
    public void SingleControllerResolvesEveryBindingAndHasSeparateHeadOwnership()
    {
        var controller=Resources.Load<AnimatorController>("Zdzislaw/Zdzislaw_T08_Visuals");Assert.That(controller,Is.Not.Null);
        Assert.That(Resources.Load<AnimatorController>("Zdzislaw/Zdzislaw_T08"),Is.Null,"Duplicate controller must not return");
        Assert.That(controller.animationClips.Length,Is.EqualTo(7));
        var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/MojOgrodekSprite.unity");
        try
        {
            var root=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>(true)).Single(c=>c && c.GetType().Name=="GardenZdzislawObservation").transform;
            foreach(var clip in controller.animationClips)
            {
                bool gaze=clip.name.Contains("Gaze");
                foreach(var b in AnimationUtility.GetCurveBindings(clip))
                {
                    string relative=b.path.StartsWith("Visuals/")?b.path.Substring(8):b.path;
                    Assert.That(b.path.StartsWith("Visuals/"),Is.True,b.path);
                    Assert.That(root.Find(b.path),Is.Not.Null,b.path);
                    Assert.That(relative.Contains("/head"),Is.EqualTo(gaze),clip.name+":"+b.path);
                    Assert.That(relative.Contains("leg") || relative.Length==0,Is.False,b.path);
                }
            }
            var note=controller.animationClips.Single(c=>c.name.Contains("_Note"));Assert.That(note.length,Is.EqualTo(1.8f).Within(.001f));
            Assert.That(AnimationUtility.GetAnimationClipSettings(note).loopTime,Is.False);
            Assert.That(controller.layers.Select(l=>l.name),Is.EqualTo(new[]{"Base Layer","Gaze"}));
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
}
