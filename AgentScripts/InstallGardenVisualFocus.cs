using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Call Apply in the existing sprite garden, in Edit Mode. Repeated calls reuse all generated objects.</summary>
public static class InstallGardenVisualFocus
{
    const string ShadowMaterialPath = "Assets/Materials/GardenContactShadow.mat";
    const string ShadowRootName = "Kontakt z ziemią · ciepłe cienie";

    sealed class FlowerState
    {
        public SpriteRenderer renderer;
        public Sprite sprite;
        public Vector3 position, scale;
        public Quaternion rotation;
        public bool enabled;
    }

    static FlowerState[] CaptureFlowers(NativeGarden garden) => garden.beds.SelectMany(b => b.flowers).Select(f => new FlowerState {
        renderer = f, sprite = f.sprite, position = f.transform.localPosition, scale = f.transform.localScale,
        rotation = f.transform.localRotation, enabled = f.enabled
    }).ToArray();

    static void AssertFlowers(FlowerState[] before, NativeGarden garden)
    {
        var current = garden.beds.SelectMany(b => b.flowers).ToArray();
        if (current.Length != before.Length) throw new InvalidOperationException("Flower count changed during HUD/ground installation.");
        for (int i = 0; i < before.Length; i++)
        {
            var old = before[i]; var now = current[i];
            if (now != old.renderer || now.sprite != old.sprite || now.enabled != old.enabled ||
                now.transform.localPosition != old.position || now.transform.localScale != old.scale || now.transform.localRotation != old.rotation)
                throw new InvalidOperationException("An accepted flower changed during visual focus installation: " + now.name);
        }
    }

    static T Component<T>(GameObject owner) where T : Component
    {
        var value = owner.GetComponent<T>();
        return value ? value : Undo.AddComponent<T>(owner);
    }

    static CanvasGroup Visibility(GameObject owner)
    {
        var group = Component<CanvasGroup>(owner);
        Undo.RecordObject(group, "Widoczność istniejącego HUD");
        group.alpha = 1; group.interactable = true; group.blocksRaycasts = true;
        return group;
    }

    static Transform SourceSprite(Transform world, string path)
    {
        var renderer = world.GetComponentsInChildren<SpriteRenderer>(true)
            .FirstOrDefault(sr => sr.sprite && AssetDatabase.GetAssetPath(sr.sprite) == path);
        return renderer ? renderer.transform : null;
    }

    static GardenContactShadow Shadow(Transform root, Transform target, string name, Vector2 size, Vector2 offset, Material material)
    {
        var shadow = root.GetComponentsInChildren<GardenContactShadow>(true).FirstOrDefault(s => s.groundTarget == target);
        if (!shadow)
        {
            var node = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            Undo.RegisterCreatedObjectUndo(node, "Ciepły kontakt obiektu z ziemią");
            node.transform.SetParent(root, false);
            shadow = Undo.AddComponent<GardenContactShadow>(node);
        }
        Undo.RecordObject(shadow, "Ustaw cień kontaktowy");
        shadow.groundTarget = target; shadow.size = size; shadow.offset = offset;
        shadow.tint = new Color(.29f, .25f, .15f, .17f); shadow.sharedMaterial = material;
        shadow.sortingLayerName = "Default"; shadow.sortingOrder = -3990;
        var renderer = shadow.GetComponent<MeshRenderer>();
        Undo.RecordObject(renderer, "Ustaw wspólny materiał cienia");
        renderer.sharedMaterial = material; renderer.sortingLayerName = shadow.sortingLayerName;
        renderer.sortingOrder = shadow.sortingOrder;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Undo.RecordObject(shadow.transform, "Zakotwicz cień w podstawie");
        shadow.transform.localRotation = Quaternion.identity; shadow.transform.localScale = Vector3.one;
        shadow.transform.position = target.position + new Vector3(offset.x, offset.y, 0);
        // The disposable mesh is created on enable in Play Mode. No transient mesh
        // reference is persisted in the scene and no source texture is edited.
        EditorUtility.SetDirty(shadow); EditorUtility.SetDirty(renderer);
        return shadow;
    }

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play before installing visual focus.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/MojOgrodekSprite.unity") throw new InvalidOperationException("Open the existing Mój Ogródek sprite scene first.");
        var garden = UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include)
            .SingleOrDefault(g => g.gameObject.scene == scene);
        if (!garden || !garden.halina || !garden.hud || !garden.safeArea || !garden.journal || !garden.journal.progressHint ||
            !garden.statusLabel || !garden.bedLabel || !garden.actionLabel || !garden.waterButton || !garden.harvestButton || !garden.weatherButton ||
            garden.tabs == null || garden.tabs.Length != 4 || garden.tabs.Any(b => !b) || garden.journal.progressHint.transform.parent == garden.safeArea)
            throw new InvalidOperationException("The existing source HUD, four entrances and journal must be installed first.");
        var world = garden.halina.parent;
        var basia = world.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Basia");
        var zdzislaw = world.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Pan Zdzisław");
        var table = SourceSprite(world, "Assets/ImportedEmber/table.png");
        var lantern = world.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Latarnia przy ganku");
        if (!basia || !zdzislaw || !table || !lantern || !garden.well)
            throw new InvalidOperationException("Existing Basia, Zdzisław, table, well and porch lantern are required; no replacement props will be created.");
        var shader = Shader.Find("Sprites/Default");
        if (!shader) throw new InvalidOperationException("The garden's built-in sprite shader is unavailable.");
        var flowers = CaptureFlowers(garden);
        var originalButtons = garden.hud.GetComponentsInChildren<UnityEngine.UI.Button>(true);
        var listenerCounts = originalButtons.Select(b => b.onClick.GetPersistentEventCount()).ToArray();
        Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Czytelny ogród i kontakt z ziemią");
        // Record the existing UI before the focused layout routine adjusts its slots.
        Undo.RecordObjects(garden.hud.GetComponentsInChildren<RectTransform>(true), "Kompaktowy HUD ogrodu");
        Undo.RecordObjects(garden.hud.GetComponentsInChildren<UnityEngine.UI.Text>(true), "Czytelne etykiety ogrodu");

        var focus = Component<GardenHudFocus>(garden.gameObject); Undo.RecordObject(focus, "Podłącz prezentację HUD");
        focus.garden = garden; focus.currencyRow = garden.coinsLabel.transform.parent as RectTransform;
        focus.navigationRow = garden.tabs[0].transform.parent as RectTransform;
        focus.selectedBed = garden.bedLabel.transform.parent as RectTransform;
        focus.statusCard = garden.statusLabel.transform.parent as RectTransform;
        focus.taskChip = garden.journal.progressHint.transform.parent as RectTransform;
        focus.messageSeconds = 3.8f; focus.fadeSeconds = .16f;
        focus.statusVisibility = Visibility(focus.statusCard.gameObject);
        focus.statusVisibility.interactable = false; focus.statusVisibility.blocksRaycasts = false;
        focus.selectionVisibility = Visibility(focus.selectedBed.gameObject);
        focus.waterVisibility = Visibility(garden.waterButton.gameObject); focus.harvestVisibility = Visibility(garden.harvestButton.gameObject);
        focus.weatherVisibility = Visibility(garden.weatherButton.gameObject); focus.taskVisibility = Visibility(focus.taskChip.gameObject);
        focus.taskButton = Component<UnityEngine.UI.Button>(focus.taskChip.gameObject);
        var taskImage = focus.taskChip.GetComponent<UnityEngine.UI.Image>();
        if (!taskImage) throw new InvalidOperationException("The tracked task requires its existing paper background.");
        Undo.RecordObject(taskImage, "Dotykowa kapsuła Kroniki"); taskImage.raycastTarget = true;
        Undo.RecordObject(focus.taskButton, "Przycisk istniejącej Kroniki"); focus.taskButton.targetGraphic = taskImage;
        var hit = focus.taskChip.Find("Dotyk Kroniki · 64") as RectTransform;
        if (!hit)
        {
            var node = new GameObject("Dotyk Kroniki · 64", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            Undo.RegisterCreatedObjectUndo(node, "Obszar dotyku Kroniki"); node.transform.SetParent(focus.taskChip, false);
            hit = node.transform as RectTransform;
            var graphic = node.GetComponent<UnityEngine.UI.Image>(); graphic.color = Color.clear; graphic.raycastTarget = true;
            graphic.canvasRenderer.cullTransparentMesh = false;
            hit.SetAsFirstSibling();
        }
        focus.taskHitArea = hit;
        Component<GardenButtonPress>(focus.taskChip.gameObject);
        garden.journal.progressHint.fontSize = 17;
        garden.journal.progressHint.resizeTextForBestFit = true;
        garden.journal.progressHint.resizeTextMinSize = 15; garden.journal.progressHint.resizeTextMaxSize = 17;
        garden.journal.progressHint.alignment = TextAnchor.MiddleCenter;
        garden.journal.progressHint.rectTransform.anchoredPosition = Vector2.zero;
        garden.journal.progressHint.horizontalOverflow = HorizontalWrapMode.Wrap;
        garden.journal.progressHint.verticalOverflow = VerticalWrapMode.Truncate;
        garden.journal.progressHint.raycastTarget = false;
        garden.statusLabel.fontSize = 18; garden.statusLabel.alignment = TextAnchor.MiddleCenter;
        garden.statusLabel.horizontalOverflow = HorizontalWrapMode.Wrap; garden.statusLabel.verticalOverflow = VerticalWrapMode.Overflow;
        garden.statusLabel.raycastTarget = false;

        garden.bedLabel.fontSize = 22; garden.bedLabel.resizeTextForBestFit = true;
        garden.bedLabel.resizeTextMinSize = 18; garden.bedLabel.resizeTextMaxSize = 22;
        garden.bedLabel.rectTransform.anchoredPosition = new Vector2(garden.changeSpeciesButton ? -45 : 0, 12);
        garden.bedLabel.rectTransform.sizeDelta = new Vector2(garden.changeSpeciesButton ? 404 : 486, 24);
        garden.actionLabel.fontSize = 18; garden.actionLabel.rectTransform.anchoredPosition = new Vector2(0, -12);
        garden.actionLabel.rectTransform.sizeDelta = new Vector2(486, 23);
        if (garden.changeSpeciesButton)
        {
            var change = garden.changeSpeciesButton.transform as RectTransform;
            change.anchorMin = change.anchorMax = Vector2.one * .5f; change.pivot = Vector2.one * .5f;
            change.anchoredPosition = new Vector2(208, 4); change.sizeDelta = new Vector2(86, 44);
            var changeHit = change.Find("Dotyk zmiany · 64") as RectTransform;
            if (!changeHit)
            {
                var node = new GameObject("Dotyk zmiany · 64", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                Undo.RegisterCreatedObjectUndo(node, "Obszar dotyku zmiany gatunku"); node.transform.SetParent(change, false);
                changeHit = node.transform as RectTransform;
                var graphic = node.GetComponent<UnityEngine.UI.Image>(); graphic.color = Color.clear; graphic.raycastTarget = true;
                graphic.canvasRenderer.cullTransparentMesh = false; changeHit.SetAsFirstSibling();
            }
            changeHit.anchorMin = changeHit.anchorMax = Vector2.one * .5f; changeHit.pivot = Vector2.one * .5f;
            changeHit.anchoredPosition = Vector2.zero; changeHit.sizeDelta = new Vector2(86, 64);
            var text = garden.changeSpeciesButton.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (text) { text.fontSize = 18; text.rectTransform.sizeDelta = new Vector2(80, 40); text.rectTransform.anchoredPosition = Vector2.zero; }
        }
        foreach (var button in new[] { garden.waterButton, garden.harvestButton })
        {
            var text = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (text) { text.fontSize = 26; text.rectTransform.anchoredPosition = new Vector2(24, 0); }
        }
        foreach (var button in garden.tabs)
        {
            foreach (var image in button.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (image.sprite) { image.rectTransform.anchoredPosition = new Vector2(0, 10); image.rectTransform.sizeDelta = new Vector2(42, 36); }
            var text = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (text) { text.fontSize = 18; text.rectTransform.anchoredPosition = new Vector2(0, -20); text.rectTransform.sizeDelta = new Vector2(112, 24); }
        }
        focus.LayoutNow();
        // Persist the same ordering used at runtime: the full-screen Chronicle
        // shield still blocks the world/care, while navigation and basket stay above it.
        focus.KeepPersistentUiAboveDrawers();
        foreach (var component in garden.hud.GetComponentsInChildren<RectTransform>(true)) EditorUtility.SetDirty(component);
        foreach (var component in garden.hud.GetComponentsInChildren<UnityEngine.UI.Text>(true)) EditorUtility.SetDirty(component);
        EditorUtility.SetDirty(focus);

        var material = AssetDatabase.LoadAssetAtPath<Material>(ShadowMaterialPath);
        if (!material) { material = new Material(shader) { name = "Ciepły cień kontaktowy" }; AssetDatabase.CreateAsset(material, ShadowMaterialPath); }
        var shadowRoot = world.Find(ShadowRootName);
        if (!shadowRoot)
        {
            var node = new GameObject(ShadowRootName); Undo.RegisterCreatedObjectUndo(node, "Warstwa kontaktu z ziemią");
            node.transform.SetParent(world, false); shadowRoot = node.transform;
        }
        Shadow(shadowRoot, garden.halina, "Cień Haliny", new Vector2(1.08f, .27f), new Vector2(0, .035f), material);
        Shadow(shadowRoot, basia, "Cień Basi", new Vector2(.92f, .25f), new Vector2(0, .035f), material);
        Shadow(shadowRoot, zdzislaw, "Cień Zdzisława", new Vector2(.98f, .25f), new Vector2(0, .035f), material);
        Shadow(shadowRoot, garden.well, "Cień studni", new Vector2(1.65f, .43f), new Vector2(0, .025f), material);
        Shadow(shadowRoot, table, "Cień stołu", new Vector2(1.8f, .43f), new Vector2(.02f, .025f), material);
        Shadow(shadowRoot, lantern, "Cień latarni", new Vector2(.56f, .20f), new Vector2(0, .025f), material);
        AssertFlowers(flowers, garden);
        for (int i = 0; i < originalButtons.Length; i++)
            if (originalButtons[i].onClick.GetPersistentEventCount() != listenerCounts[i])
                throw new InvalidOperationException("An existing button callback changed: " + originalButtons[i].name);
        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save focused HUD and ground contacts.");
        AssetDatabase.SaveAssets();
        return "Saved visual focus: existing four entrances and care controls, compact tappable Chronicle, 3.8 s ordinary messages / pinned failures, safe-area reflow, six warm static contacts. " +
            flowers.Length + " accepted flower sprites/transforms and " + originalButtons.Length + " existing button callback counts preserved. Repeated Apply reuses all objects. Play Mode/phone validation still required.";
    }
}
