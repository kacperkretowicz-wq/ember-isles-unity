using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Authored wood crate or barrel. The mesh is rebuilt on load so the scene does not
// store a generated bitmap. Original sprites are never modified.
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class GardenBuiltProp : MonoBehaviour
{
    public enum Shape { Crate, Barrel }
    public Shape shape = Shape.Crate;
    public Vector2 size = new Vector2(.6f, .4f);
    public Color wood = new Color(.76f, .52f, .30f, 1f);
    public Color edge = new Color(.45f, .28f, .16f, 1f);
    public Material sharedMaterial;
    public int sortingOrder;
    Mesh mesh;

    void OnEnable() => Rebuild();

    public void Rebuild()
    {
        var filter = GetComponent<MeshFilter>();
        var renderer = GetComponent<MeshRenderer>();
        if (!mesh) mesh = new Mesh { name = "T52 " + shape, hideFlags = HideFlags.DontSave };
        mesh.Clear();
        var verts = new List<Vector3>();
        var colors = new List<Color>();
        var tris = new List<int>();
        if (shape == Shape.Barrel) BuildBarrel(verts, colors, tris);
        else BuildCrate(verts, colors, tris);
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        filter.sharedMesh = mesh;
        renderer.sharedMaterial = sharedMaterial;
        renderer.sortingOrder = sortingOrder;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    void BuildCrate(List<Vector3> verts, List<Color> colors, List<int> tris)
    {
        AddRound(verts, colors, tris, size, Mathf.Min(size.x, size.y) * .16f, edge);
        AddRound(verts, colors, tris, size * .86f, Mathf.Min(size.x, size.y) * .1f, wood);
        AddBand(verts, colors, tris, .18f, .09f);
        AddBand(verts, colors, tris, -.16f, .09f);
    }

    void BuildBarrel(List<Vector3> verts, List<Color> colors, List<int> tris)
    {
        AddEllipse(verts, colors, tris, Vector2.zero, size, edge);
        AddEllipse(verts, colors, tris, Vector2.zero, size * .88f, wood);
        var cap = new Vector2(size.x * .74f, size.y * .32f);
        var capCenter = new Vector2(0f, size.y * .2f);
        AddEllipse(verts, colors, tris, capCenter, cap, edge);
        var lip = new Color(Mathf.Min(1f, wood.r * 1.18f), Mathf.Min(1f, wood.g * 1.12f), Mathf.Min(1f, wood.b * 1.05f), 1f);
        AddEllipse(verts, colors, tris, capCenter, cap * .7f, lip);
        AddHoop(verts, colors, tris, .02f);
        AddHoop(verts, colors, tris, -.28f);
    }

    void AddBand(List<Vector3> verts, List<Color> colors, List<int> tris, float along, float thickNorm)
    {
        float y = along * size.y * .5f;
        float thick = Mathf.Max(.02f, thickNorm * size.y * .5f);
        float half = size.x * .38f;
        int start = verts.Count;
        verts.Add(new Vector3(-half, y - thick, 0));
        verts.Add(new Vector3(half, y - thick, 0));
        verts.Add(new Vector3(half, y + thick, 0));
        verts.Add(new Vector3(-half, y + thick, 0));
        for (int i = 0; i < 4; i++) colors.Add(edge);
        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
    }

    static void AddEllipse(List<Vector3> verts, List<Color> colors, List<int> tris, Vector2 center, Vector2 full, Color color)
    {
        const int Segments = 24;
        int start = verts.Count;
        verts.Add(center);
        colors.Add(color);
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            verts.Add(center + new Vector2(Mathf.Cos(angle) * full.x * .5f, Mathf.Sin(angle) * full.y * .5f));
            colors.Add(color);
        }
        for (int i = 0; i < Segments; i++)
        {
            tris.Add(start);
            tris.Add(start + 1 + i);
            tris.Add(start + 1 + (i + 1) % Segments);
        }
    }

    void AddHoop(List<Vector3> verts, List<Color> colors, List<int> tris, float along)
    {
        float y = along * size.y * .5f;
        float half = size.x * .47f;
        float thick = Mathf.Max(.02f, size.y * .055f);
        int start = verts.Count;
        verts.Add(new Vector3(-half, y - thick, 0));
        verts.Add(new Vector3(half, y - thick, 0));
        verts.Add(new Vector3(half, y + thick, 0));
        verts.Add(new Vector3(-half, y + thick, 0));
        for (int i = 0; i < 4; i++) colors.Add(edge);
        tris.Add(start);
        tris.Add(start + 1);
        tris.Add(start + 2);
        tris.Add(start);
        tris.Add(start + 2);
        tris.Add(start + 3);
    }

    static void AddRound(List<Vector3> verts, List<Color> colors, List<int> tris, Vector2 full, float radius, Color color)
    {
        radius = Mathf.Min(radius, full.x * .5f, full.y * .5f);
        int start = verts.Count;
        verts.Add(Vector3.zero);
        colors.Add(color);
        Vector2 half = full * .5f;
        Vector2[] corners =
        {
            new Vector2(half.x - radius, half.y - radius),
            new Vector2(-half.x + radius, half.y - radius),
            new Vector2(-half.x + radius, -half.y + radius),
            new Vector2(half.x - radius, -half.y + radius)
        };
        for (int quarter = 0; quarter < 4; quarter++)
            for (int i = 0; i <= 6; i++)
            {
                float angle = (quarter * 90f + i * 90f / 6f) * Mathf.Deg2Rad;
                Vector2 pos = corners[quarter] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                verts.Add(pos);
                colors.Add(color);
            }
        int rim = 28;
        for (int i = 0; i < rim; i++)
        {
            tris.Add(start);
            tris.Add(start + 1 + i);
            tris.Add(start + 1 + (i + 1) % rim);
        }
    }

    void OnDestroy()
    {
        if (!mesh) return;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }
}
