using System.Collections;
using UnityEngine;

// Optional avatar presentation. NativeGarden commits care before this runs.
// A missing rig, a missing path, or a cancelled pour does not roll that commit back.
public sealed class CozyPlayerWork : MonoBehaviour
{
    public NativeGarden garden;
    public CozyPlayerRoutine routine;
    public CozyLayeredCharacter character;
    public Sprite drop;
    public CozyVfxController feedback;
    public bool Succeeded { get; private set; }
    public bool Running { get; private set; }
    public int CompletedWaterLoops { get; private set; }
    public int EmittedDrops { get; private set; }
    public bool CanPresent => isActiveAndEnabled && character && routine && garden && garden.GetComponent<GardenNavigation>();

    ParticleSystem water;
    Material material;
    bool oldStroll, cancelling;
    Coroutine presentation;
    string operationId;
    NativeGarden subscribed;

    void OnEnable() { Subscribe(); }
    void Start() { Subscribe(); }
    void Subscribe()
    {
        if (!garden) garden = GetComponent<NativeGarden>();
        if (garden == subscribed) return;
        Unsubscribe();
        subscribed = garden;
        if (subscribed) subscribed.ActionCommitted += OnActionCommitted;
    }
    void Unsubscribe()
    {
        if (subscribed) subscribed.ActionCommitted -= OnActionCommitted;
        subscribed = null;
    }
    void OnActionCommitted(GardenActionResult notice)
    {
        if (!notice.committed || notice.reason != "water" || notice.reducedMotion || !CanPresent || Running) return;
        operationId = notice.operationId;
        presentation = StartCoroutine(Present(notice.bed));
    }
    public IEnumerator Present(int bedIndex)
    {
        Running = true;
        Succeeded = false;
        oldStroll = routine.strolling;
        routine.strolling = false;
        var navigation = garden.GetComponent<GardenNavigation>();
        var bed = garden.beds != null && bedIndex >= 0 && bedIndex < garden.beds.Length ? garden.beds[bedIndex] : null;
        if (!navigation || bed == null || !bed.root)
        {
            FinishPresentation(false, null);
            yield break;
        }
        var center = GardenNavigation.Ground(bed.root.position + (Vector3)navigation.groundCenterOffset);
        var target = GardenNavigation.World(center + new Vector2(-navigation.bedHalfSize.x - navigation.footClearance - .05f, 0));
        var path = navigation.FindPath(transform.position, target);
        if (path == null)
        {
            FinishPresentation(false, bed);
            yield break;
        }
        foreach (var point in path)
        {
            while ((transform.position - point).sqrMagnitude > .00001f)
            {
                transform.position = Vector3.MoveTowards(transform.position, point, .75f * Time.deltaTime);
                yield return null;
            }
        }
        character.BeginWater();
        EnsureParticles();
        int emitted = 0;
        float next = .8f;
        while (character.Watering)
        {
            if (character.PoseTime >= next && character.PoseTime < 2.4f)
            {
                Emit(bedIndex);
                emitted++;
                next += .16f;
            }
            yield return null;
        }
        FinishPresentation(emitted > 0, bed);
    }
    void FinishPresentation(bool poured, GardenBed bed)
    {
        Succeeded = poured;
        if (poured) CompletedWaterLoops++;
        if (poured && feedback && bed != null && bed.soil) feedback.Celebrate(bed.soil.bounds.center);
        if (character) character.EndWater();
        if (routine) routine.strolling = oldStroll;
        Running = false;
        presentation = null;
        string id = operationId;
        operationId = null;
        if (garden) garden.NotifyPresentationFinished(id);
    }
    public void CancelPresentation()
    {
        if (cancelling) return;
        cancelling = true;
        if (presentation != null)
        {
            StopCoroutine(presentation);
            presentation = null;
        }
        if (character) character.EndWater();
        if (routine) routine.strolling = oldStroll;
        Running = false;
        operationId = null;
        if (water) water.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        cancelling = false;
    }
    void EnsureParticles()
    {
        if (water) return;
        var obj = new GameObject("Krople z ręcznej konewki");
        obj.transform.SetParent(transform, false);
        water = obj.AddComponent<ParticleSystem>();
        water.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = water.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 32;
        main.startLifetime = .45f;
        main.startSize = .06f;
        main.gravityModifier = 0;
        var emission = water.emission;
        emission.enabled = false;
        var shape = water.shape;
        shape.enabled = false;
        material = new Material(Shader.Find("Sprites/Default"));
        if (drop) material.mainTexture = drop.texture;
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = 20000;
        if (drop)
        {
            var sheet = water.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.AddSprite(drop);
        }
    }
    void Emit(int bedIndex)
    {
        if (!character || garden.beds == null || bedIndex < 0 || bedIndex >= garden.beds.Length || !garden.beds[bedIndex].soil) return;
        Vector3 from = character.toolSocket ? character.toolSocket.position : transform.position;
        if (character.tool && character.tool.sprite)
        {
            var bounds = character.tool.sprite.bounds;
            from = character.tool.transform.TransformPoint(new Vector3(bounds.max.x * .88f, bounds.max.y * .5f, 0));
        }
        Vector3 to = garden.beds[bedIndex].soil.bounds.center;
        const float life = .45f;
        var particle = new ParticleSystem.EmitParams { position = from, velocity = (to - from) / life, startLifetime = life, startSize = .10f, startColor = Color.white };
        water.Emit(particle, 1);
        EmittedDrops++;
    }
    void OnDisable()
    {
        bool was = Running;
        string id = operationId;
        CancelPresentation();
        Unsubscribe();
        if (was && garden) garden.NotifyPresentationCancelled(id);
    }
    void OnDestroy() { if (material) Destroy(material); }
}
