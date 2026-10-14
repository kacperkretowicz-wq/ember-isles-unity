using System;
using System.IO;
using UnityEngine;
public static class T02Capture
{
    public static string Main()
    {
        Capture("Docs/Evidence/T02/authored-before.png");
        ProtectedGarden.Run(false);
        ProtectedGarden.Run(false);
        return Capture("Docs/Evidence/T02/authored-after.png");
    }
    static string Capture(string output)
    {
        var garden = SceneAutoFixer.Garden();
        var bounds = SceneAutoFixer.BoundsOf(garden.beds[0].root);
        foreach (var root in ProtectedGarden.Roots(garden)) bounds.Encapsulate(SceneAutoFixer.BoundsOf(root));
        var obj = new GameObject("T02 temporary evidence camera") { hideFlags = HideFlags.HideAndDontSave };
        var target = new RenderTexture(1000, 1000, 24);
        var previous = RenderTexture.active;
        Texture2D pixels = null;
        try
        {
            var camera = obj.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(bounds.size.x, bounds.size.y) * .7f;
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - 10);
            camera.transform.rotation = Quaternion.identity;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.65f, .78f, .43f);
            camera.transparencySortMode = UnityEngine.TransparencySortMode.CustomAxis;
            camera.transparencySortAxis = Vector3.up;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels = new Texture2D(1000, 1000, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, 1000, 1000), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(output, pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(obj);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            if (pixels) UnityEngine.Object.DestroyImmediate(pixels);
        }
        ProtectedGarden.ValidateBaseline(garden);
        return output + " center=" + bounds.center + " size=" + bounds.size;
    }
}
