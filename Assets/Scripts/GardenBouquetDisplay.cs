using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Renders the two real bouquet reservations using original ready-phase plant sprites.
/// The component owns only presentation; it never awards progress or changes bouquet ownership.
/// </summary>
public sealed class GardenBouquetDisplay : MonoBehaviour
{
    public NativeGarden garden;
    public GardenBouquets bouquets;
    public Transform displayRoot;
    public Transform[] slots = new Transform[GardenBouquets.LocalTableSlots];
    public Sprite ribbonVessel, jarVessel;
    public Material stemMaterial;
    [Min(.1f)] public float stemHeight = .75f;
    [Min(.05f)] public float vesselHeight = .24f;
    [Min(.05f)] public float ribbonHeight = .19f;
    // Zero follows the existing garden depth formula at the table's foot.
    public int sortingOrder;
    public string sortingLayerName = "Default";

    sealed class SlotVisual
    {
        public GameObject root;
        public SortingGroup group;
        public SpriteRenderer[] stems;
        public SpriteRenderer vessel;
        public BoxCollider2D hit;
        public int bouquetId;
    }

    readonly SlotVisual[] visuals = new SlotVisual[GardenBouquets.LocalTableSlots];
    readonly Transform[] generatedSlots = new Transform[GardenBouquets.LocalTableSlots];
    GardenBouquets subscribed;

    public int VisibleCount { get; private set; }
    public int RenderedStemCount { get; private set; }
    public int VisibleVesselCount { get; private set; }

    void Awake()
    {
        ResolveReferences();
        EnsureVisuals();
    }

    void OnEnable()
    {
        ResolveReferences();
        Subscribe();
        Refresh();
    }

    // NativeGarden may load its save after this component's OnEnable.
    void Start() => Refresh();

    void ResolveReferences()
    {
        if (!garden && bouquets) garden = bouquets.garden;
        if (!bouquets && garden) bouquets = garden.GetComponent<GardenBouquets>();
        if (!displayRoot) displayRoot = transform;
    }

    void Subscribe()
    {
        if (subscribed == bouquets) return;
        if (subscribed) subscribed.Changed -= Refresh;
        subscribed = bouquets;
        if (subscribed) subscribed.Changed += Refresh;
    }

    void OnDisable()
    {
        if (subscribed) subscribed.Changed -= Refresh;
        subscribed = null;
        foreach (var visual in visuals) if (visual?.root) visual.root.SetActive(false);
        VisibleCount = RenderedStemCount = VisibleVesselCount = 0;
    }

    void OnDestroy()
    {
        if (subscribed) subscribed.Changed -= Refresh;
        for (int i = 0; i < visuals.Length; i++)
        {
            bool inGeneratedSlot = generatedSlots[i] && visuals[i]?.root &&
                visuals[i].root.transform.IsChildOf(generatedSlots[i]);
            if (!inGeneratedSlot && visuals[i]?.root) Destroy(visuals[i].root);
            if (generatedSlots[i]) Destroy(generatedSlots[i].gameObject);
        }
    }

    void EnsureVisuals()
    {
        if (slots == null || slots.Length != visuals.Length)
        {
            var old = slots;
            slots = new Transform[visuals.Length];
            if (old != null) Array.Copy(old, slots, Math.Min(old.Length, slots.Length));
        }
        for (int i = 0; i < visuals.Length; i++)
        {
            if (!slots[i])
            {
                if (generatedSlots[i]) slots[i] = generatedSlots[i];
                else
                {
                    var slot = new GameObject("Miejsce bukietu " + (i + 1));
                    slot.transform.SetParent(displayRoot ? displayRoot : transform, false);
                    slot.transform.localPosition = new Vector3(i == 0 ? -.48f : .48f, .12f, 0);
                    slots[i] = slot.transform;
                    generatedSlots[i] = slot.transform;
                }
            }
            if (visuals[i]?.root)
            {
                if (visuals[i].root.transform.parent != slots[i]) visuals[i].root.transform.SetParent(slots[i], false);
                continue;
            }
            var root = new GameObject("Kompozycja bukietu " + (i + 1));
            root.transform.SetParent(slots[i], false);
            var visual = new SlotVisual {
                root = root,
                group = root.AddComponent<SortingGroup>(),
                hit = root.AddComponent<BoxCollider2D>(),
                stems = new SpriteRenderer[3]
            };
            visual.hit.isTrigger = true;
            for (int n = 0; n < visual.stems.Length; n++)
            {
                var stem = new GameObject("Łodyga " + (n + 1));
                stem.transform.SetParent(root.transform, false);
                visual.stems[n] = stem.AddComponent<SpriteRenderer>();
            }
            var vessel = new GameObject("Naczynie kompozycji");
            vessel.transform.SetParent(root.transform, false);
            visual.vessel = vessel.AddComponent<SpriteRenderer>();
            visuals[i] = visual;
            root.SetActive(false);
        }
    }

    public void Refresh()
    {
        ResolveReferences();
        if (isActiveAndEnabled) Subscribe();
        EnsureVisuals();
        VisibleCount = RenderedStemCount = VisibleVesselCount = 0;
        var entries = bouquets ? bouquets.DisplayPending : Array.Empty<GardenBouquet>();
        for (int i = 0; i < visuals.Length; i++)
        {
            var visual = visuals[i];
            var bouquet = i < entries.Length ? entries[i] : null;
            bool show = isActiveAndEnabled && garden && garden.speciesCatalog && bouquet != null;
            visual.root.SetActive(show);
            visual.bouquetId = show ? bouquet.id : 0;
            if (!show) continue;
            visual.group.sortingLayerName = sortingLayerName;
            visual.group.sortingOrder = sortingOrder != 0 ? sortingOrder :
                5000 - Mathf.RoundToInt((displayRoot ? displayRoot.position.y : transform.position.y) / Mathf.Sin(.72f) * 100) + 30;
            bool inJar = bouquet.vessel == "jar";
            // A glass vessel stands upright; the hand-tied bunch rests with a slight lean.
            // Both remain anchored to the saved tabletop point.
            visual.root.transform.localRotation = Quaternion.Euler(0, 0, inJar ? 0 : -6);
            int count = Math.Min(3, bouquet.stems?.Length ?? 0);
            int rendered = 0;
            for (int n = 0; n < visual.stems.Length; n++)
            {
                var renderer = visual.stems[n];
                var definition = n < count ? garden.speciesCatalog.Find(bouquet.stems[n].id) : null;
                var ready = definition?.phases != null && definition.phases.Length > 3 ? definition.phases[3] : null;
                renderer.sprite = ready;
                renderer.enabled = ready;
                if (!ready) continue;
                rendered++;
                bool round = bouquet.shape == "round";
                float signed = count == 2 ? (n == 0 ? -1 : 1) : n - 1;
                float angle = signed * (round ? 6 : 12);
                float heightVariation = count == 2 ? (n == 0 ? 1.02f : .94f) :
                    (round ? (n == 1 ? 1.08f : .97f) : (n == 0 ? 1.03f : n == 1 ? .91f : 1.1f));
                float baseY = inJar ? Mathf.Max(.05f, vesselHeight) * .54f : 0;
                // Cut stems meet inside the neck/tie instead of reading as separate
                // miniature ground plants spread across the tabletop.
                var anchor = new Vector3(signed * (round ? .018f : .03f), baseY + (n == 1 ? .015f : 0), 0);
                FitAtBase(renderer, Mathf.Max(.1f, stemHeight) * heightVariation, anchor, angle);
                renderer.sortingOrder = n * 2;
                renderer.sortingLayerName = sortingLayerName;
                if (stemMaterial) renderer.sharedMaterial = stemMaterial;
            }
            var vesselSprite = inJar ? jarVessel : ribbonVessel;
            visual.vessel.sprite = vesselSprite;
            visual.vessel.enabled = vesselSprite;
            if (vesselSprite)
            {
                float height = inJar ? Mathf.Max(.05f, vesselHeight) : Mathf.Max(.05f, ribbonHeight);
                FitAtBase(visual.vessel, height, new Vector3(0, inJar ? 0 : .095f, 0), 0);
                visual.vessel.sortingOrder = 8;
                visual.vessel.sortingLayerName = sortingLayerName;
                if (rendered > 0) VisibleVesselCount++;
            }
            // Collider covers the composition in its own 2D plane, with no 3D billboard.
            float compositionHeight = stemHeight * 1.15f + (inJar ? vesselHeight * .54f : .02f);
            visual.hit.size = new Vector2(Mathf.Max(.48f, stemHeight * .95f), Mathf.Max(.4f, compositionHeight));
            visual.hit.offset = new Vector2(0, compositionHeight * .48f);
            visual.hit.enabled = rendered > 0;
            visual.root.SetActive(rendered > 0);
            if (rendered > 0) VisibleCount++;
            RenderedStemCount += rendered;
        }
    }

    static void FitAtBase(SpriteRenderer renderer, float height, Vector3 anchor, float angle)
    {
        var bounds = renderer.sprite.bounds;
        float scale = height / Mathf.Max(.001f, bounds.size.y);
        var rotation = Quaternion.Euler(0, 0, angle);
        // Source plant pivots vary; compensate so every lower stem remains anchored
        // in the composition instead of floating or revolving around the image center.
        var pivotCorrection = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, 0);
        renderer.transform.localScale = Vector3.one * scale;
        renderer.transform.localRotation = rotation;
        renderer.transform.localPosition = anchor + rotation * pivotCorrection;
    }

    public bool OwnsHit(Transform hit)
    {
        if (!hit) return false;
        foreach (var visual in visuals)
            if (visual?.root && visual.root.activeSelf && (hit == visual.root.transform || hit.IsChildOf(visual.root.transform))) return true;
        return false;
    }

    public int BouquetAtHit(Transform hit)
    {
        if (!hit) return 0;
        foreach (var visual in visuals)
            if (visual?.root && visual.root.activeSelf && (hit == visual.root.transform || hit.IsChildOf(visual.root.transform))) return visual.bouquetId;
        return 0;
    }
}
