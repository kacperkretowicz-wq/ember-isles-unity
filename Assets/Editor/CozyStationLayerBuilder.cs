using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Partition existing station artwork; the two textures reconstruct the source exactly.
public static class CozyStationLayerBuilder
{
    static Transform Node(string name,Transform parent,int order){var t=parent.Find(name);if(!t){t=new GameObject(name).transform;Undo.RegisterCreatedObjectUndo(t.gameObject,"Station layers");t.SetParent(parent,false);}var group=t.GetComponent<SortingGroup>();if(!group)group=Undo.AddComponent<SortingGroup>(t.gameObject);group.sortingOrder=order;EditorUtility.SetDirty(group);return t;}
    static void Split(SpriteRenderer source,Transform back,Transform front,string id)
    {
        string directory="Assets/Art/Cozy/StationLayers";Directory.CreateDirectory(directory);var image=new Texture2D(2,2,TextureFormat.RGBA32,false);image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(source.sprite)));var input=image.GetPixels32();
        var pieces=new[]{new Color32[input.Length],new Color32[input.Length]};int cut=Mathf.RoundToInt(image.height*.40f);for(int y=0;y<image.height;y++)for(int x=0;x<image.width;x++){int i=y*image.width+x;pieces[y<cut?1:0][i]=input[i];}
        for(int n=0;n<2;n++){string path=directory+"/"+id+(n==0?"-back":"-front")+".png";var texture=new Texture2D(image.width,image.height,TextureFormat.RGBA32,false);texture.SetPixels32(pieces[n]);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=source.sprite.pixelsPerUnit;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
            var parent=n==0?back:front;var node=parent.Find("Art_"+id);if(!node){node=new GameObject("Art_"+id).transform;Undo.RegisterCreatedObjectUndo(node.gameObject,"Station source art");node.SetParent(parent,false);}node.localPosition=Vector3.zero;node.localScale=Vector3.one;var sr=node.GetComponent<SpriteRenderer>();if(!sr)sr=Undo.AddComponent<SpriteRenderer>(node.gameObject);sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);sr.sharedMaterial=source.sharedMaterial;sr.color=source.color;sr.spriteSortPoint=SpriteSortPoint.Pivot;sr.sortingOrder=0;EditorUtility.SetDirty(sr);
        }
        UnityEngine.Object.DestroyImmediate(image);Undo.RecordObject(source,"Use exact layered station art");source.enabled=false;EditorUtility.SetDirty(source);
    }
    public static string Apply()
    {
        var garden=SceneAutoFixer.Garden();var world=garden.GetComponent<CozyWorldLayout>().world;
        foreach(var root in new[]{world.Find("table"),garden.well}){var original=root.GetComponent<SpriteRenderer>();if(!original)throw new InvalidOperationException("Station source renderer missing.");var back=Node("Back_Layer",root,-1);Node("Character_Slot",root,0);var front=Node("Front_Layer",root,1);Split(original,back,front,root==garden.well?"Well":"Table");}
        EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveScene(garden.gameObject.scene);AssetDatabase.SaveAssets();return "Table and well split into exact-source Back(-1)/Character(0)/Front(+1) station groups. Other stations and occupancy transitions remain to integrate.";
    }
}
