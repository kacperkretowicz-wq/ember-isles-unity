#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

/// <summary>Explicit native audio/action evidence, only on an isolated Editor save.</summary>
public sealed class GardenAudioFeedbackEvidence : MonoBehaviour
{
    [Serializable] public sealed class Result {
        public bool passed; public int checks; public string[] evidence; public string error;
        public int voices, effects; public double decodedPcmBytes; public bool outputSignalObserved;
    }
    public string outputDirectory;
    public bool Finished {get;private set;}
    public bool Passed {get;private set;}
    NativeGarden garden; GardenAudioFeedback audio; string originalState,normalPath,normalHash,preferenceKey;
    readonly List<string> checks=new();
    bool oldEnabled,oldSound,setup; int originalPreference; bool hadPreference;
    double decodedBytes; bool outputSignal;
    void Check(bool ok,string text) { if(!ok)throw new InvalidOperationException(text);checks.Add(text); }
    string Hash(string path) {if(!File.Exists(path))return null;using var hash=SHA256.Create();return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
    IEnumerator Start() {
        var routine=Run();string error=null;
        while(true) {
            bool more=false;
            try { more=routine.MoveNext(); } catch(Exception ex) {error=ex.ToString();}
            if(error!=null || !more)break;
            yield return routine.Current;
        }
        try { Restore(); } catch(Exception restoreError) { error ??= "Fixture restoration failed: "+restoreError; }
        var result=new Result { passed=error==null, checks=checks.Count, evidence=checks.ToArray(), error=error,
            voices=audio?.voices?.Length??0, effects=audio?audio.PlayedEffects:0, decodedPcmBytes=decodedBytes, outputSignalObserved=outputSignal };
        Directory.CreateDirectory(outputDirectory);File.WriteAllText(Path.Combine(outputDirectory,"audio-runtime.json"),JsonUtility.ToJson(result,true));
        Passed=result.passed;Finished=true;
        if(error!=null)Debug.LogError("GARDEN_AUDIO_FAILED "+error);else Debug.Log("GARDEN_AUDIO_PASS "+checks.Count);
    }
    IEnumerator Run() {
        yield return null;
        Check(!string.IsNullOrWhiteSpace(outputDirectory)&&Path.IsPathRooted(outputDirectory),"absolute audio evidence directory");
        garden=FindAnyObjectByType<NativeGarden>();audio=FindAnyObjectByType<GardenAudioFeedback>();
        Check(garden&&audio&&audio.garden==garden,"installed feedback targets the actual NativeGarden");
        normalPath=Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json"); normalHash=Hash(normalPath);
        Check(!string.Equals(Path.GetFullPath(garden.SaveProfilePath),Path.GetFullPath(normalPath),StringComparison.OrdinalIgnoreCase),"player profile refused; isolated fixture selected before Play");
        preferenceKey=audio.PreferenceKey;
        Check(preferenceKey=="MojOgrodek.Validation.AudioEnabled","audio preferences latch a separate QA key for their complete lifetime");
        Check(!garden.IsWorking&&garden.ActiveRewardFlights==0,"no in-flight gameplay at evidence start");
        Check(Time.timeScale>0,"native scaled time advances during action evidence");
        originalState=JsonUtility.ToJson(garden.state);oldEnabled=garden.enabled;garden.enabled=false;
        oldSound=audio.SoundEnabled;hadPreference=PlayerPrefs.HasKey(preferenceKey);
        originalPreference=PlayerPrefs.GetInt(preferenceKey,1);setup=true;
        garden.state.wisdom=0;garden.state.carePoints=0;garden.state.harvests=0;
        garden.state.progression=new GardenProgressionState{initialized=true,celebrated=1};
        garden.state.unlockedSpecies=new[]{"rose","daisy","sunflower","lavender","pansy","tulip","radish"};
        Check(audio.voices.Length==4&&audio.voices.All(v=>v&&v.isActiveAndEnabled&&!v.mute&&v.spatialBlend==0&&!v.loop&&!v.playOnAwake),"four active bounded non-looping 2D voices with no auto-play");
        Check(FindObjectsByType<AudioListener>().Count(v=>v.enabled)==1,"one enabled listener");
        foreach(var clip in new[]{audio.plantClip,audio.waterClip,audio.harvestClip,audio.unlockClip}) {
            Check(clip&&clip.channels==1&&clip.length>0&&clip.length<3&&clip.loadType==AudioClipLoadType.DecompressOnLoad,"short mono decoded source clip "+(clip?clip.name:"missing"));
            var samples=new float[clip.samples*clip.channels];Check(clip.GetData(samples,0)&&samples.Any(x=>Mathf.Abs(x)>.0001f),"source PCM has a non-zero signal: "+clip.name);
            Check(samples.All(float.IsFinite)&&samples.Max(x=>Mathf.Abs(x))<=1.0001f,"finite bounded decoded source signal: "+clip.name);
            decodedBytes+=samples.LongLength*4;
        }
        audio.SetSoundEnabled(true);Check(audio.SoundEnabled&&PlayerPrefs.GetInt(preferenceKey)==1,"QA unmute persists without normal preference write");
        garden.CloseSheet();garden.SelectBed(0);
        var plant=garden.state.plants[0];plant.planted=false;garden.state.coins=Math.Max(garden.state.coins,1000);garden.AddSeeds(plant.species,1);
        garden.RefreshState();int before=audio.PlayedEffects;garden.HarvestSelected();
        Check(plant.planted&&audio.PlayedEffects==before+1&&audio.LastEffect=="plant","actual successful planting emits one source planting sound");
        Check(audio.voices.Any(v=>v.isPlaying&&v.clip==audio.plantClip),"native planting AudioSource is playing");
        yield return new WaitForSeconds(.05f);
        var output=new float[1024];foreach(var voice in audio.voices)if(voice.isPlaying){voice.GetOutputData(output,0);outputSignal|=output.Any(x=>Mathf.Abs(x)>.00001f);}
        // First GetOutputData initializes Unity's history. Read again after several
        // DSP buffers; even a false flag is not a claim about physical speakers.
        yield return new WaitForSeconds(.15f);
        foreach(var voice in audio.voices)if(voice.isPlaying){voice.GetOutputData(output,0);outputSignal|=output.Any(x=>Mathf.Abs(x)>.00001f);}
        yield return new WaitForSeconds(.9f);
        plant.moisture=20;before=audio.PlayedEffects;garden.WaterSelected();
        float deadline=Time.realtimeSinceStartup+8;while(garden.IsWorking&&Time.realtimeSinceStartup<deadline)yield return null;
        Check(!garden.IsWorking&&audio.PlayedEffects==before+1&&audio.LastEffect=="water","actual completed watering emits one source water sound");
        Check(audio.voices.Any(v=>v.isPlaying&&v.clip==audio.waterClip),"native completed-water AudioSource is playing");
        yield return new WaitForSeconds(.9f);
        plant.growth=1;before=audio.PlayedEffects;garden.HarvestSelected();
        Check(audio.PlayedEffects==before+1&&audio.LastEffect=="harvest","actual successful crop harvest emits one source cloth sound");
        Check(audio.voices.Any(v=>v.isPlaying&&v.clip==audio.harvestClip),"native harvested-crop AudioSource is playing");
        yield return new WaitForSeconds(.9f);
        before=audio.PlayedEffects;garden.state.wisdom=30;garden.state.carePoints=0;garden.CheckProgression();
        Check(garden.WisdomLevel>=2&&audio.PlayedEffects==before+1&&audio.LastEffect=="unlock","actual new Wisdom level emits one source discovery sound");
        Check(audio.voices.Any(v=>v.isPlaying&&v.clip==audio.unlockClip),"native Wisdom-discovery AudioSource is playing");
        garden.CheckProgression();Check(audio.PlayedEffects==before+1,"repeated progression check does not replay an already received level");
        audio.SetSoundEnabled(false);Check(!audio.SoundEnabled&&audio.voices.All(v=>!v.isPlaying),"mute stops every active voice and persists its QA preference");
        plant.planted=false;garden.AddSeeds(plant.species,1);garden.RefreshState();before=audio.PlayedEffects;garden.HarvestSelected();
        Check(plant.planted&&audio.PlayedEffects==before,"real planting remains functional while audio is muted");
        Check(Hash(normalPath)==normalHash,"normal profile bytes unchanged by audio/action fixture");
        Check(audio.voices.Length==4&&audio.voices[0].transform.parent.GetComponentsInChildren<AudioSource>().Length==4,"voice pool stays bounded after all actual actions");
    }
    void Restore() {
        if(!setup)return; setup=false;
        if(audio)audio.SetSoundEnabled(oldSound);
        if(hadPreference)PlayerPrefs.SetInt(preferenceKey,originalPreference);else PlayerPrefs.DeleteKey(preferenceKey);PlayerPrefs.Save();
        if(garden&&originalState!=null){garden.state=JsonUtility.FromJson<UnityGardenSave>(originalState);garden.RefreshState();garden.enabled=oldEnabled;}
    }
    void OnDestroy() => Restore();
}
#endif
