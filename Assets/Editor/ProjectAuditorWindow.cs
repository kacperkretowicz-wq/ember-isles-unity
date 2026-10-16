using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class ProjectAuditorWindow : EditorWindow
{
    readonly List<Texture2D> previews=new List<Texture2D>();
    [MenuItem("Ogrodek AI/1. Audyt Projektu i Planer 1000 Kredytów")]
    static void Open()=>GetWindow<ProjectAuditorWindow>("Ogródek · audyt i kredyty");
    public void CreateGUI()
    {
        rootVisualElement.Add(new Label("Referencje użytkownika → scena → brakujące assety"));
        rootVisualElement.Add(new Button(()=>{WriteAudit();BuildInventory();}){text="Przeskanuj Assets i bieżącą scenę; zapisz raport i prompty"});
        rootVisualElement.Add(new Label("Generacje wyłącznie na konkretne zlecenie; awatar i garderoba gracza są wycofane."));
        var gallery=new ScrollView();gallery.name="inventory";rootVisualElement.Add(gallery);BuildInventory();
    }
    void BuildInventory()
    {
        var list=rootVisualElement.Q<ScrollView>("inventory");if(list==null)return;list.Clear();
        foreach(var image in previews)if(image)DestroyImmediate(image);previews.Clear();
        foreach(var path in Directory.GetFiles("ArtDirection/References").Where(p=>p.EndsWith(".jfif")||p.EndsWith(".jpg"))){var texture=new Texture2D(2,2);if(!texture.LoadImage(File.ReadAllBytes(path))){DestroyImmediate(texture);continue;}previews.Add(texture);list.Add(new Label("Wzorzec: "+Path.GetFileName(path)));var view=new Image{image=texture,scaleMode=ScaleMode.ScaleToFit};view.style.height=300;list.Add(view);}
        foreach(var actor in UnityEngine.Object.FindObjectsByType<CozyProceduralAnimator>(FindObjectsInactive.Include)){list.Add(new Label("Scena: "+actor.name+" · rig/cień: "+(actor.visuals&&actor.blobShadow)));foreach(var sr in actor.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.enabled&&s.sprite).Take(6)){var view=new Image{sprite=sr.sprite,scaleMode=ScaleMode.ScaleToFit};view.style.height=100;list.Add(view);}}
        list.Add(new Label("Zdjęcia obok assetów są materiałem do oceny. Samo wykrycie pliku nie dowodzi zgodności stylu ani zakończenia riggingu."));
    }
    void OnDisable(){foreach(var texture in previews)if(texture)DestroyImmediate(texture);previews.Clear();}
    public static string WriteAudit()
    {
        var garden=SceneAutoFixer.Garden();var world=garden.GetComponent<CozyWorldLayout>()?.world??garden.halina.parent;
        var sprites=AssetDatabase.FindAssets("t:Sprite").Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray();
        var actors=world.GetComponentsInChildren<CozyProceduralAnimator>(true).Select(a=>new{name=a.name,height=SceneAutoFixer.BoundsOf(a.transform).size.y,hasVisuals=a.visuals!=null,hasShadow=a.blobShadow!=null,artVerdict="Legacy A5/rabbit art needs reference-based Chibi replacement; rig presence does not prove final illustration match."}).ToArray();
        var required=new[]{"Halina Chibi rig with reference hat/glasses", "Pan Jan Chibi rig", "Layered workstations", "Faceless crop growth stages", "Dog/bird/squirrel/fish", "Five-icon HUD + four capsules", "Recipes", "Workshop", "Pond/Fishing", "Forest/Map", "Neighbors/Chronicle/Daily", "Collections/Album"};
        Directory.CreateDirectory("Docs/Evidence");File.WriteAllText("Docs/Evidence/cozy-project-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{createdUtc=DateTime.UtcNow,scene=garden.gameObject.scene.path,referenceFiles=Directory.GetFiles("ArtDirection/References"),spriteAssetFiles=sprites.Length,currentReferencedSprites=world.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite).Select(s=>AssetDatabase.GetAssetPath(s.sprite)).Distinct().Count(),actors,requiredRemaining=required,scope="Full AGENTS.md and UNITY_RULES.md objective remains active; report does not mark missing domains complete."},Newtonsoft.Json.Formatting.Indented));
        string plan="Produkcja bez awatara i garderoby gracza. NPC pozostają autonomiczne. Rośliny i krople bez twarzy. Brak automatycznej generacji; nowe wydatki wymagają konkretnego zlecenia.";
        File.WriteAllText("Docs/Cozy-UnityAI-Plan-1.md",plan);return "Audit and reference-bound prompt/budget plan written.";
    }
}
