#if UNITY_5_3_OR_NEWER
using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Ogrodek.Tests.Core
{
    // „Urządź” w Unity (T26; Docs/Plan/MODEL_URZADZ.md): sprite'y z Resources = katalog, siatka = GardenLayoutData,
    // NativeGarden (zakup, schowek, cofnięcie, zadanie fabuły „decor”) i widok w świecie (pivot w polu, cień, sortowanie wg Y, ghost, przeszkody sceny).
    public class CoreDecorUnityTests
    {
        static object Bed(GameObject parent, int index, string species)
        {
            var root = new GameObject("Rabatka " + (index + 1));
            root.transform.SetParent(parent.transform, false);
            var soil = new GameObject("ziemia").AddComponent<SpriteRenderer>();
            soil.transform.SetParent(root.transform, false);
            var bed = G.New("GardenBed");
            G.Set(bed, "root", root.transform);
            G.Set(bed, "soil", soil);
            G.Set(bed, "flowers", new SpriteRenderer[0]);
            G.Set(bed, "phases", new Sprite[4]);
            G.Set(bed, "rule", Rules.Rule(species));
            return bed;
        }

        // Zapis na stopniu 7 z monetami i rozdziałem 3 fabuły („Ogród pełen gości”: Postaw 2 ozdoby w ogrodzie).
        static object State()
        {
            var state = Saves.EmptyStart();
            G.Set(state, "wisdom", G.Get<int>(G.Items(G.StaticField("GardenProgressionSourceData", "Levels"))[6], "points"));
            G.Set(state, "carePoints", 0);
            G.Set(G.Get(state, "progression"), "celebrated", 7);
            G.Set(state, "coins", 1000);
            var story = G.New("GardenStoryState");
            G.Set(story, "chapter", 2);
            G.Set(state, "story", story);
            return state;
        }

        static (GameObject root, Component garden, Component teller, Transform world) Garden(object state)
        {
            var go = new GameObject("t26-urzadz");
            go.SetActive(false);
            var world = new GameObject("Świat 2.5D").transform;
            world.SetParent(go.transform, false);
            world.localScale = Vector3.one * .58946604f;
            var garden = (Component)go.AddComponent(G.T("NativeGarden"));
            var teller = (Component)go.AddComponent(G.T("GardenStory"));
            G.Set(teller, "garden", garden);
            G.Set(teller, "book", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenStoryBook.asset"));
            G.Set(garden, "story", teller);
            G.Set(garden, "state", state);
            G.Set(garden, "speciesCatalog", AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenSpeciesCatalog.asset"));
            var plants = Saves.Plants(state);
            var beds = Array.CreateInstance(G.T("GardenBed"), plants.Length);
            for (int i = 0; i < plants.Length; i++) beds.SetValue(Bed(world.gameObject, i, G.Get<string>(plants[i], "species")), i);
            G.Set(garden, "beds", beds);
            G.CallOn(teller, "Ensure");
            return (go, garden, teller, world);
        }

        static T Quiet<T>(Func<T> action)
        {
            bool ignored = LogAssert.ignoreFailingMessages;
            try { LogAssert.ignoreFailingMessages = true; return action(); }
            finally { LogAssert.ignoreFailingMessages = ignored; }
        }

        [Test]
        public void ResourceSpritesAreTheCatalogOriginals()
        {
            var set = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Resources/GardenDecorSprites.asset");
            Assert.That(set, Is.Not.Null, "Assets/Resources/GardenDecorSprites.asset");
            Assert.That(Resources.Load("GardenDecorSprites"), Is.SameAs(set), "widok ładuje zestaw z Resources (działa w buildzie)");
            foreach (var type in G.Items(G.StaticField("GardenDecor", "Catalog")))
            {
                string id = G.Get<string>(type, "id");
                var sprite = (Sprite)G.CallOn(set, "Find", id);
                Assert.That(sprite, Is.Not.Null, id);
                Assert.That(AssetDatabase.GetAssetPath(sprite), Is.EqualTo(G.Get<string>(type, "sprite")), id);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(100).Within(.01f), id);
                Assert.That(sprite.pivot.y / sprite.rect.height, Is.LessThan(.35f), id + ": pivot w podstawie");
            }
        }

        [Test]
        public void DecorGridUsesTheSameBedSlotsAsTheScene()
        {
            var layout = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/GardenLayoutData.asset");
            var slots = G.Items(G.Get(layout, "slots"));
            for (int i = 0; i < 24; i++)
            {
                var (x, z) = ((double, double))G.Call("GardenDecorLayout", "PlotSlot", i);
                Assert.That(x, Is.EqualTo(G.Get<float>(slots[i], "x")).Within(.001), "slot " + i + " x");
                Assert.That(z, Is.EqualTo(G.Get<float>(slots[i], "z")).Within(.001), "slot " + i + " z");
            }
        }

        [Test]
        public void NativeGardenBuysStoresAndUndoesAndTheStoryCountsPlacedDecor()
        {
            var state = State();
            var (root, garden, teller, _) = Garden(state);
            try
            {
                var chapter = G.Get(teller, "Current");
                Assert.That(G.Get<string>(chapter, "id"), Is.EqualTo("garden_friends"), "rozdział 3: Ogród pełen gości");
                int decor = Array.FindIndex(G.Items(G.Get(chapter, "tasks")), t => G.Get<string>(t, "kind") == "decor");
                int Progress() => (int)G.CallOn(teller, "TaskProgress", decor);
                Assert.That(Progress(), Is.Zero);
                Assert.That((bool)G.Get(garden, "DecorOpen"), Is.True);

                var preview = G.CallOn(garden, "PreviewDecor", "bench", 2.0, 8.5, 0, 0L);
                Assert.That((G.Get<bool>(preview, "ok"), Saves.Coins(state)), Is.EqualTo((true, 1000)), "podgląd nie pobiera monet");

                var bought = Quiet(() => G.CallOn(garden, "BuyDecor", "bench", 2.0, 8.5, 0));
                Assert.That(G.Get<bool>(bought, "ok"), Is.True, G.Get<string>(bought, "message"));
                Assert.That(Saves.Coins(state), Is.EqualTo(850));
                Assert.That(G.Get<string>(garden, "LastStatus"), Does.StartWith("Kupiono: Zielona ławka (150 monet)."));
                Assert.That(G.Get<bool>(Quiet(() => G.CallOn(garden, "BuyDecor", "planter", .5, 8.5, 0)), "ok"), Is.True);
                Assert.That(Progress(), Is.EqualTo(2), "„Postaw 2 ozdoby w ogrodzie” liczy ozdoby stojące w ogrodzie");

                var blocked = Quiet(() => G.CallOn(garden, "BuyDecor", "planter", -4.05, -3.2, 0));
                Assert.That((G.Get<bool>(blocked, "ok"), Saves.Coins(state)), Is.EqualTo((false, 810)));
                Assert.That(G.Get<string>(garden, "LastStatus"), Is.EqualTo("Tu jest rabatka."));

                long bench = G.Get<long>(G.Items(G.Get(G.Get(state, "decor"), "items"))[0], "id");
                Assert.That(G.Get<bool>(Quiet(() => G.CallOn(garden, "StoreDecor", bench)), "ok"), Is.True);
                Assert.That(Progress(), Is.EqualTo(1), "schowana ozdoba nie stoi w ogrodzie");
                Assert.That(((Array)G.CallOn(garden, "DecorStored")).Length, Is.EqualTo(1));
                Assert.That(G.Get<bool>(Quiet(() => G.CallOn(garden, "UndoDecor")), "ok"), Is.True);
                Assert.That(Progress(), Is.EqualTo(2));

                Assert.That(G.Get<bool>(Quiet(() => G.CallOn(garden, "StoreDecor", bench)), "ok"), Is.True);
                Quiet(() => { G.CallOn(garden, "CloseDecor"); return 0; });
                Assert.That(G.Get<string>(G.Get(G.Get(state, "decor"), "undo"), "kind"), Is.Empty, "zamknięcie „Urządź” utrwala zmiany");
                Assert.That(G.Get<bool>(Quiet(() => G.CallOn(garden, "UndoDecor")), "ok"), Is.False);
                Assert.That((Progress(), Saves.Coins(state)), Is.EqualTo((1, 810)), "ławka zostaje w schowku, monety bez zmian");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void ViewStandsDecorOnTheGroundWithShadowDepthAndGhost()
        {
            var state = State();
            var (root, garden, _, world) = Garden(state);
            try
            {
                var view = (Component)root.AddComponent(G.T("GardenDecorView"));
                G.Set(view, "world", world);
                G.CallOn(view, "Configure", garden);
                Assert.That(world.Find("Urządź · ozdoby"), Is.Null, "pusty ogród: widok nic nie dokłada do sceny");
                Assert.That(G.Get<bool>(G.Call("GardenDecor", "BuyAndPlace", state, "bench", 2.0, 8.5, 1, Saves.Now, null), "ok"), Is.True);
                Assert.That(G.Get<bool>(G.Call("GardenDecor", "BuyAndPlace", state, "lantern", -12.5, -2.5, 0, Saves.Now, null), "ok"), Is.True);
                Assert.That(G.Get<bool>(G.Call("GardenDecor", "BuyAndPlace", state, "path", .5, 9.5, 0, Saves.Now, null), "ok"), Is.True);
                G.CallOn(view, "Refresh");
                Assert.That(G.Get<int>(view, "Count"), Is.EqualTo(3));
                float scale = (float)G.StaticField("GardenDecorView", "SpriteScale");
                Assert.That(scale, Is.EqualTo(1.4726f).Within(.001f), "96 px = jedno pole siatki");
                foreach (var item in G.Items(G.Get(G.Get(state, "decor"), "items")))
                {
                    long id = G.Get<long>(item, "id");
                    var o = (GameObject)G.CallOn(view, "ObjectOf", id);
                    Assert.That(o, Is.Not.Null);
                    var expected = world.TransformPoint((Vector3)G.Call("GardenNavigation", "World", new Vector2(G.Get<float>(item, "x"), G.Get<float>(item, "z"))));
                    Assert.That(Vector3.Distance(o.transform.position, expected), Is.LessThan(1e-4f), "pivot (podstawa) stoi w środku pola");
                    Assert.That(o.transform.localScale.x, Is.EqualTo(scale).Within(1e-5f));
                    var group = o.GetComponent<SortingGroup>();
                    Assert.That(group, Is.Not.Null);
                    Assert.That(group.sortingOrder, Is.EqualTo(5000 - Mathf.RoundToInt(o.transform.position.y / Mathf.Sin(.72f) * 100)), "sortowanie wg Y podstawy, jak rabaty");
                    Assert.That(o.GetComponent<SpriteRenderer>().flipX, Is.EqualTo(G.Get<int>(item, "rot") % 2 == 1));
                    var shadow = (Component)G.CallOn(view, "ShadowOf", id);
                    bool flat = G.Get<string>(item, "type") == "path";
                    Assert.That(shadow == null, Is.EqualTo(flat), "cień pod każdą bryłą; płaska płytka bez cienia");
                    if (shadow != null)
                    {
                        Assert.That(G.Get<Transform>(shadow, "groundTarget"), Is.SameAs(o.transform), "cień przypięty do podstawy");
                        Assert.That(G.Get<Color>(shadow, "tint").a, Is.LessThanOrEqualTo(.28f), "biblia r.8: alfa cienia ≤ 0,28");
                    }
                }
                // Bliżej kamery (niżej na ekranie) = rysowany później.
                var lantern = ((GameObject)G.CallOn(view, "ObjectOf", 2L)).GetComponent<SortingGroup>();
                var bench = ((GameObject)G.CallOn(view, "ObjectOf", 1L)).GetComponent<SortingGroup>();
                Assert.That(bench.sortingOrder, Is.GreaterThan(lantern.sortingOrder), "ławka (z = 8,5) stoi bliżej kamery niż latarenka (z = −2,5)");

                G.CallOn(view, "ShowGhost", "pond", 3f, 8f, 0, false);
                Assert.That(G.Get<bool>(view, "GhostVisible"), Is.True);
                G.CallOn(view, "HideGhost");
                Assert.That(G.Get<bool>(view, "GhostVisible"), Is.False);

                Assert.That(G.Get<bool>(G.Call("GardenDecor", "Store", state, 1L), "ok"), Is.True);
                G.CallOn(view, "Refresh");
                Assert.That(G.Get<int>(view, "Count"), Is.EqualTo(2), "schowana ozdoba znika ze świata");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void SceneLayoutBlocksScenePathTreesAndBasiaTable()
        {
            var state = State();
            var (root, garden, _, _) = Garden(state);
            // Aktywna „scena” z własnym światem: ścieżka (LineRenderer w obiekcie „Ścieżka…”), drzewo i stół Basi z rekwizytów sceny.
            var scene = new GameObject("t26-scena");
            try
            {
                var world = new GameObject("Świat 2.5D").transform; world.SetParent(scene.transform, false); world.localScale = Vector3.one * .58946604f;
                Vector3 At(float x, float z) => (Vector3)G.Call("GardenNavigation", "World", new Vector2(x, z));
                var path = new GameObject("Ścieżka od furtki do domku").transform; path.SetParent(world, false);
                var line = new GameObject("Piaskowa nawierzchnia").AddComponent<LineRenderer>(); line.transform.SetParent(path, false);
                line.useWorldSpace = true; line.positionCount = 2;
                line.SetPositions(new[] { world.TransformPoint(At(-4.9f, 1.9f)), world.TransformPoint(At(-8.5f, -3.2f)) });
                SpriteRenderer Prop(string name, string sprite, float scale, float x, float z)
                {
                    var prop = new GameObject(name).AddComponent<SpriteRenderer>(); prop.transform.SetParent(world, false);
                    prop.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(sprite); prop.transform.localScale = Vector3.one * scale; prop.transform.localPosition = At(x, z);
                    Assert.That(prop.sprite, Is.Not.Null, sprite);
                    return prop;
                }
                // Pivot rekwizytu na dole rysunku = przedni narożnik podstawy; środek podstawy pół boku dalej od kamery.
                Prop("tree-test", "Assets/ImportedEmber/gold-tree.png", 1.655f, 10.5f, 9.5f);
                Prop("table", "Assets/ImportedEmber/table.png", 1.696f, -10.5f, 9.5f);
                var view = (Component)root.AddComponent(G.T("GardenDecorView"));
                G.Set(view, "world", world);
                G.CallOn(view, "Configure", garden);
                var layout = G.CallOn(view, "SceneLayout");
                string Error(double x, double z) => (string)G.CallOn(layout, "PlacementError", state, G.Call("GardenDecor", "Find", "planter"), x, z, 0, 0L);
                Assert.That(Error(-8.5, -2.5), Is.EqualTo("Tu biegnie ścieżka."), "ścieżka sceny");
                Assert.That(Error(-9.5, 3.5), Is.Null, "droga z banku JS nie obowiązuje, gdy scena ma własną ścieżkę");
                Assert.That(Error(9.5, 8.5), Is.EqualTo("Tu rośnie drzewo."));
                Assert.That(Error(-11.5, 8.5), Is.EqualTo("Tu stoi stół Basi."));
                Assert.That(Error(.5, 9.5), Is.Null);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(scene); }
        }
    }
}
#endif
