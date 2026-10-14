using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class CozyRigAndAnimationBuilder
{
    public const string BasiaT07Clip = "Assets/Resources/Basia/Basia_ArrangeBouquet_T07.anim";
    const string BasiaUpper = "SourceResidentCutout/UpperBody";
    const string BasiaArm = BasiaUpper + "/BouquetActivityArm";
    const string BasiaForearm = BasiaArm + "/Forearm";

    // Explicit, local action. Never invokes Apply or changes scene geometry.
    public static string BuildBasiaT07()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
        var resident = UnityEngine.Object.FindAnyObjectByType<GardenResidentActivity>();
        if (!resident || resident.gameObject.scene.path != "Assets/Scenes/MojOgrodekSprite.unity") throw new InvalidOperationException("Open the authored garden.");
        if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Basia"))AssetDatabase.CreateFolder("Assets/Resources","Basia");
        string prefix=resident.transform.Find("Visuals/SourceResidentCutout")?"Visuals/":"";
        var source = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/ResidentActivities/Basia_ArrangeBouquet_SingleOutlineCandidate.anim");
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BasiaT07Clip);
        if (!clip) { clip = UnityEngine.Object.Instantiate(source); AssetDatabase.CreateAsset(clip, BasiaT07Clip); }
        else EditorUtility.CopySerialized(source, clip);
        clip.name = "Basia_ArrangeBouquet_T07";
        foreach (var b in AnimationUtility.GetCurveBindings(clip)) AnimationUtility.SetEditorCurve(clip,b,null);
        foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip)) AnimationUtility.SetObjectReferenceCurve(clip,b,null);
        clip.frameRate = 60;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.startTime = 0; settings.stopTime = 1.8f; settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        // Inspect a disposable clone; never sample the protected live scene.
        var clone = UnityEngine.Object.Instantiate(resident.gameObject);
        clone.hideFlags = HideFlags.HideAndDontSave;
        clone.transform.SetPositionAndRotation(resident.transform.position,resident.transform.rotation);
        clone.transform.localScale=resident.transform.lossyScale;
        try
        {
            foreach (var behaviour in clone.GetComponentsInChildren<Behaviour>(true)) behaviour.enabled = false;
            var arm = clone.transform.Find(prefix+BasiaArm); var lower = clone.transform.Find(prefix+BasiaForearm);
            var finger = lower.Find("FingerPinchPoint");
            var original = clone.transform.Find(prefix+BasiaUpper+"/right-arm/art").GetComponent<SpriteRenderer>();
            var sprite = original.sprite;
            Vector3 Pixel(float x,float y) => original.transform.TransformPoint(new Vector3((x-sprite.pivot.x)/sprite.pixelsPerUnit,(sprite.rect.height-y-sprite.pivot.y)/sprite.pixelsPerUnit));
            var restPoint = Pixel(113,94); var elbowPoint = Pixel(107,81);
            arm.localPosition=arm.parent.InverseTransformPoint(Pixel(97,61));
            GardenResidentActivity.FitBasiaCutout(arm.Find("art").GetComponent<SpriteRenderer>(),new Vector2(.28f,.94f),new Vector2(.79f,.13f),lower.localPosition);
            GardenResidentActivity.FitBasiaCutout(lower.Find("art").GetComponent<SpriteRenderer>(),new Vector2(.89f,.55f),new Vector2(.08f,.34f),finger.localPosition);
            foreach(var art in new[]{arm.Find("art"),lower.Find("art")})
            {
                string path=art==arm.Find("art")?BasiaArm+"/art":BasiaForearm+"/art";
                foreach(var axis in new[]{"x","y","z"})
                {
                    int component=axis=="x"?0:axis=="y"?1:2;
                    Curve(path,typeof(Transform),"m_LocalPosition."+axis,AnimationCurve.Constant(0,1.8f,art.localPosition[component]));
                    Curve(path,typeof(Transform),"m_LocalScale."+axis,AnimationCurve.Constant(0,1.8f,art.localScale[component]));
                }
                Curve(path,typeof(Transform),"localEulerAnglesRaw.z",AnimationCurve.Constant(0,1.8f,art.localEulerAngles.z));
            }
            Curve(BasiaArm,typeof(Transform),"m_LocalPosition.x",AnimationCurve.Constant(0,1.8f,arm.localPosition.x));
            Curve(BasiaArm,typeof(Transform),"m_LocalPosition.y",AnimationCurve.Constant(0,1.8f,arm.localPosition.y));
            Vector2 Solve(Vector3 point) => GardenResidentActivity.SolveBasiaArm(lower.localPosition,finger.localPosition,
                arm.parent.InverseTransformPoint(point)-arm.localPosition,arm.parent.InverseTransformPoint(elbowPoint)-arm.localPosition);
            var rest = Solve(restPoint);
            Vector3 contact = resident.display.slots.OrderBy(t=>Vector2.Distance(t.position,arm.position)).First().position + Vector3.up*resident.display.stemHeight*.38f;
            var contactAngles = Solve(contact);
            var shoulder = new AnimationCurve(); var elbow = new AnimationCurve();
            for (int i=0;i<=216;i++)
            {
                float t=i/120f; Vector2 angles;
                if(t<=.18f) angles=rest;
                else if(t<.46f) angles=Vector2.Lerp(rest,contactAngles,Mathf.SmoothStep(0,1,(t-.18f)/.28f));
                else if(t<=1.36f)
                {
                    // Small adjustments stay on the rendered stem, in world space.
                    float u=(t-.46f)/.9f;
                    angles=Solve(contact+Vector3.up*(.012f*Mathf.Sin(u*Mathf.PI*4)*Mathf.Sin(u*Mathf.PI)));
                }
                else angles=Vector2.Lerp(contactAngles,rest,Mathf.SmoothStep(0,1,(t-1.36f)/.44f));
                shoulder.AddKey(t,angles.x); elbow.AddKey(t,angles.y);
            }
            Curve(BasiaArm,typeof(Transform),"localEulerAnglesRaw.z",shoulder);
            Curve(BasiaForearm,typeof(Transform),"localEulerAnglesRaw.z",elbow);
            Curve(BasiaUpper,typeof(Transform),"localEulerAnglesRaw.z",AnimationCurve.Constant(0,1.8f,0));
            Curve(BasiaUpper,typeof(Transform),"localScale.y",AnimationCurve.Constant(0,1.8f,1));
            Curve(BasiaUpper+"/head",typeof(Transform),"localEulerAnglesRaw.z",AnimationCurve.EaseInOut(0,0,.46f,2));
            var head=AnimationUtility.GetEditorCurve(clip,EditorCurveBinding.FloatCurve(BasiaUpper+"/head",typeof(Transform),"localEulerAnglesRaw.z"));
            head.AddKey(new Keyframe(1.36f,2));head.AddKey(new Keyframe(1.8f,0));Curve(BasiaUpper+"/head",typeof(Transform),"localEulerAnglesRaw.z",head);
            foreach(string path in new[]{BasiaUpper+"/right-arm",BasiaUpper+"/left-arm"}) Curve(path,typeof(Transform),"localEulerAnglesRaw.z",AnimationCurve.Constant(0,1.8f,0));
            foreach(string path in new[]{BasiaArm+"/art",BasiaForearm+"/art",BasiaUpper+"/right-arm/art"})
            {
                bool segmented=path!=BasiaUpper+"/right-arm/art";
                // Atomic switch at rest, where both palms coincide. No alpha overlap.
                var keys=new[]{new Keyframe(0,segmented?0:1),new Keyframe(.008333333f,segmented?1:0),new Keyframe(1.8f,segmented?0:1)};
                for(int i=0;i<keys.Length;i++)keys[i].inTangent=keys[i].outTangent=float.PositiveInfinity;
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.DiscreteCurve(path,typeof(SpriteRenderer),"m_Enabled"),new AnimationCurve(keys));
                Curve(path,typeof(SpriteRenderer),"m_Color.a",AnimationCurve.Constant(0,1.8f,1));
            }
            void Curve(string path,Type type,string property,AnimationCurve curve) => AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,type,property),curve);
            EditorUtility.SetDirty(clip);AssetDatabase.SaveAssets();
            string visualsPath="Assets/Resources/Basia/Basia_ArrangeBouquet_T07_Visuals.anim";
            var visuals=AssetDatabase.LoadAssetAtPath<AnimationClip>(visualsPath);
            if(!visuals){visuals=UnityEngine.Object.Instantiate(clip);AssetDatabase.CreateAsset(visuals,visualsPath);}else EditorUtility.CopySerialized(clip,visuals);
            visuals.name="Basia_ArrangeBouquet_T07_Visuals";
            var curves=AnimationUtility.GetCurveBindings(visuals).Select(b=>new{binding=b,curve=AnimationUtility.GetEditorCurve(visuals,b)}).ToArray();
            foreach(var entry in curves)AnimationUtility.SetEditorCurve(visuals,entry.binding,null);
            foreach(var entry in curves){var binding=entry.binding;binding.path="Visuals/"+binding.path;AnimationUtility.SetEditorCurve(visuals,binding,entry.curve);}
            EditorUtility.SetDirty(visuals);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/Evidence/T07");
            var lines=new[]{"clip,path,type,property,keys,resolves"}.Concat(new[]{source,clip,visuals}.SelectMany(c=>AnimationUtility.GetCurveBindings(c).Select(b=>string.Join(",",c.name,b.path,b.type.Name,b.propertyName,AnimationUtility.GetEditorCurve(c,b).length,clone.transform.Find(prefix+(b.path.StartsWith("Visuals/")?b.path.Substring(8):b.path))!=null))));
            File.WriteAllLines("Docs/Evidence/T07/bindings.csv",lines);
            return "T07 built: 180/280/900/440 ms; rest="+rest+" contact="+contactAngles+". Scene/table/feet untouched; owner film acceptance pending.";
        }
        finally { UnityEngine.Object.DestroyImmediate(clone); }
    }
}
