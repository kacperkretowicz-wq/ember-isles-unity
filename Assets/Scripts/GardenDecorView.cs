using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Widok „Urządź” w świecie (T26; Docs/Plan/MODEL_URZADZ.md §5): ozdoby z zapisu jako sprite'y stojące na siatce gruntu i podgląd (ghost)
/// przy stawianiu. Bez lewitacji (Kacper 16.10 22:38): pivot sprite'a (w podstawie, lint w CoreDecorTests) stoi w środku pola, pod podstawą
/// ciepły cień kontaktowy (GardenContactShadow, jak reszta sceny), kolejność rysowania wg Y (CozyWorldDepth, ten sam wzór co rabaty).
/// Tworzy go NativeGarden w czasie gry — bez zmian w scenie. Przeszkody sceny (drzewa, krzewy, studnia, stół Basi, płot, ścieżka) zbiera SceneLayout.
/// </summary>
public sealed class GardenDecorView : MonoBehaviour
{
    // 96 px oryginału (_2x) = szerokość rzutu jednego pola siatki (płytka ścieżki ma dokładnie 96 px), więc skala lokalna ≈ 1,47 —
    // ta sama gęstość co rekwizyty sceny (płot 1,41, krzesło 1,44, krzewy 1,63).
    public const float CellPixels = 96f;
    public static float SpriteScale => (float)(GardenDecorLayout.ScreenWidth(1, 1) * 100.0 / CellPixels);
    // Cień kontaktowy: elipsa 80% szerokości rzutu podstawy, spłaszczona; alfa jak cienie sceny (≤ 0,28, biblia r.8).
    public const float ShadowWidth = .8f, ShadowFlatness = .42f;
    public static readonly Color ShadowTint = new Color(.29f, .25f, .15f, .17f);
    public static readonly Color GhostOk = new Color(.62f, .86f, .5f, .78f), GhostBlocked = new Color(.95f, .45f, .4f, .7f);

    public NativeGarden garden;
    public Transform world;
    public GardenDecorSprites sprites;
    public Material shadowMaterial;
    public string shadowLayer = "Default";
    public int shadowOrder = -3990;

    sealed class Placed { public GameObject root, shadowObject; public SpriteRenderer renderer; public GardenContactShadow shadow; public string type; public float x, z; public int rot; }
    readonly Dictionary<long, Placed> placed = new Dictionary<long, Placed>();
    Transform container;
    GameObject ghost; SpriteRenderer ghostRenderer; LineRenderer ghostOutline;
    GardenDecorLayout sceneLayout;

    public int Count => placed.Count;
    public bool GhostVisible => ghost && ghost.activeSelf;
    public Vector3 GhostPosition => ghost ? ghost.transform.position : Vector3.zero;

    public void Configure(NativeGarden owner)
    {
        garden = owner;
        if (!world && owner && owner.halina) world = owner.halina.parent;
        if (!sprites) sprites = GardenDecorSprites.Load();
        // Ten sam materiał, warstwa i kolejność co cienie kontaktowe sceny; bez nich — materiał sprite'ów (kolory wierzchołków).
        var existing = world ? world.GetComponentInChildren<GardenContactShadow>(true) : null;
        if (existing && existing.sharedMaterial) { shadowMaterial = existing.sharedMaterial; shadowLayer = existing.sortingLayerName; shadowOrder = existing.sortingOrder; }
        if (!shadowMaterial) { var shader = Shader.Find("Sprites/Default"); if (shader) shadowMaterial = new Material(shader) { name = "Cień ozdób" }; }
        sceneLayout = null;
        Refresh();
    }

    Transform Container()
    {
        if (container) return container;
        if (!world) return null;
        container = new GameObject("Urządź · ozdoby").transform;
        container.SetParent(world, false);
        return container;
    }

    public Sprite SpriteFor(string type)
    {
        var sprite = sprites ? sprites.Find(type) : null;
#if UNITY_EDITOR
        if (!sprite) { var entry = GardenDecor.Find(type); if (entry != null) sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(entry.sprite); }
#endif
        return sprite;
    }

    // ---------- rzut: grunt ↔ świat ----------
    public Vector3 LocalPoint(double x, double z) => GardenNavigation.World(new Vector2((float)x, (float)z));
    public Vector3 WorldPoint(double x, double z) => world ? world.TransformPoint(LocalPoint(x, z)) : LocalPoint(x, z);
    /// <summary>Punkt gruntu (x, z) pod punktem świata — do przeciągania podglądu palcem (ScreenToWorldPoint → GroundAt → PreviewDecor).</summary>
    public Vector2 GroundAt(Vector3 worldPoint) => GardenNavigation.Ground(world ? world.InverseTransformPoint(worldPoint) : worldPoint);

    // ---------- ozdoby z zapisu ----------
    /// <summary>Dopasowuje obiekty w świecie do zapisu: nowe tworzy, przestawione przesuwa, schowane i usunięte zdejmuje.</summary>
    public void Refresh()
    {
        if (!garden || garden.state == null || !world) return;
        var items = GardenDecor.Placed(garden.state);
        // Pusty ogród nie dokłada do sceny nawet kontenera (kontener powstaje przy pierwszej ozdobie albo podglądzie).
        if (items.Length == 0 && placed.Count == 0) return;
        var alive = new HashSet<long>();
        foreach (var item in items)
        {
            alive.Add(item.id);
            if (!placed.TryGetValue(item.id, out var view) || view.type != item.type) { if (view != null) Remove(view); view = Create(item); if (view == null) continue; placed[item.id] = view; }
            if (view.x != item.x || view.z != item.z || view.rot != item.rot) Place(view, item);
        }
        var gone = new List<long>();
        foreach (var pair in placed) if (!alive.Contains(pair.Key)) gone.Add(pair.Key);
        foreach (long id in gone) { Remove(placed[id]); placed.Remove(id); }
    }

    Placed Create(GardenDecorItem item)
    {
        var type = GardenDecor.Find(item.type); var sprite = SpriteFor(item.type);
        if (type == null || !sprite) return null;
        var root = new GameObject("Ozdoba · " + type.name + " #" + item.id);
        root.transform.SetParent(Container(), false);
        root.transform.localScale = Vector3.one * SpriteScale;
        var renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        root.AddComponent<CozyWorldDepth>();   // SortingGroup + kolejność wg Y podstawy (5000 − y / sin 0,72 × 100), jak rabaty i rekwizyty
        var collider = root.AddComponent<BoxCollider2D>();
        collider.size = sprite.bounds.size; collider.offset = sprite.bounds.center;
        var view = new Placed { root = root, renderer = renderer, type = item.type, rot = -1 };   // rot −1: pierwsze Place zawsze ustawia
        if (type.Shadow && shadowMaterial)
        {
            var shadowObject = new GameObject("Cień · " + type.name + " #" + item.id, typeof(MeshFilter), typeof(MeshRenderer));
            shadowObject.transform.SetParent(Container(), false);
            var shadow = shadowObject.AddComponent<GardenContactShadow>();
            shadow.groundTarget = root.transform; shadow.sharedMaterial = shadowMaterial; shadow.tint = ShadowTint;
            shadow.sortingLayerName = shadowLayer; shadow.sortingOrder = shadowOrder;
            view.shadowObject = shadowObject; view.shadow = shadow;
        }
        return view;
    }

    void Place(Placed view, GardenDecorItem item)
    {
        var type = GardenDecor.Find(item.type);
        var (w, d) = GardenDecor.Size(type, item.rot);
        view.root.transform.localPosition = LocalPoint(item.x, item.z);
        // Jeden rysunek izometryczny: obrót o 90° = lustro (rzut podstawy w×d ↔ d×w, azymut ≈ 45°).
        view.renderer.flipX = item.rot % 2 == 1;
        view.root.GetComponent<CozyWorldDepth>().Refresh();
        if (view.shadow)
        {
            float width = (float)GardenDecorLayout.ScreenWidth(w, d) * ShadowWidth;
            view.shadow.size = new Vector2(width, width * ShadowFlatness);
            view.shadow.Rebuild();
        }
        view.x = item.x; view.z = item.z; view.rot = item.rot;
    }

    void Remove(Placed view)
    {
        foreach (var o in new[] { view.root, view.shadowObject })
        {
            if (!o) continue;
            o.SetActive(false);
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }

    public GameObject ObjectOf(long id) => placed.TryGetValue(id, out var view) ? view.root : null;
    public GardenContactShadow ShadowOf(long id) => placed.TryGetValue(id, out var view) ? view.shadow : null;

    /// <summary>Ozdoba pod punktem świata (dotyk w trybie „Urządź”: przestaw albo schowaj) albo 0.</summary>
    public long ItemAt(Vector3 worldPoint)
    {
        long best = 0; float bestY = float.PositiveInfinity;
        foreach (var pair in placed)
        {
            var collider = pair.Value.root ? pair.Value.root.GetComponent<BoxCollider2D>() : null;
            if (!collider || !collider.OverlapPoint(worldPoint)) continue;
            // Kilka nachodzących rysunków: wygrywa stojący najbliżej kamery (niżej na ekranie).
            float y = pair.Value.root.transform.position.y;
            if (y < bestY) { bestY = y; best = pair.Key; }
        }
        return best;
    }

    // ---------- podgląd (ghost) ----------
    public void ShowGhost(string typeId, float x, float z, int rot, bool ok)
    {
        var type = GardenDecor.Find(typeId); var sprite = SpriteFor(typeId);
        if (type == null || !sprite || !Container()) { HideGhost(); return; }
        if (!ghost)
        {
            ghost = new GameObject("Urządź · podgląd");
            ghost.transform.SetParent(Container(), false);
            ghostRenderer = ghost.AddComponent<SpriteRenderer>();
            ghost.AddComponent<CozyWorldDepth>();
            var outline = new GameObject("Urządź · obrys pola");
            outline.transform.SetParent(Container(), false);
            ghostOutline = outline.AddComponent<LineRenderer>();
            ghostOutline.useWorldSpace = false; ghostOutline.loop = true; ghostOutline.positionCount = 4;
            ghostOutline.widthMultiplier = .07f; ghostOutline.numCapVertices = 2; ghostOutline.numCornerVertices = 2;
            ghostOutline.sharedMaterial = shadowMaterial; ghostOutline.sortingOrder = 30000;
        }
        ghost.SetActive(true); ghostOutline.gameObject.SetActive(true);
        ghost.transform.localScale = Vector3.one * SpriteScale;
        ghost.transform.localPosition = LocalPoint(x, z);
        ghostRenderer.sprite = sprite; ghostRenderer.flipX = rot % 2 == 1;
        ghostRenderer.color = ok ? new Color(1, 1, 1, .82f) : GhostBlocked;
        ghost.GetComponent<CozyWorldDepth>().Refresh();
        var rect = GardenDecor.Rect(type, x, z, rot);
        ghostOutline.SetPositions(new[] { LocalPoint(rect.x0, rect.z0), LocalPoint(rect.x1, rect.z0), LocalPoint(rect.x1, rect.z1), LocalPoint(rect.x0, rect.z1) });
        ghostOutline.startColor = ghostOutline.endColor = ok ? GhostOk : GhostBlocked;
    }

    public void HideGhost()
    {
        if (ghost) ghost.SetActive(false);
        if (ghostOutline) ghostOutline.gameObject.SetActive(false);
    }

    // ---------- układ sceny dla walidacji ----------
    /// <summary>Układ do stawiania w tej scenie: bank JS (domek, stragan, szklarnia, 24 miejsca rabat) + ścieżka sceny zamiast drogi z JS
    /// + stałe obiekty sceny (drzewa, krzewy, studnia, stół Basi, płot, furtka, latarnia) jako przeszkody.</summary>
    public GardenDecorLayout SceneLayout()
    {
        if (sceneLayout != null) return sceneLayout;
        var layout = new GardenDecorLayout();
        if (!world) return sceneLayout = layout;
        var road = new List<(double x, double z)>();
        foreach (var line in world.GetComponentsInChildren<LineRenderer>(true))
        {
            if (road.Count > 0 || !line.transform.parent || !line.transform.parent.name.StartsWith("Ścieżka", StringComparison.Ordinal)) continue;
            var points = new Vector3[line.positionCount]; line.GetPositions(points);
            foreach (var p in points) { var g = GroundAt(line.useWorldSpace ? p : line.transform.TransformPoint(p)); road.Add((g.x, g.y)); }
        }
        if (road.Count > 1) layout.SetRoad(road);
        foreach (var renderer in world.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!SceneObstacle(renderer, out string message)) continue;
            // Pivot rekwizytów sceny jest na dole rysunku = przedni narożnik podstawy; środek podstawy leży pół boku dalej od kamery.
            float width = renderer.bounds.size.x / Mathf.Max(.0001f, world.lossyScale.x);
            double side = width / GardenDecorLayout.ScreenWidth(1, 1), half = side * .4;
            var front = GroundAt(renderer.transform.position);
            layout.AddObstacle(GardenDecorRect.Around(front.x - side / 2, front.y - side / 2, half, half, 1), message);
        }
        return sceneLayout = layout;
    }

    bool SceneObstacle(SpriteRenderer renderer, out string message)
    {
        message = null;
        var t = renderer.transform;
        if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || !renderer.sprite) return false;
        if (container && t.IsChildOf(container)) return false;
        if (t.parent != world && (t.parent == null || t.parent.parent != world)) return false;
        if (t.GetComponentInParent<Animator>() || t.GetComponentInParent<Collider2D>() is BoxCollider2D box && box.gameObject.name.StartsWith("Rabatka", StringComparison.Ordinal)) return false;
        if (garden && garden.beds != null) foreach (var bed in garden.beds) if (bed?.root && t.IsChildOf(bed.root)) return false;
        string name = t.name, parent = t.parent ? t.parent.name : "";
        if (name.StartsWith("Malowana trawa", StringComparison.Ordinal) || name.StartsWith("Domek", StringComparison.Ordinal) || parent.StartsWith("Domek", StringComparison.Ordinal)) return false;
        if (renderer.bounds.size.x / Mathf.Max(.0001f, world.lossyScale.x) > 8) return false;
        message = name.Contains("tree") ? "Tu rośnie drzewo." : name.Contains("bush") ? "Tu rośnie krzew." : name.StartsWith("Studnia", StringComparison.Ordinal) ? "Tu stoi studnia."
            : name == "table" || name == "chair" ? "Tu stoi stół Basi." : name.StartsWith("Przęsło", StringComparison.Ordinal) || parent.StartsWith("Płot", StringComparison.Ordinal) ? "Tu stoi płotek."
            : name.StartsWith("Furtka", StringComparison.Ordinal) ? "Tu jest furtka." : name.StartsWith("Latarnia", StringComparison.Ordinal) ? "Tu stoi latarnia." : "Tu coś już stoi.";
        return true;
    }

    void OnDestroy()
    {
        foreach (var view in placed.Values) Remove(view);
        placed.Clear();
        foreach (var o in new[] { ghost, ghostOutline ? ghostOutline.gameObject : null, container ? container.gameObject : null })
            if (o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }
}
