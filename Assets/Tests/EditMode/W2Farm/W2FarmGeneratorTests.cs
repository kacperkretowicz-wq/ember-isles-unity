using System;
using System.IO;
using System.Linq;
using Ember.SceneBuild;
using Ember.W2Farm;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public sealed class W2FarmGeneratorTests
{
    [Serializable] sealed class PlanSnapshot { public GardenSnapshot layout_ogrodu=null; }
    [Serializable] sealed class GardenSnapshot { public ObjectSnapshot[] obiekty=null; }
    [Serializable] sealed class ObjectSnapshot
    {
        public string id=null,asset=null,gaj_w2=null,rola_slotu=null;
        public bool chroniony=false,w2_dosadzenie=false;
        public double x=0,y=0,w=0,h=0;
    }
    static ObjectSnapshot[] Objects(string path)=>JsonUtility.FromJson<PlanSnapshot>(
        File.ReadAllText(path).Replace("/workspace/wt-w4-assets/","")).layout_ogrodu.obiekty;

    W2Build built;
    W2TemporaryScene bootstrap;
    [OneTimeSetUp] public void BuildOnce()
    {
        // This fixture owns its startup. Only this initial reset uses Single;
        // every subsequent scene is additive and never replaces another scene.
        bootstrap=W2TemporaryScene.SaveEmpty(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single));
        var before=SceneManager.GetActiveScene();string path=before.path;bool dirty=before.isDirty;
        var roots=before.GetRootGameObjects();int count=SceneManager.sceneCount;
        built=W2FarmGenerator.Build(false);
        Assert.That(SceneManager.GetActiveScene(),Is.EqualTo(before));
        Assert.That(before.path,Is.EqualTo(path));Assert.That(before.isDirty,Is.EqualTo(dirty));
        Assert.That(before.GetRootGameObjects(),Is.EquivalentTo(roots));
        Assert.That(SceneManager.sceneCount,Is.EqualTo(count+1));
    }
    [OneTimeTearDown] public void Close()
    { try { built?.Dispose(); } finally { bootstrap?.Dispose(); } }

    [Test] public void LayoutValidator_ProtectedObjects_Parcels_Shadows_Depth_Camera()
    { var result=W2LayoutValidator.Check(built);Assert.That(result.Pass,Is.True,result.ToText()); }

    [Test] public void R9LevelsScheduleBedsAndObstaclesMatchPinnedR8()
    {
        var result=W2PlanContract.Validate(File.ReadAllText(W2FarmGenerator.Data+"w2.plan.json"),built.Registry);
        Assert.That(result.Pass,Is.True,result.ToText());
        Assert.That(built.Items.Count(i=>!string.IsNullOrEmpty(i.removalKind)),Is.EqualTo(50));
        Assert.That(W2LayoutValidator.NoCostLabels(built.Root),Is.True);
        Assert.That(built.Items.Count(i=>i.kind=="grzadka"&&!i.protectedObject),Is.EqualTo(18));
    }

    [TestCase("X7-01", "left")] [TestCase("X7-01", "right")]
    [TestCase("X7-01", "top")] [TestCase("X7-01", "bottom")]
    [TestCase("X7-01-lock", "left")] [TestCase("X7-01-lock", "right")]
    [TestCase("X7-01-lock", "top")] [TestCase("X7-01-lock", "bottom")]
    public void LayoutValidatorRejectsClippedParcelOrSignAtEveryPhoneEdge(string id,string edge)
    {
        var item=built.Items.Single(i=>i.id==id);var before=item.transform.position;
        var camera=built.Root.phoneCamera;var pos=camera.transform.position;
        try
        {
            if(edge=="left")pos.x-=camera.orthographicSize*camera.aspect;
            if(edge=="right")pos.x+=camera.orthographicSize*camera.aspect;
            if(edge=="top")pos.y+=camera.orthographicSize;
            if(edge=="bottom")pos.y-=camera.orthographicSize;
            item.transform.position=new Vector3(pos.x,pos.y,0);
            var report=W2LayoutValidator.Check(built);
            Assert.That(report.Fails.Any(f=>f.Id==id+" telefon"),Is.True,report.ToText());
        }
        finally { item.transform.position=before; }
    }

    [Test] public void LayoutValidatorRejectsDuplicateSceneLevel()
    {
        var item=built.Items.Single(i=>i.id=="X7-01");int before=item.proposedLevel;
        try
        {
            item.proposedLevel=built.Items.Single(i=>i.id=="X7-02").proposedLevel;
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id=="poziomy sceny"),Is.True);
        }
        finally { item.proposedLevel=before; }
    }

    [TestCase("cost")] [TestCase("badge")] [TestCase("day")]
    public void LayoutValidatorRejectsChangedObstacleContract(string field)
    {
        var item=built.Items.First(i=>!string.IsNullOrEmpty(i.removalKind));int cost=item.removalCost,day=item.removalDay;
        GameObject badge=null;
        try
        {
            if(field=="cost")item.removalCost=0;
            if(field=="day")item.removalDay=1;
            if(field=="badge") {
                badge=new GameObject("Oczyszczanie −15");badge.transform.SetParent(item.transform);
                item.removalBadge=badge.AddComponent<SpriteRenderer>();
            }
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id==(field=="badge"?"bez etykiet kosztu":"przeszkody sceny")),Is.True);
        }
        finally { item.removalCost=cost;item.removalDay=day;item.removalBadge=null;if(badge)Object.DestroyImmediate(badge); }
    }

    [Test] public void R10SceneHasNoObstacleCostLabels()
    { Assert.That(W2LayoutValidator.NoCostLabels(built.Root),Is.True); }

    [Test] public void R11EveryLockSignHasNumberAndParcel()
    {
        Assert.That(built.Items.Any(i=>i.id=="W7-drogowskaz"),Is.False);
        Assert.That(W2LayoutValidator.AllLockSignsHaveParcelAndNumber(built),Is.True);
    }

    [TestCase("bare")] [TestCase("inactive")] [TestCase("metadata")] [TestCase("fake-parent")]
    public void R11RejectsOrphanLockSpriteEvenInactiveOrUnreferenced(string mutation)
    {
        var go=new GameObject("orphan lock");go.transform.SetParent(built.Root.transform);
        try {
            go.AddComponent<SpriteRenderer>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ImportedEmber/Inbox/Props/lock-sign.png");
            Assert.That(go.GetComponent<SpriteRenderer>().sprite,Is.Not.Null);
            if(mutation=="metadata") {
                var item=go.AddComponent<W2SceneItem>();item.id="W7-drogowskaz";
                item.sourceAsset="Assets/ImportedEmber/Inbox/Props/lock-sign.png";
                item.registryId=built.Items.Single(i=>i.id=="X7-01-lock").registryId;
                item.visual=go.GetComponent<SpriteRenderer>();
            }
            if(mutation=="fake-parent")go.transform.SetParent(built.Items.Single(i=>i.id=="X7-01-lock").transform);
            if(mutation=="inactive")go.SetActive(false);
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id=="klodki z dzialka i numerem"),Is.True);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test] public void R11RejectsLockWithoutVisibleParcelTrace()
    {
        var lot=built.Items.Single(i=>i.id=="X7-01");
        var meshes=lot.GetComponentsInChildren<MeshRenderer>();
        var enabled=meshes.Select(m=>m.enabled).ToArray();
        try {
            foreach(var mesh in meshes)mesh.enabled=false;
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id=="klodki z dzialka i numerem"),Is.True);
        }
        finally { for(int i=0;i<meshes.Length;i++)meshes[i].enabled=enabled[i]; }
    }

    [TestCase(false,false)] [TestCase(true,false)] [TestCase(true,true)]
    public void R10RejectsCostLabelEvenInactiveOrUnreferenced(bool inactive,bool unreferenced)
    {
        var item=built.Items.First(i=>!string.IsNullOrEmpty(i.removalKind));
        var go=new GameObject("unreferenced cost sprite");go.transform.SetParent(item.transform);
        try {
            var badge=go.AddComponent<SpriteRenderer>();badge.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(W2FarmGenerator.Generated+"cost-15.png");
            Assert.That(badge.sprite,Is.Not.Null);
            if(!unreferenced)item.removalBadge=badge;
            go.SetActive(!inactive);
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id=="bez etykiet kosztu"),Is.True);
        }
        finally { item.removalBadge=null;Object.DestroyImmediate(go); }
    }

    [Test] public void R10CoreDistanceLevelsAreStrictlyIncreasing()
    {
        var lots=built.Items.Where(i=>i.kind=="odblokowanie")
            .OrderBy(i=>(i.footprint.center-new Vector2(10,10)).sqrMagnitude).ThenBy(i=>i.id,StringComparer.Ordinal).ToArray();
        Assert.That(lots.Length,Is.EqualTo(20));
        Assert.That(lots.Zip(lots.Skip(1),(a,b)=>a.proposedLevel<b.proposedLevel).All(v=>v),Is.True);
        int a=lots[0].proposedLevel,b=lots[1].proposedLevel;
        try {
            lots[0].proposedLevel=b;lots[1].proposedLevel=a;
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id=="monotonicznosc poziomow"),Is.True);
        }
        finally { lots[0].proposedLevel=a;lots[1].proposedLevel=b; }
    }

    [TestCase("house")] [TestCase("road")]
    public void R10StallRejectsHouseCornerAndDistanceFromWestRoad(string field)
    {
        var stall=built.Items.Single(i=>i.id=="S");var before=stall.transform.position;
        try {
            stall.transform.position=field=="house"?built.Items.Single(i=>i.id=="G01").transform.position+Vector3.left*3:
                before+Vector3.down*10;
            string expected=field=="house"?"stragan od domu":"stragan przy drodze";
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id==expected),Is.True);
        }
        finally { stall.transform.position=before; }
    }

    static Component[] WorldTargets(W2FarmRoot root)=>root.GetComponentsInChildren<SortingGroup>(true)
        .Cast<Component>().Concat(root.GetComponentsInChildren<Renderer>(true)
            .Where(r=>!r.GetComponentInParent<SortingGroup>(true)&&r.sortingOrder>=0)).ToArray();
    static int Order(Component target)=>target is SortingGroup group?group.sortingOrder:((Renderer)target).sortingOrder;
    static string WorldSortingSnapshot(W2FarmRoot root)=>string.Join("\n",WorldTargets(root).Select(t=>
    {
        var item=t.GetComponentInParent<W2SceneItem>(true);
        string key=item.id+(t is SortingGroup?"/group":"/mesh/"+t.transform.GetSiblingIndex());
        return key+"|"+Order(t);
    }).OrderBy(s=>s,StringComparer.Ordinal));

    [Test] public void BuiltWorldSortingIsTotalBeforeTheFirstRender()
    {
        using(var local=W2FarmGenerator.Build(false))
        {
            var targets=WorldTargets(local.Root);
            Assert.That(targets.Select(Order).Distinct().Count(),Is.EqualTo(targets.Length),
                "all world groups and ungrouped fence meshes need unique external orders");
            Assert.That(targets.All(t=>Order(t)>=5000&&Order(t)<=short.MaxValue),Is.True);
            // Independently assert the intended painter order, including exact
            // Y ties (W/DB06) and different Y values that used to round to a tie.
            var items=local.Items.Where(i=>i.GetComponent<SortingGroup>())
                .OrderByDescending(i=>i.transform.position.y).ThenBy(i=>i.id,StringComparer.Ordinal).ToArray();
            var orders=items.Select(i=>i.GetComponent<SortingGroup>().sortingOrder).ToArray();
            Assert.That(orders,Is.Ordered.Ascending,"feet Y then ordinal ID, including inactive flowers");
            Assert.That(items.GroupBy(i=>i.transform.position.y).Any(g=>g.Count()>1),Is.True,
                "fixture must cover exact Y ties");
            Assert.That(WorldSortingSnapshot(local.Root),Is.EqualTo(WorldSortingSnapshot(built.Root)));
        }
    }

    [TestCase(false)] [TestCase(true)]
    public void LayoutValidatorRejectsWorldSortingDrift(bool fence)
    {
        var target=WorldTargets(built.Root).First(t=>fence?t is MeshRenderer:t is SortingGroup);
        int before=Order(target);
        void Set(int order) { if(target is SortingGroup group)group.sortingOrder=order;else ((Renderer)target).sortingOrder=order; }
        try
        {
            Set(before+1);
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id=="sortowanie swiata"),Is.True);
        }
        finally { Set(before);SortingGroup.UpdateAllSortingGroups(); }
    }

    [Test] public void ParcelSignValidationStillRejectsMissingLevelNumber()
    {
        var sign=built.Items.Single(i=>i.id=="X7-01-lock");
        var before=sign.levelNumber;
        try
        {
            sign.levelNumber=null;
            var report=W2LayoutValidator.Check(built);
            Assert.That(report.Fails.Any(f=>f.Id=="tabliczki"),Is.True,report.ToText());
            Assert.That(report.Fails.Any(f=>f.Id=="klodki z dzialka i numerem"),Is.True,report.ToText());
        }
        finally { sign.levelNumber=before; }
    }

    [TestCase("scale")] [TestCase("offset")] [TestCase("value")]
    public void ParcelSignValidationRejectsAnOversizedMisplacedOrWrongNumber(string mutation)
    {
        var sign=built.Items.Single(i=>i.id=="X7-01-lock");var number=sign.levelNumber;
        var scale=number.transform.localScale;var position=number.transform.localPosition;var sprite=number.sprite;
        try
        {
            if(mutation=="scale")number.transform.localScale*=5;
            if(mutation=="offset")number.transform.localPosition+=Vector3.up;
            if(mutation=="value")number.sprite=built.Items.First(i=>i.levelNumber&&i.levelNumber.sprite!=sprite).levelNumber.sprite;
            var report=W2LayoutValidator.Check(built);
            Assert.That(report.Fails.Any(f=>f.Id=="tabliczki"),Is.True,report.ToText());
        }
        finally { number.transform.localScale=scale;number.transform.localPosition=position;number.sprite=sprite; }
    }

    [Test] public void LayoutValidatorRejectsLegacyWorldText()
    {
        var label=new GameObject("Legacy world label",typeof(TextMesh));label.transform.SetParent(built.Root.transform,false);
        try
        {
            label.GetComponent<TextMesh>().text="Łąka\nL16*";
            Assert.That(W2LayoutValidator.Check(built).Fails.Any(f=>f.Id=="bez etykiet"),Is.True);
        }
        finally { Object.DestroyImmediate(label); }
    }

    [Test] public void CameraSettingsAreRestoredWhenW2RootIsReenabled()
    {
        var root=built.Root;var camera=root.phoneCamera;
        var position=camera.transform.position;float size=camera.orthographicSize;
        root.enabled=false;
        try
        {
            camera.transparencySortMode=TransparencySortMode.Default;camera.transparencySortAxis=Vector3.forward;camera.aspect=1;
            root.enabled=true;
            AssertPhoneCamera(camera);
            Assert.That(camera.transform.position,Is.EqualTo(position));Assert.That(camera.orthographicSize,Is.EqualTo(size));
        }
        finally { root.enabled=true;root.ConfigurePhoneCamera(); }
    }

    static void AssertPhoneCamera(Camera camera)
    {
        Assert.That(camera.transparencySortMode,Is.EqualTo(TransparencySortMode.CustomAxis));
        Assert.That(camera.transparencySortAxis,Is.EqualTo(Vector3.up));Assert.That(camera.aspect,Is.EqualTo(1080f/2340));
    }
    readonly struct PixelDifference
    {
        // odbior-r7-render/editmode.xml: reload and a cold no-operation pair
        // both changed [537,1338] by 1/255; warm pair: zero. One discarded
        // setup frame did not remove that engine noise after reload. Cap BOTH
        // amplitude and area: <=2/255 on <=0.01% pixels (252 at phone size).
        public bool WithinRenderTolerance=>MaxDelta<=2&&(long)ChangedPixels*10000<=TotalPixels;
        public readonly int ChangedPixels,MaxDelta,TotalPixels;
        public readonly int MinX,MinY,MaxX,MaxY;
        public PixelDifference(Color32[] before,Color32[] after,int width)
        {
            if(width<=0||before.Length!=after.Length||before.Length%width!=0)
                throw new ArgumentException("Pixel buffers must have the same complete rows.");
            ChangedPixels=MaxDelta=0;TotalPixels=before.Length;
            MinX=width;MinY=before.Length/width;MaxX=MaxY=-1;
            for(int i=0;i<before.Length;i++)
            {
                var a=before[i];var b=after[i];
                int delta=Math.Max(Math.Max(Math.Abs(a.r-b.r),Math.Abs(a.g-b.g)),
                    Math.Max(Math.Abs(a.b-b.b),Math.Abs(a.a-b.a)));
                if(delta==0)continue;
                ChangedPixels++;MaxDelta=Math.Max(MaxDelta,delta);
                int x=i%width,y=i/width;
                MinX=Math.Min(MinX,x);MinY=Math.Min(MinY,y);MaxX=Math.Max(MaxX,x);MaxY=Math.Max(MaxY,y);
            }
        }
        public override string ToString()=>"changed_pixels="+ChangedPixels+"/"+TotalPixels+
            ", max_channel_delta="+MaxDelta+"/255, bbox(bottom-left,inclusive)="+
            (ChangedPixels==0?"empty":"["+MinX+","+MinY+".."+MaxX+","+MaxY+"]");
    }
    static PixelDifference PhoneDifference(Texture2D before,Texture2D after)
    {
        Assert.That(after.width,Is.EqualTo(before.width));Assert.That(after.height,Is.EqualTo(before.height));
        return new PixelDifference(before.GetPixels32(),after.GetPixels32(),before.width);
    }
    static void AssertSamePhone(Texture2D baseline,Camera camera,string stage,string renderDiagnostics)
    {
        var image=W2ReviewRunner.Render(camera,1080,2340);
        try
        {
            var difference=PhoneDifference(baseline,image);
            string message=stage+": warm phone pixels (max delta <=2/255 on <=0.01% pixels); "+difference+"; "+renderDiagnostics;
            TestContext.WriteLine(message);
            Assert.That(difference.WithinRenderTolerance,Is.True,message);
        }
        finally { Object.DestroyImmediate(image); }
    }

    [Test] public void SavedSceneAndPrefabKeepExactPhonePixels()
    {
        var previous=SceneManager.GetActiveScene();Texture2D baseline=null,cold=null,repeat=null;Scene reloaded=default;
        Matrix4x4 projection=default,view=default;
        string sorting=null,renderDiagnostics=null;
        string backup=Path.Combine(Path.GetTempPath(),"ember-w2-reload-tests",Guid.NewGuid().ToString("N"));
        try
        {
            using(var local=W2FarmGenerator.Build(false))
            {
                var camera=local.Root.phoneCamera;
                sorting=WorldSortingSnapshot(local.Root);
                // Same capture path/settings for every frame. No group update,
                // save, reload or world mutation between either render->render pair.
                cold=W2ReviewRunner.Render(camera,1080,2340,updateSortingGroups:false,warmUp:false);
                repeat=W2ReviewRunner.Render(camera,1080,2340,updateSortingGroups:false,warmUp:false);
                string coldDiagnostics="cold render->render (no operation): "+PhoneDifference(cold,repeat);
                Object.DestroyImmediate(cold);cold=null;Object.DestroyImmediate(repeat);repeat=null;
                // The cold pair is diagnostic only. Baseline and all compared
                // captures use the same two discarded warm-up frames, also for
                // each new camera after reload/prefab activation.
                baseline=W2ReviewRunner.Render(camera,1080,2340,updateSortingGroups:false);
                repeat=W2ReviewRunner.Render(camera,1080,2340,updateSortingGroups:false);
                var noOperation=PhoneDifference(baseline,repeat);
                renderDiagnostics=coldDiagnostics+"; warm render->render (no operation): "+noOperation;
                TestContext.WriteLine(renderDiagnostics);
                Assert.That(noOperation.ChangedPixels,Is.Zero,"warm render->render: exact phone pixels; "+renderDiagnostics);
                Object.DestroyImmediate(repeat);repeat=null;
                projection=camera.projectionMatrix;view=camera.worldToCameraMatrix;
                SortingGroup.UpdateAllSortingGroups();
                AssertSamePhone(baseline,camera,"after explicit group update",renderDiagnostics);
                SortingGroup.UpdateAllSortingGroups();
                AssertSamePhone(baseline,camera,"after repeated group update",renderDiagnostics);
                W2FarmGenerator.Persist(local,backup);
                AssertSamePhone(baseline,camera,"after save, before close",renderDiagnostics);
            }
            reloaded=EditorSceneManager.OpenScene(W2FarmGenerator.ScenePath,OpenSceneMode.Additive);
            var root=reloaded.GetRootGameObjects().Single(g=>g.GetComponent<W2FarmRoot>()).GetComponent<W2FarmRoot>();
            Assert.That(WorldSortingSnapshot(root),Is.EqualTo(sorting),"serialized world sorting");
            AssertPhoneCamera(root.phoneCamera);
            Assert.That(root.phoneCamera.projectionMatrix,Is.EqualTo(projection));Assert.That(root.phoneCamera.worldToCameraMatrix,Is.EqualTo(view));
            var layout=W2LayoutValidator.Check(built,root);
            Assert.That(layout.Pass,Is.True,layout.ToText());
            AssertSamePhone(baseline,root.phoneCamera,"scene reload",renderDiagnostics);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(W2FarmGenerator.PrefabPath);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,reloaded);
            try
            {
                Assert.That(WorldSortingSnapshot(instance.GetComponent<W2FarmRoot>()),Is.EqualTo(sorting),"prefab world sorting");
                instance.SetActive(false);
                AssertSamePhone(baseline,root.phoneCamera,"after prefab registration/deactivation",renderDiagnostics);
                root.gameObject.SetActive(false);instance.SetActive(true);
                var camera=instance.GetComponent<W2FarmRoot>().phoneCamera;AssertPhoneCamera(camera);
                AssertSamePhone(baseline,camera,"prefab instance",renderDiagnostics);
            }
            finally { Object.DestroyImmediate(instance); }
        }
        finally
        {
            if(reloaded.IsValid()&&reloaded.isLoaded)EditorSceneManager.CloseScene(reloaded,true);
            if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
            if(baseline)Object.DestroyImmediate(baseline);
            if(cold)Object.DestroyImmediate(cold);if(repeat)Object.DestroyImmediate(repeat);
        }
    }

    [Test] public void GeneratorKeepsOtherScenesAndTheirDirtyState()
    {
        var previous=SceneManager.GetActiveScene();int scenes=SceneManager.sceneCount;
        var marker=new GameObject("Other scene sentinel");bool dirty=previous.isDirty;
        string builtPath=built.Scene.path,builtHash=W2FarmGenerator.Sha(builtPath);bool builtDirty=built.Scene.isDirty;
        try
        {
            using(var second=W2FarmGenerator.Build(false))
            {
                Assert.That(SceneManager.sceneCount,Is.EqualTo(scenes+1));Assert.That(marker,Is.Not.Null);
                Assert.That(marker.scene,Is.EqualTo(previous));Assert.That(previous.isDirty,Is.EqualTo(dirty));
                Assert.That(SceneManager.GetActiveScene(),Is.EqualTo(previous));
                Assert.That(second.Root.gameObject.scene,Is.Not.EqualTo(previous));
                Assert.That(built.Root.gameObject.scene,Is.EqualTo(built.Scene));
                Assert.That(built.Scene.isDirty,Is.EqualTo(builtDirty));Assert.That(built.Scene.path,Is.EqualTo(builtPath));
                Assert.That(W2FarmGenerator.Sha(builtPath),Is.EqualTo(builtHash),"second Build must not save the first build");
            }
        }
        finally { Object.DestroyImmediate(marker); }
    }
    [Test] public void DeterministicGenerationProducesTheSameSemanticScene()
    {
        string Snapshot(W2Build b)=>string.Join("\n",b.Items.OrderBy(i=>i.id,StringComparer.Ordinal).Select(i=>
            i.id+"|"+i.registryId+"|"+i.transform.position.ToString("R")+"|"+i.gameObject.activeSelf+"|"+i.transform.parent.name+"|"+i.sourceGuid));
        using(var again=W2FarmGenerator.Build(false))
        {
            Assert.That(Snapshot(again),Is.EqualTo(Snapshot(built)));
            Assert.That(WorldSortingSnapshot(again.Root),Is.EqualTo(WorldSortingSnapshot(built.Root)));
        }
    }
    [TestCase(false)] [TestCase(true)]
    public void GeneratorKeepsSavedScenesAndTheirDirtyState(bool dirty)
    {
        var previous=SceneManager.GetActiveScene();
        var owned=W2TemporaryScene.CreateAdditive();var fixture=owned.Scene;
        string path=fixture.path;
        try
        {
            SceneManager.SetActiveScene(fixture);
            var marker=new GameObject("Saved scene sentinel");
            Assert.That(EditorSceneManager.SaveScene(fixture,path),Is.True);
            string hash=W2FarmGenerator.Sha(path);
            if(dirty) { marker.transform.position=Vector3.right;EditorSceneManager.MarkSceneDirty(fixture); }
            Assert.That(fixture.isDirty,Is.EqualTo(dirty));
            int scenes=SceneManager.sceneCount;
            using(var second=W2FarmGenerator.Build(false))
            {
                Assert.That(SceneManager.sceneCount,Is.EqualTo(scenes+1));
                Assert.That(SceneManager.GetActiveScene(),Is.EqualTo(fixture));
                Assert.That(marker&&fixture.isLoaded,Is.True);Assert.That(marker.scene,Is.EqualTo(fixture));
                Assert.That(fixture.path,Is.EqualTo(path));Assert.That(fixture.isDirty,Is.EqualTo(dirty));
                Assert.That(W2FarmGenerator.Sha(path),Is.EqualTo(hash),"input scene was not saved");
            }
            Assert.That(fixture.isLoaded&&marker,Is.True);
        }
        finally
        {
            SceneManager.SetActiveScene(previous);owned.Dispose();
        }
    }

    [TestCase(false)] [TestCase(true)]
    public void UntitledInputIsRejectedWithoutSavingClosingOrReplacingIt(bool dirty)
    {
        var previous=SceneManager.GetActiveScene();
        var fixture=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(fixture);
            if(dirty) { new GameObject("Untitled sentinel");EditorSceneManager.MarkSceneDirty(fixture); }
            var roots=fixture.GetRootGameObjects();int count=SceneManager.sceneCount;
            Assert.That(fixture.isDirty,Is.EqualTo(dirty));
            var error=Assert.Throws<InvalidOperationException>(()=>W2FarmGenerator.Build(false));
            Assert.That(error.Message,Does.Contain("scena bez ścieżki"));
            Assert.That(fixture.isLoaded,Is.True);Assert.That(fixture.path,Is.Empty);
            Assert.That(fixture.isDirty,Is.EqualTo(dirty));
            Assert.That(fixture.GetRootGameObjects(),Is.EquivalentTo(roots));
            Assert.That(SceneManager.GetActiveScene(),Is.EqualTo(fixture));
            Assert.That(SceneManager.sceneCount,Is.EqualTo(count));
        }
        finally { SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(fixture,true); }
    }

    [Test] public void RenderIsolatesW2AndRestoresCameraWithoutChangingAnotherScene()
    {
        var camera=built.Root.phoneCamera;var previous=SceneManager.GetActiveScene();
        var mask=camera.overrideSceneCullingMask;var sceneMask=EditorSceneManager.GetSceneCullingMask(built.Scene);
        var target=camera.targetTexture;var active=RenderTexture.active;float aspect=camera.aspect;
        var clearFlags=camera.clearFlags;bool msaa=camera.allowMSAA,hdr=camera.allowHDR;
        bool dynamicResolution=camera.allowDynamicResolution,srgbWrite=GL.sRGBWrite;
        RenderTexture sentinelTarget=null,sentinelActive=null;
        Texture2D baseline=null,image=null;
        void AssertRestored(bool expectedDynamicResolution,bool expectedSrgb)
        {
            Assert.That(camera.targetTexture,Is.EqualTo(sentinelTarget),"camera.targetTexture");
            Assert.That(RenderTexture.active,Is.EqualTo(sentinelActive),"RenderTexture.active");
            Assert.That(camera.aspect,Is.EqualTo(aspect),"camera.aspect");
            Assert.That(camera.overrideSceneCullingMask,Is.EqualTo(mask),"camera.overrideSceneCullingMask");
            Assert.That(camera.clearFlags,Is.EqualTo(CameraClearFlags.Nothing),"camera.clearFlags");
            Assert.That(camera.allowMSAA,Is.True,"camera.allowMSAA");
            Assert.That(camera.allowHDR,Is.True,"camera.allowHDR");
            Assert.That(camera.allowDynamicResolution,Is.EqualTo(expectedDynamicResolution),"camera.allowDynamicResolution");
            Assert.That(GL.sRGBWrite,Is.EqualTo(expectedSrgb),"GL.sRGBWrite");
            Assert.That(EditorSceneManager.GetSceneCullingMask(built.Scene),Is.EqualTo(sceneMask),"W2 scene culling mask");
        }
        using(var fixture=W2TemporaryScene.CreateAdditive())
        try
        {
            sentinelTarget=RenderTexture.GetTemporary(16,16,0);sentinelActive=RenderTexture.GetTemporary(8,8,0);
            camera.targetTexture=sentinelTarget;RenderTexture.active=sentinelActive;
            camera.clearFlags=CameraClearFlags.Nothing;camera.allowMSAA=true;camera.allowHDR=true;
            camera.allowDynamicResolution=true;GL.sRGBWrite=!srgbWrite;
            bool expectedDynamicResolution=camera.allowDynamicResolution,expectedSrgb=GL.sRGBWrite;
            baseline=W2ReviewRunner.Render(camera,108,234);
            AssertRestored(expectedDynamicResolution,expectedSrgb);
            SceneManager.SetActiveScene(fixture.Scene);
            var blocker=new GameObject("Foreign magenta blocker",typeof(SpriteRenderer));
            blocker.transform.position=new Vector3(camera.transform.position.x,camera.transform.position.y,-1);
            blocker.transform.localScale=Vector3.one*1000;
            var renderer=blocker.GetComponent<SpriteRenderer>();
            renderer.sprite=built.Items.First(i=>i.visual).visual.sprite;renderer.color=Color.magenta;renderer.sortingOrder=30000;
            Assert.That(EditorSceneManager.SaveScene(fixture.Scene,fixture.Scene.path),Is.True);
            string hash=W2FarmGenerator.Sha(fixture.Scene.path);bool dirty=fixture.Scene.isDirty;
            var foreignMask=EditorSceneManager.GetSceneCullingMask(fixture.Scene);
            foreach(bool state in new[]{false,true})
            {
                // Seed/snapshot immediately before Render, after SaveScene and
                // other native work; compare the effective state on this backend.
                camera.allowDynamicResolution=state;RenderTexture.active=sentinelActive;GL.sRGBWrite=state;
                expectedDynamicResolution=camera.allowDynamicResolution;expectedSrgb=GL.sRGBWrite;
                image=W2ReviewRunner.Render(camera,108,234);
                AssertRestored(expectedDynamicResolution,expectedSrgb);
                Assert.That(image.GetPixels32(),Is.EqualTo(baseline.GetPixels32()),"foreign scene must not enter W2 render");
                Assert.That(renderer.enabled,Is.True);Assert.That(fixture.Scene.isDirty,Is.EqualTo(dirty));
                Assert.That(W2FarmGenerator.Sha(fixture.Scene.path),Is.EqualTo(hash));
                Assert.That(EditorSceneManager.GetSceneCullingMask(fixture.Scene),Is.EqualTo(foreignMask),"foreign scene culling mask");
                Assert.That(SceneManager.GetActiveScene(),Is.EqualTo(fixture.Scene));
                Object.DestroyImmediate(image);image=null;
            }
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            camera.targetTexture=target;camera.aspect=aspect;camera.clearFlags=clearFlags;
            camera.allowMSAA=msaa;camera.allowHDR=hdr;camera.allowDynamicResolution=dynamicResolution;
            if(baseline)Object.DestroyImmediate(baseline);if(image)Object.DestroyImmediate(image);
            if(sentinelTarget)RenderTexture.ReleaseTemporary(sentinelTarget);if(sentinelActive)RenderTexture.ReleaseTemporary(sentinelActive);
            RenderTexture.active=active;GL.sRGBWrite=srgbWrite;
        }
    }
    [Test] public void EveryShadowContactsTheLowerArtworkAndProjectsRightDown()
    {
        foreach(var item in built.Items.Where(i=>i.visual))
        {
            var height=(float)built.Registry.VisibleHeight(built.Registry.Get(item.registryId));
            Assert.That(item.contactShadow.bounds.Contains(new Vector3(item.shadowContact.x,item.shadowContact.y,0)),Is.True,item.id);
            Assert.That(item.shadowCast.x/height,Is.EqualTo(.22f).Within(.0001f),item.id);
            Assert.That(item.shadowCast.y/item.shadowCast.x,Is.EqualTo(-.35f).Within(.0001f),item.id);
        }
    }
    [Test] public void SavedInputsAreNotRewrittenByTheBuilder()
    {
        Assert.That(W2FarmGenerator.Sha(W2FarmGenerator.Data+"w2.plan.json"),Is.EqualTo(built.Root.compositionSha256));
        foreach(var e in built.Registry.Entries.Where(e=>e.IsSprite&&e.InScene))
            Assert.That(File.Exists(e.Sprite)&&File.Exists(e.Sprite+".meta"),Is.True,e.Sprite);
    }
    [Test] public void OriginalW1StillHasZeroLogicFailures()
    {
        var report=PlanLogicValidator.Validate(File.ReadAllText(W1StartComposition.PlanPath),AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath)));
        Assert.That(report.Pass,Is.True,report.ToText());
    }
    [Test] public void AddedLandscapeKeepsParcelSignsVisibleAndCoreFixed()
    {
        var original=Objects("Tools/SceneLoop/W2/Source/r8/PLAN-r8.json");
        var current=Objects(W2FarmGenerator.Data+"w2.plan.json");
        foreach(var o in original.Where(o=>o.chroniony))
        {
            var now=current.Single(n=>n.id==o.id);
            Assert.That(now.x,Is.EqualTo(o.x),o.id+" x");Assert.That(now.y,Is.EqualTo(o.y),o.id+" y");
            Assert.That(now.w,Is.EqualTo(o.w),o.id+" w");Assert.That(now.h,Is.EqualTo(o.h),o.id+" h");
            Assert.That(now.asset,Is.EqualTo(o.asset),o.id+" asset");
        }
        // Tools/SceneLoop/W2/README.md r10: S moved to (-12.75,0) beside P7-zachod-laka.
        // Scene regression: R10StallRejectsHouseCornerAndDistanceFromWestRoad.
        var originalStall=original.Single(o=>o.id=="S");var stall=current.Single(o=>o.id=="S");
        Assert.That(stall.x,Is.EqualTo(-12.75d),"S x r10");Assert.That(stall.y,Is.EqualTo(0d),"S y r10");
        Assert.That(stall.w,Is.EqualTo(originalStall.w),"S w");Assert.That(stall.h,Is.EqualTo(originalStall.h),"S h");
        Assert.That(stall.asset,Is.EqualTo(originalStall.asset),"S asset");
        var added=current.Where(o=>o.w2_dosadzenie).ToArray();
        Assert.That(added.Length,Is.EqualTo(350));
        var signs=built.Items.Where(i=>i.sourceAsset?.EndsWith("/lock-sign.png",StringComparison.Ordinal)==true).ToArray();
        foreach(var o in current.Where(o=>!string.IsNullOrEmpty(o.gaj_w2)))
        {
            var item=built.Items.Single(i=>i.id==o.id);var bounds=W2LayoutValidator.Visible(item,built.Registry);
            foreach(var sign in signs)
                Assert.That(bounds.Intersects(W2LayoutValidator.Visible(sign,built.Registry)),Is.False,item.id+" zasłania "+sign.id);
        }
        Assert.That(current.Count(o=>o.rola_slotu=="gaj"||o.rola_slotu=="drzewo_sadu")+
            built.Items.Count(i=>i.removalKind=="drzewo"),Is.EqualTo(142));
    }
    [Test] public void PhoneGrassCoverageStaysBetween45And60WithoutShadowsOrGroundTints()
    {
        var before=built.Root.phoneCamera.backgroundColor;
        var enabled=built.Root.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
        var result=W2ReviewRunner.Coverage(built);
        Assert.That(result.pass,Is.True,result.ToString());
        Assert.That(built.Root.phoneCamera.backgroundColor,Is.EqualTo(before));
        Assert.That(enabled.All(r=>r.enabled),Is.True,"pomiar przywraca wszystkie renderery");
        var numbers=built.Items.SelectMany(i=>new[]{i.levelNumber,i.removalBadge}).Where(r=>r).ToArray();
        Assert.That(numbers.Length,Is.EqualTo(20));
        try
        {
            foreach(var number in numbers)number.enabled=false;
            var withoutNumbers=W2ReviewRunner.Coverage(built);
            Assert.That(withoutNumbers.occupied_alpha_pixels,Is.EqualTo(result.occupied_alpha_pixels),"liczby nigdy nie zmniejszają trawy");
            Assert.That(numbers.All(n=>!n.enabled),Is.True,"pomiar zachowuje wyłączone liczby");
        }
        finally { foreach(var number in numbers)number.enabled=true; }
    }
    [TestCase("x","10","W2 zachod i os domu")]
    [TestCase("klient","[5.6,12.5]","W2 zachodnia droga")]
    [TestCase("rezerwacja_W4","{\"footprint\":[3,1.2],\"front\":\"+y\"}","W2 rezerwacja W4")]
    public void WestStallContractRejectsBrokenPlan(string key,string value,string expected)
    {
        var text=PlanJsonEdit.SetObject(File.ReadAllText(W2FarmGenerator.Data+"w2.plan.json"),"S",key,value);
        var report=PlanLogicValidator.Validate(text,built.Registry);
        Assert.That(report.Fails.Any(f=>f.Rule=="Stragan"&&f.Id==expected),Is.True,report.ToText());
    }
    [Test] public void RealPhoneRenderKeepsTheWholeStallVisible()
    {
        var image=W2ReviewRunner.Render(built.Root.phoneCamera,1080,2340);
        try
        {
            var result=W2ReviewRunner.Visibility(built,built.Root.phoneCamera,image);
            Assert.That(result.inFrame,Is.True);Assert.That(result.opaquePixels,Is.GreaterThan(100));
            Assert.That(result.obscuredPixels,Is.Zero,result.ToString());
        }
        finally { Object.DestroyImmediate(image); }
    }
    [Test] public void VisibilityMeasurementDetectsAStallUnderTheRoof()
    {
        var stall=built.Items.Single(i=>i.id=="S");var before=stall.transform.position;
        var house=built.Items.Single(i=>i.id=="G01");
        Texture2D image=null;
        try
        {
            stall.transform.position=house.transform.position+Vector3.up*.4f;
            image=W2ReviewRunner.Render(built.Root.phoneCamera,1080,2340);
            var result=W2ReviewRunner.Visibility(built,built.Root.phoneCamera,image);
            Assert.That(result.obscuredPixels,Is.GreaterThan(100),result.ToString());
        }
        finally { stall.transform.position=before;if(image)Object.DestroyImmediate(image); }
    }
}
