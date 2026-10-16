using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
public class T05FacelessDropTests {
const string Original="Assets/ImportedEmber/drop.png",Retired="Assets/Art/Cozy/VFX/HappyDrop.png";
[Test] public void WateringPrefabAndParticleMaterialsUseTheExistingFacelessOriginal(){
var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Original);Assert.That(sprite,Is.Not.Null);
var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/CozyVFX/VFX_Watering.prefab");var ps=prefab.GetComponent<ParticleSystem>();var sheet=ps.textureSheetAnimation;Assert.That(sheet.enabled,Is.True);Assert.That(sheet.spriteCount,Is.EqualTo(1));Assert.That(sheet.GetSprite(0),Is.EqualTo(sprite));
foreach(var path in new[]{"Assets/Art/Cozy/VFX/VFX_Watering.mat","Assets/Materials/Rain.mat"})Assert.That(AssetDatabase.LoadAssetAtPath<Material>(path).mainTexture,Is.EqualTo(sprite.texture),path);
}
[Test] public void SmilingDropIsArchivedAndCannotReenterTheProductionDependencyGraph(){
Assert.That(File.Exists(Retired),Is.False);Assert.That(File.Exists("Docs/Evidence/T05/retired/HappyDrop.png"),Is.True);
var inputs=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/")&&!AssetDatabase.IsValidFolder(p)&&!p.StartsWith("Assets/ImportedEmber/Inbox")).ToArray();
foreach(var path in inputs)Assert.That(AssetDatabase.GetDependencies(path,false),Does.Not.Contain(Retired),path);
Assert.That(File.ReadAllText("Assets/Editor/CozyVFXAndBubbleFactory.cs"),Does.Not.Contain("HappyDrop.png"));Assert.That(File.ReadAllText("Assets/Editor/CozyVfxReferenceCutter.cs"),Does.Not.Contain("Cut(Garden,\"HappyDrop\""));
}
}
