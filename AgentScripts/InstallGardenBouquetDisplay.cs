using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class InstallGardenBouquetDisplay
{
    const string TargetScene = "Assets/Scenes/MojOgrodekSprite.unity";
    const string TableAsset = "Assets/ImportedEmber/table.png";
    const string RootName = "Bukiety na źródłowym stole";

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("InstallGardenBouquetDisplay requires Edit Mode.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != TargetScene)
            throw new InvalidOperationException("Open the existing " + TargetScene + " scene first.");
        var garden = UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .SingleOrDefault(g => g.gameObject.scene == scene);
        if (!garden) throw new InvalidOperationException("The current scene has no existing NativeGarden; nothing was created.");
        var bouquets = garden.bouquetService ? garden.bouquetService : garden.GetComponent<GardenBouquets>();
        if (!bouquets) throw new InvalidOperationException("Install the existing bouquet backend before its world display.");

        // Verified source: manifest id `table`, original a2-04/a2-04-table@2x.webp.
        // The current saved scene already contains its renderer near Basia.
        var tableSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TableAsset);
        if (!tableSprite) throw new InvalidOperationException("Original imported table sprite is missing.");
        var candidates = garden.halina.parent.GetComponentsInChildren<SpriteRenderer>(true);
        var table = candidates.FirstOrDefault(sr => sr.gameObject.scene == scene && sr.enabled &&
            sr.gameObject.activeInHierarchy && sr.name == "table" && AssetDatabase.GetAssetPath(sr.sprite) == TableAsset)
            ?? candidates.FirstOrDefault(sr => sr.gameObject.scene == scene && sr.enabled &&
                sr.gameObject.activeInHierarchy && AssetDatabase.GetAssetPath(sr.sprite) == TableAsset);
        if (!table)
            throw new InvalidOperationException("The original table is not visible in the current scene. No substitute table was created.");

        var root = table.transform.Find(RootName);
        if (!root)
        {
            var created = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(created, "Ustaw bukiety na źródłowym stole");
            created.transform.SetParent(table.transform, false);
            root = created.transform;
        }
        Undo.RecordObject(root, "Pozycja prezentacji bukietów");
        root.localPosition = Vector3.zero;
        root.localRotation = Quaternion.identity;
        root.localScale = Vector3.one;
        var display = root.GetComponent<GardenBouquetDisplay>();
        if (!display) display = Undo.AddComponent<GardenBouquetDisplay>(root.gameObject);
        Undo.RecordObject(display, "Podłącz prezentację bukietów");
        display.garden = garden;
        display.bouquets = bouquets;
        display.displayRoot = root;
        display.slots = new Transform[GardenBouquets.LocalTableSlots];
        display.stemHeight = .62f;
        display.vesselHeight = .22f;
        display.sortingOrder = table.sortingOrder + 12;
        display.sortingLayerName = table.sortingLayerName;
        display.stemMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PaintedPlant.mat");
        // No UI plate or closed food jar is used as a world vase.
        display.jarVessel = null;
        display.ribbonVessel = null;
        var sprite = table.sprite;
        float ppu = sprite.pixelsPerUnit;
        // The source 116x110 image was visually inspected. Points lie on the wooden
        // diamond-shaped tabletop, left/right of center, away from Basia to its right.
        var pixels = new[] { new Vector2(40, 44), new Vector2(77, 42) };
        for (int i = 0; i < display.slots.Length; i++)
        {
            string slotName = "Podstawa bukietu " + (i + 1);
            var slot = root.Find(slotName);
            if (!slot)
            {
                var created = new GameObject(slotName);
                Undo.RegisterCreatedObjectUndo(created, "Ustaw miejsce bukietu");
                created.transform.SetParent(root, false);
                slot = created.transform;
            }
            Undo.RecordObject(slot, "Dopasuj bukiet do blatu");
            slot.localPosition = new Vector3((pixels[i].x - sprite.pivot.x) / ppu,
                (sprite.rect.height - pixels[i].y - sprite.pivot.y) / ppu, 0);
            slot.localRotation = Quaternion.identity;
            slot.localScale = Vector3.one;
            display.slots[i] = slot;
            EditorUtility.SetDirty(slot);
        }
        if (garden.workshop)
        {
            Undo.RecordObject(garden.workshop, "Podłącz stół do pracowni");
            garden.workshop.display = display;
            EditorUtility.SetDirty(garden.workshop);
        }
        EditorUtility.SetDirty(root);
        EditorUtility.SetDirty(display);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save bouquet display references.");
        AssetDatabase.SaveAssets();
        // Runtime children are intentionally not spawned in Edit Mode.
        return "Two bouquet slots saved on original table at " + table.transform.position +
            "; no flower/NPC/table asset moved. Verify the tabletop composition in Play Mode.";
    }
}
