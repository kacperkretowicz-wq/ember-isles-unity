using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ApplyGardenSurroundings
{
 static string Flowers(NativeGarden g)=>string.Join(";",g.beds.SelectMany(b=>b.flowers).Select(f=>AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(f.sprite))+":"+f.transform.localPosition+":"+f.transform.localScale));
 public static string Apply(){
  var garden=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();string before=Flowers(garden);
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  var grass=garden.halina.parent.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.name=="Malowana trawa");
  const string groundPath="Assets/Materials/QuietGround.mat";var ground=AssetDatabase.LoadAssetAtPath<Material>(groundPath);
  if(!ground){ground=new Material(Shader.Find("MojOgrodek/Quiet Storybook Ground"));AssetDatabase.CreateAsset(ground,groundPath);}grass.sharedMaterial=ground;grass.color=Color.white;
  if(!GameObject.Find("Ścieżka od furtki do domku")){
   var path=new GameObject("Ścieżka od furtki do domku");path.transform.SetParent(garden.halina.parent,false);
   LineRenderer Trail(string name,float width,Color color,int order){var o=new GameObject(name);o.transform.SetParent(path.transform,false);var line=o.AddComponent<LineRenderer>();line.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GardenSelection.mat");line.useWorldSpace=true;line.positionCount=32;line.widthMultiplier=width;line.numCapVertices=8;line.numCornerVertices=4;line.startColor=line.endColor=color;line.sortingOrder=order;return line;}
   var edge=Trail("Brzeg ścieżki",.78f,new Color(.67f,.57f,.38f),-4001);var surface=Trail("Piaskowa nawierzchnia",.70f,new Color(.81f,.73f,.51f),-4000);
   Vector3 a=new Vector3(-4.8f,1.7f,0),b=new Vector3(-4.9f,3.1f,0),c=new Vector3(-3.7f,4.3f,0),d=new Vector3(-2.9f,5.65f,0);
   for(int i=0;i<32;i++){float t=i/31f,u=1-t;var p=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;edge.SetPosition(i,p);surface.SetPosition(i,p);}
  }
  if(!garden.well){var well=new GameObject("Studnia · oryginalny zasób A5-04");well.transform.SetParent(garden.halina.parent,false);well.transform.position=GardenNavigation.World(new Vector2(-4.8f,-9.4f));
   var sr=well.AddComponent<SpriteRenderer>();sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/estate_a5-04-well.png");well.transform.localScale=Vector3.one*.55f;sr.sortingOrder=5000-Mathf.RoundToInt(well.transform.position.y/Mathf.Sin(.72f)*100)+10;
   var collider=well.AddComponent<BoxCollider2D>();collider.size=new Vector2(2.85f,3.9f);collider.offset=new Vector2(0,1.85f);garden.well=well.transform;PrefabUtility.SaveAsPrefabAsset(well,"Assets/Prefabs/Imported/Well.prefab");}
  var tree=garden.halina.parent.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.name=="tree-right");tree.transform.position=new Vector3(6.3f,5.9f,0);tree.sortingOrder=5000-Mathf.RoundToInt(tree.transform.position.y/Mathf.Sin(.72f)*100);
  if(!garden.waterLabel.GetComponent<GardenCounterPulse>())garden.waterLabel.gameObject.AddComponent<GardenCounterPulse>();
  if(Flowers(garden)!=before)throw new Exception("Flower invariants changed unexpectedly");
  EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "Quiet ground, path and original well saved; flower sprites, positions and scales unchanged";
 }
}
