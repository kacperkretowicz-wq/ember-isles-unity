#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

/// <summary>
/// Explicit Play Mode evidence runner. Refuses the player's profile and requires
/// the existing Editor SessionState fixture override to be set before Play Mode.
/// Invoke only for validation; never add this component to the saved game scene.
/// </summary>
public sealed class GardenResidentActivityEvidence : MonoBehaviour
{
    public string outputDirectory;
    public NativeGarden garden;
    public GardenResidentActivity resident;
    public bool recordFrames = true;
    public bool requireFingertipContact = true;
    [Min(.03f)] public float contactTolerance = .24f;

    public bool Finished { get; private set; }
    public bool Passed { get; private set; }
    public string Failure { get; private set; }

    readonly List<string> checks = new List<string>();
    Transform[] legs;
    Vector3 rootPosition, rootScale;
    Quaternion rootRotation;
    Vector3[] legPositions, legScales;
    Quaternion[] legRotations;
    bool oldGardenEnabled, oldResidentEnabled, setup, restored, recording;
    float oldFirstDelay, oldRepeatDelay, nextFrame;
    int rootViolations, legViolations, frames, runtimeErrors;
    string backup, normalProfile, normalHash;
    RenderTexture fullRender, closeRender;
    Texture2D fullTexture, closeTexture;

    void OnEnable() => Application.logMessageReceived += ObserveLog;
    void OnDisable() => Application.logMessageReceived -= ObserveLog;
    void ObserveLog(string condition, string trace, LogType type)
    { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeErrors++; }

    IEnumerator Start()
    {
        var routine = Run();
        while (true)
        {
            bool more = false;
            try { more = routine.MoveNext(); }
            catch (Exception error)
            {
                Failure = error.Message; Finished = true; recording = false;
                if (!string.IsNullOrWhiteSpace(outputDirectory))
                {
                    Directory.CreateDirectory(outputDirectory);
                    File.WriteAllText(Path.Combine(outputDirectory,"FAILED.txt"),error.ToString());
                }
                Restore(); Debug.LogError("RESIDENT_ACTIVITY_FAILED " + error.Message,this);
            }
            if (Failure != null) yield break;
            if (!more) break;
            yield return routine.Current;
        }
    }

    IEnumerator Run()
    {
        yield return null;
        if (string.IsNullOrWhiteSpace(outputDirectory) || !Path.IsPathRooted(outputDirectory))
            throw new InvalidOperationException("Use an absolute evidence output directory.");
        Directory.CreateDirectory(outputDirectory);
        Directory.CreateDirectory(Path.Combine(outputDirectory,"frames"));
        if (!garden) garden = FindAnyObjectByType<NativeGarden>();
        if (!resident) resident = FindAnyObjectByType<GardenResidentActivity>();
        Check(garden && resident && resident.display && resident.animator,"current garden, installed resident and display exist");
        Check(garden.gameObject.scene.path == "Assets/Scenes/MojOgrodekSprite.unity" &&
            resident.gameObject.scene == garden.gameObject.scene,"evidence targets the actual source sprite scene");
        Check(Time.timeScale > 0 && resident.animator.speed > 0,"native Animator and scaled time advance during evidence");
        normalProfile = Path.GetFullPath(Path.Combine(Application.persistentDataPath,"moj-ogrodek-unity-prototype-v1.json"));
        Check(!string.IsNullOrWhiteSpace(garden.SaveProfilePath) &&
            !string.Equals(Path.GetFullPath(garden.SaveProfilePath),normalProfile,StringComparison.OrdinalIgnoreCase),
            "player profile refused; isolated Editor fixture is already selected before Play Mode");
        normalHash = HashFile(normalProfile);
        Check(!garden.IsWorking && garden.ActiveRewardFlights == 0,"fixture begins with no gameplay coroutine or reward flight");
        backup = JsonUtility.ToJson(garden.state);
        File.WriteAllText(Path.Combine(outputDirectory,"fixture-before.json"),backup);
        oldGardenEnabled = garden.enabled; oldResidentEnabled = resident.enabled;
        oldFirstDelay = resident.firstReactionDelay; oldRepeatDelay = resident.repeatDelay;
        setup = true;
        garden.enabled = false; // Freeze cultivation and its periodic save, not the Animator.
        resident.enabled = false;
        resident.animator.ResetTrigger("Greet"); resident.animator.ResetTrigger("ArrangeBouquet");
        resident.animator.Play("Base Layer.Idle",0,0); resident.animator.Update(0);
        garden.CloseSheet();
        garden.state = JsonUtility.FromJson<UnityGardenSave>(backup);
        garden.state.bouquets = new GardenBouquetState(); // Explicit isolated fixture input.
        garden.RefreshState();
        int coins = garden.state.coins;
        int roseStock = garden.InventoryCount("rose");
        garden.AddProducts("rose",2);
        var created = garden.bouquetService.Create(new[] {"rose","rose"},"jar","round");
        Check(created.ok && garden.InventoryCount("rose") == roseStock && garden.state.coins == coins,
            "real two-rose bouquet consumes only its added fixture stems and no coins");
        var displayed = garden.bouquetService.AddToExhibition(created.bouquet.id);
        Check(displayed.ok && resident.display.VisibleCount == 1 && resident.display.RenderedStemCount == 2,
            "real gameplay transfer renders one owned bouquet with two original source stems");
        string presentationBaseline = JsonUtility.ToJson(garden.state);
        string diskBaseline = HashFile(garden.SaveProfilePath);
        CaptureAnchors();
        fullRender = new RenderTexture(540,960,24); fullTexture = new Texture2D(540,960,TextureFormat.RGB24,false);
        closeRender = new RenderTexture(900,900,24); closeTexture = new Texture2D(900,900,TextureFormat.RGB24,false);
        int started = resident.StartedActivities, completed = resident.CompletedActivities;
        resident.firstReactionDelay = .55f; resident.repeatDelay = 1000;
        resident.enabled = true;
        recording = recordFrames; nextFrame = Time.time;

        float deadline = Time.time + 5;
        while (!resident.IsArranging && Time.time < deadline) yield return null;
        Check(resident.IsArranging,"actual displayed bouquet autonomously enters native ArrangeBouquet");
        var checkpoints = new[] {.24f,.46f,.75f};
        for (int i=0;i<checkpoints.Length;i++)
        {
            deadline = Time.time + 6;
            while (resident.IsArranging && resident.animator.GetCurrentAnimatorStateInfo(0).normalizedTime < checkpoints[i] && Time.time < deadline)
                yield return null;
            Check(resident.IsArranging,"activity reaches live progress " + checkpoints[i].ToString("F2"));
            Still("activity_" + checkpoints[i].ToString("F2",System.Globalization.CultureInfo.InvariantCulture).Replace('.','_'));
            CheckArm(true);
            float distance = FingerDistance();
            checks.Add("live progress " + checkpoints[i].ToString("F2") + ": fingertip-to-visible-stem distance=" + distance.ToString("F3"));
            if (requireFingertipContact && i == 1)
                Check(distance <= contactTolerance,"working hand physically meets the rendered first-slot bouquet within " + contactTolerance.ToString("F2") + " units");
        }
        deadline = Time.time + 5;
        while ((resident.IsArranging || resident.animator.IsInTransition(0)) && Time.time < deadline) yield return null;
        yield return null;
        Check(resident.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle") && resident.CompletedActivities == completed+1 &&
            resident.StartedActivities == started+1,"activity finishes once and returns to native Idle");
        CheckArm(false); Still("returned_idle");
        Check(JsonUtility.ToJson(garden.state) == presentationBaseline && HashFile(garden.SaveProfilePath) == diskBaseline,
            "full autonomous presentation leaves complete fixture save JSON and disk bytes unchanged");

        completed = resident.CompletedActivities;
        int interrupted = resident.InterruptedActivities;
        Check(resident.RequestArrangement(),"a visible bouquet accepts a fresh presentation request");
        deadline = Time.time + 5;
        while ((!resident.IsArranging || resident.animator.GetCurrentAnimatorStateInfo(0).normalizedTime < .30f) && Time.time < deadline)
            yield return null;
        Check(resident.IsArranging,"second activity reaches real hand-working pose before greeting");
        resident.animator.SetTrigger("Greet");
        deadline = Time.time + 2;
        while (!resident.animator.GetCurrentAnimatorStateInfo(0).IsName("Greeting") && Time.time < deadline) yield return null;
        Check(resident.animator.GetCurrentAnimatorStateInfo(0).IsName("Greeting"),"existing Greet interrupts working activity");
        yield return new WaitForSeconds(.3f);
        CheckArm(false); Still("greet_interrupt");
        deadline = Time.time + 4;
        while ((!resident.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle") || resident.animator.IsInTransition(0)) && Time.time < deadline)
            yield return null;
        Check(resident.InterruptedActivities == interrupted+1 && resident.CompletedActivities == completed,
            "greeting interruption is not counted as a completed bouquet activity");
        Check(JsonUtility.ToJson(garden.state) == presentationBaseline && HashFile(garden.SaveProfilePath) == diskBaseline,
            "greeting interrupt leaves stock, coins, ownership, claims and complete save bytes unchanged");

        interrupted = resident.InterruptedActivities;
        Check(resident.RequestArrangement(),"displayed bouquet accepts cancellation-case presentation request");
        deadline = Time.time + 5;
        while ((!resident.IsArranging || resident.animator.GetCurrentAnimatorStateInfo(0).normalizedTime < .30f) && Time.time < deadline)
            yield return null;
        Check(resident.IsArranging,"cancellation begins during a real native work pose");
        var cancelled = garden.bouquetService.CancelExhibition();
        Check(cancelled.ok && resident.display.VisibleCount == 0 && garden.state.bouquets.owned.Length == 1,
            "actual CancelExhibition returns bouquet ownership and clears world display");
        presentationBaseline = JsonUtility.ToJson(garden.state); diskBaseline = HashFile(garden.SaveProfilePath);
        deadline = Time.time + 1.5f;
        while ((!resident.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle") || resident.animator.IsInTransition(0)) && Time.time < deadline)
            yield return null;
        yield return null;
        Check(resident.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle") && !resident.HasDisplayedBouquet,
            "removing the last actual bouquet cleanly cancels activity and returns Idle");
        CheckArm(false); Still("empty_table_idle");
        yield return new WaitForSeconds(1.5f);
        Check(!resident.RequestArrangement() && !resident.IsArranging && resident.InterruptedActivities == interrupted+1 &&
            resident.CompletedActivities == completed,"empty table refuses work and cancellation is counted as interruption");
        Check(garden.InventoryCount("rose") == roseStock && garden.state.coins == coins &&
            JsonUtility.ToJson(garden.state) == presentationBaseline && HashFile(garden.SaveProfilePath) == diskBaseline,
            "empty-table presentation changes no stock, coins or saved gameplay outcome");
        Check(rootViolations == 0 && legViolations == 0,"resident root and both leg joints stay anchored on every observed frame");
        Check(HashFile(normalProfile) == normalHash,"normal player profile bytes/existence remain untouched");
        Check(runtimeErrors == 0,"live sequence produced no runtime errors");
        recording = false;
        Restore();
        Check(JsonUtility.ToJson(garden.state) == backup,"original isolated fixture state restored exactly");
        File.WriteAllText(Path.Combine(outputDirectory,"validation.txt"),string.Join("\n",checks) +
            "\nframes="+frames+"\nrootViolations="+rootViolations+"\nlegViolations="+legViolations+
            "\nruntimeErrors="+runtimeErrors+"\nNative Unity Play Mode evidence; shoulder seams and illustration quality require visual review.\n");
        Finished = Passed = true;
        Debug.Log("RESIDENT_ACTIVITY_PASS " + checks.Count + " checks; " + frames + " live frames; player profile untouched.",this);
    }

    void CaptureAnchors()
    {
        rootPosition = resident.transform.localPosition; rootRotation = resident.transform.localRotation; rootScale = resident.transform.localScale;
        legs = resident.GetComponentsInChildren<Transform>(true).Where(t => t.name == "left-leg" || t.name == "right-leg").ToArray();
        Check(legs.Length == 2,"original two source leg joints exist");
        legPositions = legs.Select(t => t.localPosition).ToArray(); legRotations = legs.Select(t => t.localRotation).ToArray(); legScales = legs.Select(t => t.localScale).ToArray();
    }

    void CheckArm(bool working)
    {
        const string upper="SourceResidentCutout/UpperBody";
        var original = resident.transform.Find(upper+"/right-arm/art").GetComponent<SpriteRenderer>();
        var arm = resident.transform.Find(upper+"/BouquetActivityArm/art").GetComponent<SpriteRenderer>();
        var hand = resident.transform.Find(upper+"/BouquetActivityArm/Forearm/art").GetComponent<SpriteRenderer>();
        Check(original.enabled == !working && arm.enabled == working && hand.enabled == working,
            (working ? "only segmented arm is visible during work" : "original arm restored and both activity segments hidden")+
            " [original="+original.enabled+",upper="+arm.enabled+",forearm="+hand.enabled+"]");
    }

    float FingerDistance()
    {
        var finger = resident.transform.Find("SourceResidentCutout/UpperBody/BouquetActivityArm/Forearm/FingerPinchPoint");
        var slot = resident.display.slots[0];
        return Vector2.Distance(finger.position,slot.position + Vector3.up * resident.display.stemHeight * .38f);
    }

    void LateUpdate()
    {
        if (!setup || restored || !resident) return;
        if (Vector3.Distance(resident.transform.localPosition,rootPosition) > .00001f ||
            Quaternion.Angle(resident.transform.localRotation,rootRotation) > .0001f || resident.transform.localScale != rootScale) rootViolations++;
        if (legs != null) for(int i=0;i<legs.Length;i++)
            if (Vector3.Distance(legs[i].localPosition,legPositions[i]) > .00001f ||
                Quaternion.Angle(legs[i].localRotation,legRotations[i]) > .0001f || legs[i].localScale != legScales[i]) legViolations++;
        if (!recording || Time.time < nextFrame || !closeRender) return;
        nextFrame = Time.time + 1f/12;
        Capture(Path.Combine(outputDirectory,"frames","frame_"+(frames++).ToString("D4")+".png"),true);
    }

    void Still(string name)
    { Capture(Path.Combine(outputDirectory,name+"_scene.png"),false); Capture(Path.Combine(outputDirectory,name+"_close.png"),true); }

    void Capture(string path, bool close)
    {
        var camera = garden.gardenCamera; var target = camera.targetTexture; var active = RenderTexture.active;
        var position = camera.transform.position; float size = camera.orthographicSize; float aspect = camera.aspect;
        bool hudEnabled = garden.hud.enabled;
        var rt = close ? closeRender : fullRender; var texture = close ? closeTexture : fullTexture;
        try
        {
            if (close)
            {
                var center = (resident.transform.position + resident.display.transform.position) * .5f + Vector3.up * .65f;
                center.z = position.z; camera.transform.position = center; camera.orthographicSize = 1.55f;
                garden.hud.enabled = false;
            }
            camera.targetTexture = rt; camera.aspect = (float)rt.width/rt.height;
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); texture.Apply(); File.WriteAllBytes(path,texture.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = target; RenderTexture.active = active; camera.transform.position = position;
            camera.orthographicSize = size; camera.aspect = aspect; garden.hud.enabled = hudEnabled;
        }
    }

    void Check(bool valid, string message)
    { if (!valid) throw new InvalidOperationException(message); checks.Add(message); }

    static string HashFile(string path)
    {
        if (!File.Exists(path)) return "missing";
        using(var hash=SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-","");
    }

    void Restore()
    {
        if (restored || !setup) return;
        restored = true; recording = false;
        if (resident)
        {
            resident.enabled = false;
            resident.animator.ResetTrigger("ArrangeBouquet"); resident.animator.ResetTrigger("Greet");
            resident.animator.Play("Base Layer.Idle",0,0); resident.animator.Update(0);
            resident.firstReactionDelay = oldFirstDelay; resident.repeatDelay = oldRepeatDelay;
        }
        if (garden && backup != null)
        {
            garden.enabled = false; garden.state = JsonUtility.FromJson<UnityGardenSave>(backup);
            garden.RefreshState(); garden.CloseSheet(); garden.enabled = oldGardenEnabled;
        }
        if (resident) resident.enabled = oldResidentEnabled;
        if (fullRender) { fullRender.Release(); Destroy(fullRender); }
        if (closeRender) { closeRender.Release(); Destroy(closeRender); }
        if (fullTexture) Destroy(fullTexture); if (closeTexture) Destroy(closeTexture);
    }

    void OnDestroy() => Restore();
}
#endif
