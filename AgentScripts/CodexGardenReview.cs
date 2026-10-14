using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Editor-only review helpers; stored outside Assets so they never enter a player build.
public static class CodexGardenReview
{
    [Serializable] public class FlowerRecord { public string bed, species; public int count; public string[] phases; public Vector3[] positions, scales; }
    [Serializable] public class FlowerReport { public FlowerRecord[] beds; }
    [Serializable] public class SceneReport { public string scene; public bool playing, dirty; public int beds, flowers, missingScripts; public string[] residents; public Vector3 camera; public float orthoSize; public int screenWidth, screenHeight; public string savePath; }
    static NativeGarden Garden() => UnityEngine.Object.FindObjectsByType<NativeGarden>(FindObjectsInactive.Include).Single(g => g.gameObject.scene == SceneManager.GetActiveScene());

    public static object Inspect()
    {
        var g = Garden(); var scene = g.gameObject.scene;
        var roots = scene.GetRootGameObjects();
        return new { scene=scene.path, playing=EditorApplication.isPlaying, dirty=scene.isDirty,
            beds=g.beds.Length, flowers=g.beds.Sum(b=>b.flowers.Length), missingScripts=roots.Sum(root=>root.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject))),
            residents=g.halina.parent.GetComponentsInChildren<Animator>(true).Select(a=>a.name).ToArray(), camera=g.gardenCamera.transform.position,
            orthoSize=g.gardenCamera.orthographicSize, screenWidth=Screen.width, screenHeight=Screen.height, savePath=Application.persistentDataPath };
    }

    public static object Flowers()
    {
        var g=Garden();
        return new { beds=g.beds.Select(b=>new { bed=b.root.name, species=b.rule.id,
            count=b.flowers.Length, phases=b.phases.Select(s=>AssetDatabase.GetAssetPath(s)).ToArray(),
            positions=b.flowers.Select(f=>f.transform.localPosition.ToString("R")).ToArray(), scales=b.flowers.Select(f=>f.transform.localScale.ToString("R")).ToArray() }).ToArray() };
    }

    public static string PreparePhone(int width, int height)
    {
        var assembly=typeof(Editor).Assembly;
        var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=assembly.GetType("UnityEditor.ScriptableSingleton`1").MakeGenericType(sizesType);
        var sizes=singleton.GetProperty("instance").GetValue(null);
        var currentGroup=sizesType.GetProperty("currentGroupType",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(sizes);
        var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{currentGroup});
        var type=group.GetType(); int count=(int)type.GetMethod("GetTotalCount").Invoke(group,null), chosen=-1;
        var getSize=type.GetMethod("GetGameViewSize");
        for(int i=0;i<count;i++) {
            var size=getSize.Invoke(group,new object[]{i}); var sizeType=size.GetType();
            if((int)sizeType.GetProperty("width").GetValue(size)==width && (int)sizeType.GetProperty("height").GetValue(size)==height) { chosen=i; break; }
        }
        if(chosen<0) {
            var sizeType=assembly.GetType("UnityEditor.GameViewSizeType");
            var size=assembly.GetType("UnityEditor.GameViewSize").GetConstructor(new[]{sizeType,typeof(int),typeof(int),typeof(string)})
                .Invoke(new object[]{Enum.ToObject(sizeType,1),width,height,"Mój Ogródek · "+width+" × "+height});
            type.GetMethod("AddCustomSize").Invoke(group,new[]{size}); chosen=count;
        }
        var viewType=assembly.GetType("UnityEditor.GameView"); var view=EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex").SetValue(view,chosen); view.Show();
        return "Game preview "+width+"x"+height+" (editor emulation)";
    }

    public static string Capture(int width,int height,string path)
    {
        if(!EditorApplication.isPlaying) throw new InvalidOperationException("Capture the actual Play Mode scene.");
        var g=Garden(); var camera=g.gardenCamera; var previous=camera.targetTexture; var active=RenderTexture.active;
        var render=new RenderTexture(width,height,24); var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
        try {
            camera.targetTexture=render; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active=render;
            texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply(); Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path,texture.EncodeToPNG()); return path+" ("+new FileInfo(path).Length+" bytes)";
        } finally { camera.targetTexture=previous;RenderTexture.active=active;render.Release();UnityEngine.Object.DestroyImmediate(render);UnityEngine.Object.DestroyImmediate(texture); }
    }

    public static string Save()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Save the authored scene in Edit Mode.");
        var scene=SceneManager.GetActiveScene(); if(scene.path!="Assets/Scenes/MojOgrodekSprite.unity") throw new InvalidOperationException("Wrong scene.");
        bool saved=EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return scene.path+" saved="+saved+" dirty="+scene.isDirty;
    }
}
