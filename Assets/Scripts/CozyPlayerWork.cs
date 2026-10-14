using System.Collections;
using UnityEngine;

// Presentation owns travel and gestures. NativeGarden alone commits care/economy.
public sealed class CozyPlayerWork : MonoBehaviour
{
    public NativeGarden garden;
    public CozyPlayerRoutine routine;
    public CozyLayeredCharacter character;
    public Sprite drop;
    public CozyVfxController feedback;
    public bool Succeeded{get;private set;}
    public bool Running{get;private set;}
    public int CompletedWaterLoops{get;private set;}
    public int EmittedDrops{get;private set;}
    ParticleSystem water;
    Material material;
    bool oldStroll;
    public IEnumerator Water(int bedIndex)
    {
        if(Running)yield break;Succeeded=false;Running=true;oldStroll=routine.strolling;routine.strolling=false;
        var navigation=garden.GetComponent<GardenNavigation>();var bed=garden.beds[bedIndex];
        var center=GardenNavigation.Ground(bed.root.position+(Vector3)navigation.groundCenterOffset);
        var target=GardenNavigation.World(center+new Vector2(-navigation.bedHalfSize.x-navigation.footClearance-.05f,0));
        var path=navigation.FindPath(transform.position,target);
        if(path==null){Finish();yield break;}
        foreach(var point in path){while((transform.position-point).sqrMagnitude>.00001f){transform.position=Vector3.MoveTowards(transform.position,point,.75f*Time.deltaTime);yield return null;}}
        character.BeginWater();EnsureParticles();int emitted=0;float next=.8f;
        while(character.Watering){if(character.PoseTime>=next&&character.PoseTime<2.4f){Emit(bedIndex);emitted++;next+=.16f;}yield return null;}
        Succeeded=emitted>0;CompletedWaterLoops++;if(Succeeded)feedback?.Celebrate(bed.soil.bounds.center);Finish();
    }
    void EnsureParticles()
    {
        if(water)return;var obj=new GameObject("Krople z ręcznej konewki");obj.transform.SetParent(transform,false);water=obj.AddComponent<ParticleSystem>();water.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=water.main;main.playOnAwake=false;main.loop=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=32;main.startLifetime=.45f;main.startSize=.06f;main.gravityModifier=0;var emission=water.emission;emission.enabled=false;var shape=water.shape;shape.enabled=false;
        material=new Material(Shader.Find("Sprites/Default"));if(drop)material.mainTexture=drop.texture;var renderer=obj.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.sortingOrder=20000;
        if(drop){var sheet=water.textureSheetAnimation;sheet.enabled=true;sheet.mode=ParticleSystemAnimationMode.Sprites;sheet.AddSprite(drop);}
    }
    void Emit(int bedIndex)
    {
        // The reference can's spout is on the left, mirrored toward the bed.
        Vector3 from=character.toolSocket.position;
        if(character.tool&&character.tool.sprite){var bounds=character.tool.sprite.bounds;from=character.tool.transform.TransformPoint(new Vector3(bounds.max.x*.88f,bounds.max.y*.5f,0));}
        Vector3 to=garden.beds[bedIndex].soil.bounds.center;
        const float life=.45f;var p=new ParticleSystem.EmitParams{position=from,velocity=(to-from)/life,startLifetime=life,startSize=.10f,startColor=Color.white};water.Emit(p,1);EmittedDrops++;
    }
    void Finish(){character.EndWater();routine.strolling=oldStroll;Running=false;}
    void OnDisable(){if(Running)Finish();if(water)water.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
    void OnDestroy(){if(material)Destroy(material);}
}
