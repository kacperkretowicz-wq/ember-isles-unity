using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

public static class CozyLayeredRigBuilder
{
    static Vector2 Pixel(int x,int y)=>new Vector2(x,434-y);
    static Transform Bone(string name,Transform parent,Transform space,Vector2 pixel)
    {
        var bone=parent.Find(name);if(!bone){bone=new GameObject(name).transform;Undo.RegisterCreatedObjectUndo(bone.gameObject,"Reference skeleton");bone.SetParent(parent,false);}
        bone.position=space.TransformPoint(new Vector3((pixel.x-124)/100,pixel.y/100,0));bone.localRotation=Quaternion.identity;bone.localScale=Vector3.one;return bone;
    }
    static void SkinMetadata(string path,string boneName,Vector2 joint)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);if(provider==null)throw new InvalidOperationException("Sprite provider missing.");provider.InitSpriteEditorDataProvider();
        var bones=provider.GetDataProvider<ISpriteBoneDataProvider>();var mesh=provider.GetDataProvider<ISpriteMeshDataProvider>();if(bones==null||mesh==null)throw new InvalidOperationException("Bone/mesh provider unavailable; no metadata write.");
        var rect=provider.GetSpriteRects().Single();
        bones.SetBones(rect.spriteID,new List<SpriteBone>{new SpriteBone{name=boneName,parentId=-1,position=new Vector3(joint.x,joint.y,0),rotation=Quaternion.identity,length=30}});
        Vector2[] positions={Vector2.zero,new Vector2(248,0),new Vector2(248,434),new Vector2(0,434)};
        mesh.SetVertices(rect.spriteID,positions.Select(p=>new Vertex2DMetaData{position=p,boneWeight=new BoneWeight{boneIndex0=0,weight0=1}}).ToArray());
        mesh.SetIndices(rect.spriteID,new[]{0,1,2,0,2,3});mesh.SetEdges(rect.spriteID,new[]{new Vector2Int(0,1),new Vector2Int(1,2),new Vector2Int(2,3),new Vector2Int(3,0)});
        provider.Apply();importer.SaveAndReimport();
    }
    public static string Apply()
    {
        var garden=SceneAutoFixer.Garden();var actor=UnityEngine.Object.FindAnyObjectByType<CozyPlayerRoutine>();if(!actor)throw new InvalidOperationException("Exact reference actor missing.");
        if(!File.Exists(CozyReferenceLayerCutter.Folder+"/Face.png"))CozyReferenceLayerCutter.Build();
        var visuals=actor.transform.Find("Visuals");var skeleton=visuals.Find("Skeleton");if(!skeleton){skeleton=new GameObject("Skeleton").transform;Undo.RegisterCreatedObjectUndo(skeleton.gameObject,"Reference skeleton");skeleton.SetParent(visuals,false);}
        var hips=Bone("Hips",skeleton,visuals,Pixel(124,350));var spine=Bone("Spine",hips,visuals,Pixel(124,242));var head=Bone("Head",spine,visuals,Pixel(124,172));
        var upperL=Bone("UpperArmL",spine,visuals,Pixel(73,205));var foreL=Bone("ForearmL",upperL,visuals,Pixel(50,258));
        var upperR=Bone("UpperArmR",spine,visuals,Pixel(175,205));var foreR=Bone("ForearmR",upperR,visuals,Pixel(198,258));
        var legL=Bone("LegL",hips,visuals,Pixel(94,352));var legR=Bone("LegR",hips,visuals,Pixel(153,352));
        var bindings=new[]{new{part="Face",bone=head,joint=Pixel(124,172),order=8},new{part="Hair",bone=head,joint=Pixel(124,172),order=9},new{part="Body",bone=spine,joint=Pixel(124,242),order=3},new{part="Outfit",bone=spine,joint=Pixel(124,242),order=4},new{part="UpperArmL",bone=upperL,joint=Pixel(73,205),order=5},new{part="ForearmL",bone=foreL,joint=Pixel(50,258),order=6},new{part="UpperArmR",bone=upperR,joint=Pixel(175,205),order=5},new{part="ForearmR",bone=foreR,joint=Pixel(198,258),order=6},new{part="LegL",bone=legL,joint=Pixel(94,352),order=1},new{part="LegR",bone=legR,joint=Pixel(153,352),order=2}};
        foreach(var binding in bindings){string path=CozyReferenceLayerCutter.Folder+"/"+binding.part+".png";SkinMetadata(path,binding.bone.name,binding.joint);
            var node=visuals.Find("Layer_"+binding.part);if(!node){node=new GameObject("Layer_"+binding.part).transform;Undo.RegisterCreatedObjectUndo(node.gameObject,"Reference layer");node.SetParent(visuals,false);}
            node.localPosition=Vector3.zero;node.localRotation=Quaternion.identity;node.localScale=Vector3.one;
            var sr=node.GetComponent<SpriteRenderer>();if(!sr)sr=Undo.AddComponent<SpriteRenderer>(node.gameObject);sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);sr.spriteSortPoint=SpriteSortPoint.Pivot;sr.sortingOrder=binding.order;sr.enabled=true;
            var skin=node.GetComponent<SpriteSkin>();if(!skin)skin=Undo.AddComponent<SpriteSkin>(node.gameObject);skin.SetRootBone(binding.bone);skin.SetBoneTransforms(new[]{binding.bone});skin.alwaysUpdate=true;EditorUtility.SetDirty(sr);EditorUtility.SetDirty(skin);
        }
        var master=visuals.Find("Body");if(master){var sr=master.GetComponent<SpriteRenderer>();if(sr){Undo.RecordObject(sr,"Use reference layers");sr.enabled=false;EditorUtility.SetDirty(sr);}}
        var character=actor.GetComponent<CozyLayeredCharacter>();if(!character)character=Undo.AddComponent<CozyLayeredCharacter>(actor.gameObject);
        character.spine=spine;character.head=head;character.upperL=upperL;character.foreL=foreL;character.upperR=upperR;character.foreR=foreR;character.legL=legL;character.legR=legR;character.routine=actor;character.presentation=actor.GetComponent<CozyProceduralAnimator>();
        character.toolSocket=Bone("ToolSocket",foreR,visuals,Pixel(219,291));var tool=character.toolSocket.Find("Konewka");if(!tool){tool=new GameObject("Konewka").transform;Undo.RegisterCreatedObjectUndo(tool.gameObject,"Reference watering tool");tool.SetParent(character.toolSocket,false);}
        if(!AssetDatabase.LoadAssetAtPath<Sprite>(CozyReferenceToolCutter.Asset))CozyReferenceToolCutter.Build();
        var renderer=tool.GetComponent<SpriteRenderer>();if(!renderer)renderer=Undo.AddComponent<SpriteRenderer>(tool.gameObject);renderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(CozyReferenceToolCutter.Asset);renderer.sortingOrder=10;renderer.flipX=true;renderer.enabled=false;character.tool=renderer;
        // Disabled renderer bounds may be zero: scale from imported sprite geometry.
        tool.localScale=Vector3.one*(.32f/(renderer.sprite.bounds.size.y*Mathf.Abs(character.toolSocket.lossyScale.y)));
        EditorUtility.SetDirty(character);EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveScene(garden.gameObject.scene);AssetDatabase.SaveAssets();
        return "Ten reference layers, real 2D Animation SpriteSkin bone weights and articulated pose driver installed. Movement/seams and watering gesture require actual Play Mode review.";
    }
}
