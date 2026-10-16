using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class T14StallIntegrationTests
{
    const BindingFlags Stat = BindingFlags.Public | BindingFlags.Static;
    const BindingFlags Inst = BindingFlags.Public | BindingFlags.Instance;
    Scene scene;
    string previous;
    Component garden, view;

    static Type T(string name)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new AssertionException("Brak typu " + name);
    }

    static object S(string type, string method, params object[] args)
    {
        var found = T(type).GetMethods(Stat).Where(item => item.Name == method && item.GetParameters().Length == args.Length).ToArray();
        if (found.Length != 1) throw new AssertionException(type + "." + method + " pasuje " + found.Length + " razy.");
        return found[0].Invoke(null, args);
    }

    static object F(object target, string name) => target.GetType().GetField(name, Inst | Stat).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Inst).SetValue(target, value);
    static object Prop(object target, string name) => target.GetType().GetProperty(name, Inst | Stat).GetValue(target, null);
    static object State(Component garden) => F(garden, "state");
    static object Tutorial(Component garden) => F(State(garden), "tutorial");

    static string Hash(string path)
    {
        if (!File.Exists(path)) return "missing";
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }

    Component FindGarden() => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).Single(item => item && item.GetType().Name == "NativeGarden");

    [UnitySetUp]
    public IEnumerator Setup()
    {
#if UNITY_EDITOR
        previous = UnityEditor.SessionState.GetString("MojOgrodek.ValidationSavePath", "");
        UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath", Path.Combine(Application.temporaryCachePath, "T14-" + Guid.NewGuid().ToString("N") + ".json"));
#endif
        yield return SceneManager.LoadSceneAsync("MojOgrodekSprite", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("MojOgrodekSprite");
        yield return null;
        yield return null;
        garden = FindGarden();
        view = garden.GetComponent(T("GardenTutorialView"));
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath", previous ?? "");
#endif
    }

    [UnityTest]
    public IEnumerator StallShowsThePriceThenCancelAndASecondTapDoNotSellAgain()
    {
        string profile = Path.Combine(Application.persistentDataPath, "moj-ogrodek-unity-prototype-v1.json");
        string before = Hash(profile), beforeBak = Hash(profile + ".bak"), beforeTmp = Hash(profile + ".tmp");
        Assert.That(view, Is.Not.Null);
        Assert.That(T("GardenStall").GetField("SpawnsPlayerAvatar", Stat).GetValue(null), Is.False);
        Assert.That(T("GardenTutorial").GetField("SpawnsPlayerAvatar", Stat).GetValue(null), Is.False);
        ((Behaviour)view).enabled = false;
        var save = State(garden);
        var tutorial = Tutorial(garden);
        double real = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        T("GardenCropInventory").GetMethod("Ensure", Stat, null, new[] { T("UnityGardenSave") }, null).Invoke(null, new[] { save });
        object daisy = null;
        foreach (var stock in (Array)F(save, "stock")) if ((string)F(stock, "species") == "daisy") daisy = stock;
        Assert.That(daisy, Is.Not.Null);
        Assert.That(S("GardenCropInventory", "Add", daisy, 1, "plain", null, real), Is.True);
        int coins = (int)F(save, "coins");
        int seeds = (int)F(daisy, "seeds");
        Set(tutorial, "welcomeLine", ((Array)T("GardenTutorial").GetField("WelcomeLines", Stat).GetValue(null)).Length);
        Set(tutorial, "step", "sell");
        var rules = Delegate.CreateDelegate(typeof(Func<,>).MakeGenericType(typeof(string), T("PlantRule")), garden, garden.GetType().GetMethod("RuleForSpecies", Inst));
        Assert.That(S("GardenTutorial", "PrepareCustomer", save, rules, real), Is.True);
        view.GetType().GetMethod("Redraw", Inst).Invoke(view, new object[] { real });
        var root = GameObject.Find("Samouczek");
        var open = root.GetComponentsInChildren<Button>(true).Single(button => button.name == "Stragan");
        open.onClick.Invoke();
        var stall = root.transform.Find("Stragan");
        Assert.That(stall.gameObject.activeSelf, Is.True);
        string text = string.Join("\n", stall.GetComponentsInChildren<Text>(true).Select(label => label.text));
        Assert.That(text, Does.Contain("Basia zza płotu"));
        Assert.That(text, Does.Contain("Ilość: 1"));
        Assert.That(text, Does.Contain("2 monety"));
        Assert.That(text, Does.Contain("Potwierdź"));
        Assert.That(text, Does.Not.Contain("150"));
        Assert.That(text, Does.Not.Contain("300"));
        Assert.That(root.GetComponentsInChildren<Animator>(true).Length, Is.EqualTo(0));
        ((Button)Prop(view, "StallCancelButton")).onClick.Invoke();
        Assert.That(F(save, "coins"), Is.EqualTo(coins));
        Assert.That(F(tutorial, "step"), Is.EqualTo("sell"));
        Assert.That(F(daisy, "seeds"), Is.EqualTo(seeds));
        Assert.That((string)Prop(garden, "LastStatus"), Does.Contain("anulowana"));
        view.GetType().GetMethod("Redraw", Inst).Invoke(view, new object[] { real });
        open.onClick.Invoke();
        ((Button)Prop(view, "StallConfirmButton")).onClick.Invoke();
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 2));
        Assert.That(F(tutorial, "step"), Is.EqualTo("done"));
        Assert.That(F(tutorial, "saleClaimed"), Is.True);
        Assert.That((string)Prop(garden, "LastStatus"), Does.Contain("kupiła 1 sztukę za 2 monety"));
        Assert.That(((Text)F(garden, "coinsLabel")).text, Is.EqualTo((coins + 2).ToString()));
        ((Button)Prop(view, "StallConfirmButton")).onClick.Invoke();
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 2));
        Assert.That(F(daisy, "seeds"), Is.EqualTo(seeds));
        yield return SceneManager.UnloadSceneAsync(scene);
        yield return SceneManager.LoadSceneAsync("MojOgrodekSprite", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("MojOgrodekSprite");
        yield return null;
        yield return null;
        garden = FindGarden();
        save = State(garden);
        tutorial = Tutorial(garden);
        Assert.That(F(save, "coins"), Is.EqualTo(coins + 2));
        Assert.That(F(tutorial, "step"), Is.EqualTo("done"));
        Assert.That(F(tutorial, "saleClaimed"), Is.True);
        int left = 0;
        foreach (var stock in (Array)F(save, "stock"))
        {
            if ((string)F(stock, "species") != "daisy" || F(stock, "lots") == null) continue;
            foreach (var lot in (Array)F(stock, "lots"))
                if (lot != null && (string)F(lot, "quality") == "plain") left += (int)F(lot, "count");
            Assert.That(F(stock, "seeds"), Is.EqualTo(seeds));
        }
        Assert.That(left, Is.EqualTo(0));
        Assert.That(F(((Array)F(save, "plants")).GetValue(0), "planted"), Is.True);
        var card = GameObject.Find("Samouczek");
        Assert.That(card, Is.Not.Null);
        Assert.That(card.GetComponentsInChildren<Animator>(true).Length, Is.EqualTo(0));
        Assert.That(Hash(profile), Is.EqualTo(before));
        Assert.That(Hash(profile + ".bak"), Is.EqualTo(beforeBak));
        Assert.That(Hash(profile + ".tmp"), Is.EqualTo(beforeTmp));
        yield return null;
    }
}
