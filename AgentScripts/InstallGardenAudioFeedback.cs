using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class InstallGardenAudioFeedback
{
    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install in Edit Mode.");
        var garden=UnityEngine.Object.FindAnyObjectByType<NativeGarden>();
        if (!garden || garden.gameObject.scene.path != "Assets/Scenes/MojOgrodekSprite.unity") throw new InvalidOperationException("Use the exact sprite garden scene.");
        var listeners=UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include);
        if (listeners.Length>1 || listeners.Length==1 && listeners[0].gameObject!=garden.gardenCamera.gameObject)
            throw new InvalidOperationException("Review existing AudioListeners before adding a second listener.");
        if (listeners.Length==0) garden.gardenCamera.gameObject.AddComponent<AudioListener>();
        var feedback=garden.GetComponent<GardenAudioFeedback>(); if (!feedback) feedback=garden.gameObject.AddComponent<GardenAudioFeedback>();
        feedback.garden=garden; feedback.volume=.5f;
        const string folder="Assets/Audio/Garden/";
        var clips=new AudioClip[4]; var names=new[]{"plant","water","harvest","unlock"};
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        for (int i=0;i<names.Length;i++) {
            string path=folder+names[i]+".mp3";
            var importer=AssetImporter.GetAtPath(path) as AudioImporter;
            if (!importer) throw new InvalidOperationException("Missing source audio: "+path);
            // Tiny source clips: preserve sample rate and decode into PCM, with no
            // second lossy encoding pass. Their source MP3 quality cannot be restored.
            importer.forceToMono=true; importer.loadInBackground=false;
            var settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat=AudioCompressionFormat.PCM;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData=true;
            importer.defaultSampleSettings=settings; importer.SaveAndReimport();
            clips[i]=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!clips[i] || clips[i].length>3 || clips[i].channels!=1) throw new InvalidOperationException("Expected a short mono source effect: "+path);
        }
        feedback.plantClip=clips[0]; feedback.waterClip=clips[1]; feedback.harvestClip=clips[2]; feedback.unlockClip=clips[3];
        var root=garden.transform.Find("Dźwięki czynności");
        if (!root) { root=new GameObject("Dźwięki czynności").transform; root.SetParent(garden.transform,false); }
        var voices=new AudioSource[4];
        for(int i=0;i<voices.Length;i++) {
            var child=root.Find("Efekt "+(i+1)); if(!child) {child=new GameObject("Efekt "+(i+1)).transform;child.SetParent(root,false);}
            var source=child.GetComponent<AudioSource>(); if(!source)source=child.gameObject.AddComponent<AudioSource>();
            source.enabled=true;source.mute=false;
            source.playOnAwake=false; source.loop=false; source.spatialBlend=0;
            source.dopplerLevel=0; source.volume=.2f; source.priority=128;
            source.bypassEffects=true; source.bypassReverbZones=true;
            voices[i]=source;EditorUtility.SetDirty(source);
        }
        feedback.voices=voices;
        EditorUtility.SetDirty(feedback);EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);
        EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
        return "Source CC0 effects installed: four mono PCM clips, four bounded 2D voices, one camera listener; no auto-play or gameplay writes.";
    }
}
