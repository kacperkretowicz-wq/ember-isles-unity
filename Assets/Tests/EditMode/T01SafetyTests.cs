using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public class T01SafetyTests
{
    [Test]
    public void LegacyAutoFixerRefusesBeforeWritingTheScene()
    {
        const string path = "Assets/Scenes/MojOgrodekSprite.unity";
        var before = File.ReadAllBytes(path);
        var type = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("SceneAutoFixer")).First(t => t != null);
        var error = Assert.Throws<TargetInvocationException>(() => type.GetMethod("Apply").Invoke(null, null));
        Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(error.InnerException.Message, Does.Contain("T02"));
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
    }
}
