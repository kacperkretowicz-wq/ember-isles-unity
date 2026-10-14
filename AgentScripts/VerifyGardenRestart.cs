using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class VerifyGardenRestart
{
 static string Folder=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../restart-check"));
 public static string Prepare()
 {
  if(!EditorApplication.isPlaying)throw new InvalidOperationException("Play Mode required.");
  var g=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();Directory.CreateDirectory(Folder);
  if(File.Exists(Path.Combine(Folder,"pending.json")))throw new InvalidOperationException("A previous test profile still needs restoration.");
  File.WriteAllText(Path.Combine(Folder,"pending.json"),JsonUtility.ToJson(g.state,true));
  g.state.coins=Math.Max(g.state.coins,g.expansion.Price);
  if(!g.expansion.Expand())throw new Exception("Test expansion failed: "+g.expansion.LastResult);
  g.AddSeeds("rose",3);g.AddProducts("rose",2);var made=g.bouquetService.Create(new[]{"rose","rose"},"jar","round");
  if(!made.ok)throw new Exception("Test bouquet failed.");g.RefreshState();
  File.WriteAllText(Path.Combine(Folder,"expected.json"),JsonUtility.ToJson(g.state,true));
  return "Prepared saved expanded profile. Stop and re-enter Play Mode to exercise NativeGarden.Awake restoration.";
 }
 public static string VerifyAndRestore()
 {
  if(!EditorApplication.isPlaying)throw new InvalidOperationException("Play Mode required.");
  var g=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();var expected=JsonUtility.FromJson<UnityGardenSave>(File.ReadAllText(Path.Combine(Folder,"expected.json")));
  var checks=new[]{g.beds.Length==expected.plants.Length,g.state.plants.Length==expected.plants.Length,g.state.coins==expected.coins,g.SeedCount("rose")==expected.stock.Single(s=>s.species=="rose").seeds,g.bouquetService.Owned.Length==expected.bouquets.owned.Length,g.bouquetService.Owned.Last().value==expected.bouquets.owned.Last().value,g.beds.All(b=>b.root&&b.root.GetComponent<Collider2D>())};
  g.state=JsonUtility.FromJson<UnityGardenSave>(File.ReadAllText(Path.Combine(Folder,"pending.json")));g.RefreshState();g.CloseSheet();g.SelectBed(0);
  var report="Disk + fresh Play Mode Awake restoration: "+checks.Count(c=>c)+"/"+checks.Length+" checks. User profile restored.";
  File.WriteAllText(Path.Combine(Folder,"result.txt"),report);File.Copy(Path.Combine(Folder,"pending.json"),Path.Combine(Folder,"restored-original.json"),true);File.Delete(Path.Combine(Folder,"pending.json"));
  if(checks.Any(c=>!c))throw new Exception(report);return report;
 }
}
