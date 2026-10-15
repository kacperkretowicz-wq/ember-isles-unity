using UnityEngine;

public sealed partial class GardenZdzislawObservation
{
    public bool useT08=true;
    public bool reducedMotion;
    static readonly int Note=Animator.StringToHash("NoteObservation");
    static readonly int Noting=Animator.StringToHash("Base Layer.NoteObservation");
    static readonly int Gaze=Animator.StringToHash("GazeSide");
    bool t08,wasNoting,cozyEnabled;
    float nextBlink,blinkUntil;
    SpriteRenderer eyelids,eyelidsRight;
    Transform writingArt;
    GameObject notes;
    Mesh noteMesh;
    Material noteMaterial;
    CozyProceduralAnimator presentation;
    CozyResident legacyRoot;
    RuntimeAnimatorController originalController;
    public bool IsNoting=>t08 && animator && animator.isActiveAndEnabled && animator.GetCurrentAnimatorStateInfo(0).fullPathHash==Noting;
    public int CompletedNotes {get;private set;}
    public int Blinks {get;private set;}
    public float CooldownRemaining=>Mathf.Max(0,nextObservation-Time.time);
    public bool IsT08=>t08;
    public void SetReducedMotion(bool value){reducedMotion=value;if(presentation)presentation.SetReducedMotion(value);}

    void InitializeT08()
    {
        if(!useT08)return;
        string prefix=animator.transform.Find("Visuals/SourceResidentCutout")?"Visuals/":"";
        var controller=Resources.Load<RuntimeAnimatorController>("Zdzislaw/Zdzislaw_T08"+(prefix.Length>0?"_Visuals":""));
        if(!controller)return;
        originalController=animator.runtimeAnimatorController;animator.runtimeAnimatorController=controller;t08=true;
        presentation=GetComponent<CozyProceduralAnimator>();if(presentation)presentation.breathing=0;
        // Legacy resident bobs the ground root. T08 keeps locomotion anchored and
        // delegates breathing/reduced motion to the existing Visuals owner only.
        legacyRoot=GetComponent<CozyResident>();if(legacyRoot){cozyEnabled=legacyRoot.enabled;legacyRoot.enabled=false;}
        var upper=animator.transform.Find(prefix+"SourceResidentCutout/UpperBody");
        var lid=upper.Find("head/UnverifiedEyelidArtHidden");
        if(lid){eyelids=CreateLid(lid,-.185f);eyelidsRight=CreateLid(lid,-.095f);}
        writingArt=upper.Find("right-arm/art");
        BuildNotebook(upper.Find("left-arm"),upper.Find("left-arm/art").GetComponent<SpriteRenderer>());
        nextBlink=Time.time+3f+(Mathf.Abs(GetEntityId().GetHashCode())%397)/100f;
        SetReducedMotion(reducedMotion);
    }
    void UpdateT08()
    {
        if(!t08)return;
        if(presentation && presentation.reducedMotion!=reducedMotion)presentation.SetReducedMotion(reducedMotion);
        bool active=IsObserving && CanSeeButterfly();
        animator.SetFloat(Gaze,active?Direction():0,.28f,Time.deltaTime);
        bool noting=IsNoting;
        if(wasNoting && !noting && lastNoteProgress>=.98f)CompletedNotes++;
        if(noting)lastNoteProgress=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        wasNoting=noting;
        if(notes)notes.SetActive(noting || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).fullPathHash==Noting));
        if(Time.time>=nextBlink){blinkUntil=Time.time+.12f;nextBlink=Time.time+3f+Mathf.Repeat(nextBlink*1.618f+GetEntityId().GetHashCode()*.013f,4);Blinks++;}
        if(eyelids)eyelids.enabled=Time.time<blinkUntil;
        if(eyelidsRight)eyelidsRight.enabled=Time.time<blinkUntil;
    }
    float lastNoteProgress;
    void HideT08Props(){if(notes)notes.SetActive(false);if(eyelids)eyelids.enabled=false;if(eyelidsRight)eyelidsRight.enabled=false;}
    SpriteRenderer CreateLid(Transform source,float x)
    {
        var clone=Instantiate(source.gameObject,source.parent);clone.name="T08 eyelid";clone.transform.localPosition=source.localPosition+new Vector3(x,.05f,0);clone.transform.localScale=new Vector3(.5f,1,1);clone.SetActive(true);var renderer=clone.GetComponent<SpriteRenderer>();renderer.enabled=false;return renderer;
    }
    public float WritingContactDistance
    {
        get {if(!writingArt || !notes)return float.PositiveInfinity;var sprite=writingArt.GetComponent<SpriteRenderer>().sprite;var tip=writingArt.TransformPoint(new Vector3((101-sprite.pivot.x)/sprite.pixelsPerUnit,(65-sprite.pivot.y)/sprite.pixelsPerUnit));return Vector3.Distance(tip,notes.transform.position);}
    }
    public bool NotebookBelowFace=>!notes || notes.GetComponent<MeshRenderer>().bounds.max.y<gazeOrigin.position.y-.15f;
    void BuildNotebook(Transform hand,SpriteRenderer arm)
    {
        // Small native mesh, no generated texture, import, package or Inbox dependency.
        // Attached to the existing left hand; its entire outline stays below the chin.
        notes=new GameObject("T08 notebook (presentation only)");notes.transform.SetParent(hand,false);
        notes.transform.localPosition=new Vector3(.02f,-.56f,0);
        var filter=notes.AddComponent<MeshFilter>();var render=notes.AddComponent<MeshRenderer>();
        noteMesh=new Mesh{name="T08 notebook"};
        var vertices=new System.Collections.Generic.List<Vector3>();var colors=new System.Collections.Generic.List<Color>();var triangles=new System.Collections.Generic.List<int>();
        void Quad(float x,float y,float w,float h,Color color,float z){int n=vertices.Count;vertices.Add(new Vector3(x,y,z));vertices.Add(new Vector3(x+w,y,z));vertices.Add(new Vector3(x+w,y+h,z));vertices.Add(new Vector3(x,y+h,z));for(int i=0;i<4;i++)colors.Add(color);triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
        Color outline=new Color(.361f,.239f,.180f);Quad(-.115f,-.09f,.23f,.18f,outline,0);Quad(-.105f,-.08f,.21f,.16f,new Color(.94f,.87f,.69f),-.001f);
        for(int i=0;i<3;i++)Quad(-.075f,-.045f+i*.035f,.145f,.006f,outline,-.002f);
        noteMesh.SetVertices(vertices);noteMesh.SetColors(colors);noteMesh.SetTriangles(triangles,0);noteMesh.RecalculateBounds();filter.sharedMesh=noteMesh;
        noteMaterial=new Material(Shader.Find("Sprites/Default"));render.sharedMaterial=noteMaterial;render.sortingLayerID=arm.sortingLayerID;render.sortingOrder=arm.sortingOrder+1;notes.SetActive(false);
    }
    void OnDestroy()
    {
        if(legacyRoot)legacyRoot.enabled=cozyEnabled;
        if(animator && originalController)animator.runtimeAnimatorController=originalController;
        if(eyelids)Destroy(eyelids.gameObject);if(eyelidsRight)Destroy(eyelidsRight.gameObject);
        if(notes)Destroy(notes);if(noteMesh)Destroy(noteMesh);if(noteMaterial)Destroy(noteMaterial);
    }
}
