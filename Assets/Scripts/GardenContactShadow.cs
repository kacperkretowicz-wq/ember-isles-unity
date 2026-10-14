using UnityEngine;

/// <summary>
/// A small warm ellipse at an object's ground contact. Its mesh is built once;
/// it never changes the illustrated sprite, resident rig or gameplay transform.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class GardenContactShadow : MonoBehaviour
{
    public Transform groundTarget;
    public Vector2 offset;
    public Vector2 size = new Vector2(1.1f, .28f);
    public Color tint = new Color(.29f, .25f, .15f, .17f);
    public Material sharedMaterial;
    public string sortingLayerName = "Default";
    public int sortingOrder = -3990;
    const int Segments = 32;
    Mesh mesh;
    MeshRenderer meshRenderer;
    Vector3 lastPosition;
    bool positioned;

    public bool IsGrounded => groundTarget && positioned &&
        (transform.position - (groundTarget.position + new Vector3(offset.x, offset.y, 0))).sqrMagnitude < .000001f;

    void OnEnable() { if (Application.isPlaying) Rebuild(); }

    public void Rebuild()
    {
        if (!Application.isPlaying) return;
        var filter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        if (!mesh) mesh = new Mesh { name = "Ciepły cień kontaktowy", hideFlags = HideFlags.DontSave };
        mesh.Clear();
        var vertices = new Vector3[1 + Segments * 3];
        var colors = new Color[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[Segments * 15];
        vertices[0] = Vector3.zero; colors[0] = tint; uv[0] = Vector2.one * .5f;
        float[] radius = { .38f, .76f, 1f };
        float[] opacity = { .80f, .27f, 0f };
        for (int ring = 0; ring < radius.Length; ring++)
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2 / Segments;
                int n = 1 + ring * Segments + i;
                vertices[n] = new Vector3(Mathf.Cos(angle) * size.x * .5f * radius[ring], Mathf.Sin(angle) * size.y * .5f * radius[ring], 0);
                var color = tint; color.a *= opacity[ring]; colors[n] = color; uv[n] = Vector2.one * .5f;
            }
        int index = 0;
        for (int i = 0; i < Segments; i++)
        {
            int next = (i + 1) % Segments;
            triangles[index++] = 0; triangles[index++] = 1 + i; triangles[index++] = 1 + next;
            for (int ring = 0; ring < 2; ring++)
            {
                int a = 1 + ring * Segments + i, b = 1 + ring * Segments + next;
                int c = a + Segments, d = b + Segments;
                triangles[index++] = a; triangles[index++] = c; triangles[index++] = b;
                triangles[index++] = b; triangles[index++] = c; triangles[index++] = d;
            }
        }
        mesh.vertices = vertices; mesh.colors = colors; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateBounds();
        filter.sharedMesh = mesh; meshRenderer.sharedMaterial = sharedMaterial;
        meshRenderer.sortingLayerName = sortingLayerName; meshRenderer.sortingOrder = sortingOrder;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false; meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        positioned = false; FollowGround();
    }

    void LateUpdate() => FollowGround();

    void FollowGround()
    {
        if (!meshRenderer) return;
        bool visible = groundTarget && groundTarget.gameObject.activeInHierarchy && sharedMaterial;
        if (meshRenderer.enabled != visible) meshRenderer.enabled = visible;
        if (!visible) return;
        Vector3 position = groundTarget.position + new Vector3(offset.x, offset.y, 0);
        if (!positioned || position != lastPosition) { transform.position = position; lastPosition = position; positioned = true; }
    }

    void OnDestroy()
    {
        if (!mesh) return;
        if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
    }

    void OnDisable() { if (meshRenderer) meshRenderer.enabled = false; }
}
