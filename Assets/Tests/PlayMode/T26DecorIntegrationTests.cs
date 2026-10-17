using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// T26 „Urządź” na prawdziwej scenie (Docs/Plan/MODEL_URZADZ.md): zakup przez NativeGarden stawia ozdoby na gruncie sceny
// (pivot w polu, cień kontaktowy przy podstawie, kolejność wg Y), anulowanie podglądu nie pobiera monet, cofnięcie oddaje,
// a ponowne wczytanie odtwarza ten sam wygląd. Z GPU (DISPLAY + -force-glcore) i OGRODEK_EVIDENCE_OUT zapisuje kadry do dowodów.
public class T26DecorIntegrationTests
{
    const BindingFlags Stat = BindingFlags.Public | BindingFlags.Static;
    const BindingFlags Inst = BindingFlags.Public | BindingFlags.Instance;
    Scene scene;
    string previous, savePath;
    Component garden;

    static Type T(string name)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) { var type = assembly.GetType(name); if (type != null) return type; }
        throw new AssertionException("Brak typu " + name);
    }
    static object S(string type, string method, params object[] args)
    {
        var found = T(type).GetMethods(Stat).Where(m => m.Name == method && m.GetParameters().Length == args.Length).ToArray();
        if (found.Length != 1) throw new AssertionException(type + "." + method + " pasuje " + found.Length + " razy.");
        return found[0].Invoke(null, args);
    }
    static object Call(object target, string method, params object[] args)
    {
        var found = target.GetType().GetMethods(Inst).Where(m => m.Name == method && m.GetParameters().Length == args.Length).ToArray();
        if (found.Length != 1) throw new AssertionException(target.GetType().Name + "." + method + " pasuje " + found.Length + " razy.");
        return found[0].Invoke(target, args);
    }
    static object F(object target, string name) { var field = target.GetType().GetField(name, Inst | Stat); return field != null ? field.GetValue(target) : target.GetType().GetProperty(name, Inst | Stat).GetValue(target, null); }
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Inst).SetValue(target, value);
    static object State(Component garden) => F(garden, "state");
    static int Coins(Component garden) => (int)F(State(garden), "coins");
    static bool Ok(object result) => (bool)F(result, "ok");

    Component FindGarden() => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).Single(item => item && item.GetType().Name == "NativeGarden");

    IEnumerator Load()
    {
        yield return SceneManager.LoadSceneAsync("MojOgrodekSprite", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("MojOgrodekSprite");
        yield return null;
        yield return null;
        garden = FindGarden();
    }

    IEnumerator Unload()
    {
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        yield return null;
    }

    [UnitySetUp]
    public IEnumerator Setup()
    {
#if UNITY_EDITOR
        previous = UnityEditor.SessionState.GetString("MojOgrodek.ValidationSavePath", "");
        savePath = Path.Combine(Application.temporaryCachePath, "T26-" + Guid.NewGuid().ToString("N") + ".json");
        UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath", savePath);
#endif
        yield return Load();
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        yield return Unload();
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString("MojOgrodek.ValidationSavePath", previous ?? "");
#endif
    }

    // Stopień 8 bez awansu do odebrania i monety na zakupy; samouczek zamknięty, żeby kadr był zwykłym ogrodem.
    void Prepare(int coins)
    {
        var state = State(garden);
        var levels = (Array)T("GardenProgressionSourceData").GetField("Levels", Stat).GetValue(null);
        Set(state, "wisdom", (int)F(levels.GetValue(7), "points"));
        Set(state, "carePoints", 0);
        Set(F(state, "progression"), "celebrated", 8);
        Set(state, "coins", coins);
        Set(F(state, "tutorial"), "step", "done");
        Call(garden, "RefreshState");
    }

    (float x, float z) Spot(string type, float nearX, float nearZ, int rot = 0)
    {
        var layout = Call(garden, "DecorLayout");
        var spot = S("GardenDecor", "FindFreeSpot", State(garden), type, (double)nearX, (double)nearZ, rot, layout, 6);
        Assert.That(spot, Is.Not.Null, type + " przy (" + nearX + ", " + nearZ + ")");
        return ((ValueTuple<float, float>)spot);
    }

    // Kilka ozdób w widocznej części ogrodu (przed rabatami, między domkiem a rabatami, przy ścieżce) — miejsca znajduje walidacja sceny.
    static readonly (string type, float x, float z, int rot)[] Arrangement =
    {
        ("bench", .5f, 7.5f, 0), ("planter", -1.5f, 7.5f, 0), ("lantern", 2.5f, 7.5f, 0), ("round_bush", -3.5f, 7.5f, 0), ("fence_wood", 4.5f, 7.5f, 0),
        ("flower_pot", -2.5f, -6.5f, 0), ("meadow_warm", 3.5f, -7f, 0), ("stone", -12.5f, -2.5f, 0), ("pond", -12f, 3f, 0), ("chair", -6.5f, 5.5f, 0),
    };

    List<(long id, string type, Vector3 position, int order)> Snapshot()
    {
        var view = (Component)F(garden, "decorView");
        var list = new List<(long, string, Vector3, int)>();
        foreach (var item in (Array)S("GardenDecor", "Placed", State(garden)))
        {
            long id = (long)F(item, "id");
            var o = (GameObject)Call(view, "ObjectOf", id);
            Assert.That(o, Is.Not.Null, "ozdoba " + id + " w świecie");
            list.Add((id, (string)F(item, "type"), o.transform.position, o.GetComponent<SortingGroup>().sortingOrder));
        }
        return list.OrderBy(i => i.Item1).ToList();
    }

    [UnityTest]
    public IEnumerator DecorStandsOnTheGroundAndTheReloadedGardenLooksTheSame()
    {
        Prepare(6000);
        var view = (Component)F(garden, "decorView");
        Assert.That(view, Is.Not.Null, "NativeGarden tworzy widok „Urządź” w czasie gry");
        int coins = Coins(garden);
        // Podgląd i wyjście bez zatwierdzenia nie pobierają monet (odbiór T26).
        var (px, pz) = Spot("pergola", -6f, 9f);
        var preview = Call(garden, "PreviewDecor", "pergola", (double)px, (double)pz, 0, 0L);
        Assert.That(Ok(preview), Is.True, (string)F(preview, "message"));
        Assert.That((bool)F(view, "GhostVisible"), Is.True);
        yield return Evidence("urzadz-podglad");
        Call(garden, "CloseDecor");
        Assert.That((Coins(garden), (bool)F(view, "GhostVisible")), Is.EqualTo((coins, false)));

        foreach (var (type, x, z, rot) in Arrangement)
        {
            var (sx, sz) = Spot(type, x, z, rot);
            var bought = Call(garden, "BuyDecor", type, (double)sx, (double)sz, rot);
            Assert.That(Ok(bought), Is.True, type + ": " + F(bought, "message"));
        }
        Call(garden, "CloseDecor");
        yield return null; yield return null;
        var before = Snapshot();
        Assert.That(before.Count, Is.EqualTo(Arrangement.Length));
        foreach (var (id, type, position, order) in before)
        {
            var shadow = (Component)Call(view, "ShadowOf", id);
            if (shadow == null) continue;
            Assert.That((bool)F(shadow, "IsGrounded"), Is.True, type + ": cień kontaktowy dokładnie pod podstawą");
            Assert.That(shadow.GetComponent<MeshRenderer>().enabled, Is.True, type + ": cień widoczny");
        }
        // Kolejność rysowania wg Y podstawy — niżej na ekranie (bliżej kamery) = później.
        var sorted = before.OrderByDescending(i => i.position.y).Select(i => i.order).ToArray();
        Assert.That(sorted, Is.Ordered, "sortowanie wg Y");
        yield return Evidence("urzadz-ogrod");

        // Cofnięcie ostatniego zakupu oddaje monety; nowe uruchomienie odtwarza ten sam układ.
        int spent = coins - Coins(garden);
        Assert.That(spent, Is.GreaterThan(0));
        yield return Unload();
        yield return Load();
        view = (Component)F(garden, "decorView");
        yield return null;
        var after = Snapshot();
        Assert.That(after.Select(i => (i.id, i.type, i.order)), Is.EqualTo(before.Select(i => (i.id, i.type, i.order))), "ponowne wczytanie odtwarza ozdoby");
        for (int i = 0; i < before.Count; i++) Assert.That(Vector3.Distance(after[i].position, before[i].position), Is.LessThan(1e-4f), before[i].type);
        Assert.That(Coins(garden), Is.EqualTo(coins - spent));
    }

    [UnityTest]
    public IEnumerator UndoRefundsTheLastPurchaseAndBlockedSpotsCostNothing()
    {
        Prepare(500);
        var (x, z) = Spot("planter", .5f, 7.5f);
        Assert.That(Ok(Call(garden, "BuyDecor", "planter", (double)x, (double)z, 0)), Is.True);
        Assert.That(Coins(garden), Is.EqualTo(460));
        var undo = Call(garden, "UndoDecor");
        Assert.That(Ok(undo), Is.True, (string)F(undo, "message"));
        Assert.That(Coins(garden), Is.EqualTo(500));
        yield return null;
        Assert.That((int)F(F(garden, "decorView"), "Count"), Is.Zero, "cofnięty zakup znika ze świata");
        // Na rabacie i na ścieżce sceny nie da się postawić — monety bez zmian.
        var onBed = Call(garden, "BuyDecor", "planter", -4.05, -3.2, 0);
        Assert.That((Ok(onBed), (string)F(onBed, "message"), Coins(garden)), Is.EqualTo((false, "Tu jest rabatka.", 500)));
    }

    // Kadr z kamery gry do Docs/Evidence/T26 (tylko z GPU i ustawionym OGRODEK_EVIDENCE_OUT; w -nographics test liczy bez kadru).
    IEnumerator Evidence(string name)
    {
        yield return null;
        string folder = Environment.GetEnvironmentVariable("OGRODEK_EVIDENCE_OUT");
        if (string.IsNullOrEmpty(folder) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
        var camera = (Camera)F(garden, "gardenCamera");
        Directory.CreateDirectory(folder);
        const int width = 1080, height = 2340;
        var target = new RenderTexture(width, height, 24);
        var previousTarget = camera.targetTexture; float previousAspect = camera.aspect;
        try
        {
            camera.targetTexture = target; camera.aspect = width / (float)height;
            camera.Render();
            var active = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            RenderTexture.active = active;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
        }
        finally { camera.targetTexture = previousTarget; camera.aspect = previousAspect; target.Release(); UnityEngine.Object.Destroy(target); }
    }
}
