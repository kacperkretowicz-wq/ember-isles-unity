using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Round-3 corrections for the r2 start frame. Originals are archived, not deleted.
// No bitmap or importer edits.
public static class T52V3Round3
{
    static readonly Color Ink = new(.36f, .24f, .18f), Wood = new(.66f, .43f, .25f);
    const string Flower = "Assets/ImportedEmber/Inbox/Props/a2-04-flowering_2x-5eea8df187be.png";
    const string Cherry = "Assets/ImportedEmber/Inbox/Props/cherry_2x-f05d21b0f85f.png";
    static NativeGarden G => SceneAutoFixer.Garden();
    static Transform W => G.GetComponent<CozyWorldLayout>().world;
    static Transform Parcel => W.Find("T52 v3 Działka 20x20");
    static Material Material => W.Find("table").GetComponentInChildren<SpriteRenderer>().sharedMaterial;

    public static string Apply()
    {
        if (Parcel.Find("T52 runda 3")) throw new InvalidOperationException("Round 3 already applied");
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var stall = Parcel.Find("T52 v3 Stragan");
        foreach (var child in stall.Cast<Transform>().Where(t => t.name.StartsWith("Towar")).ToArray()) Archive(child);

        var greenhouse = Parcel.Find("Granice odblokowań/Szklarnia · Poziom 5 · 420");
        greenhouse.position += new Vector3(-40f / 1080f * 6f, 60f / 2340f * 13f, 0);
        var pair = Parcel.Find("Granice odblokowań/Para · 40");

        var table = W.Find("table");
        var basia = W.Find("Basia");
        var tableBox = SceneLayoutValidator.VisibleBounds(table);
        var basiaBox = SceneLayoutValidator.VisibleBounds(basia);
        float footY = tableBox.min.y - .02f;
        float centerX = tableBox.max.x + .10f + basiaBox.size.x * .5f;
        basia.position += (Vector3)new Vector2(centerX - basiaBox.center.x, footY - basiaBox.min.y);
        Retarget(basia);

        var bench = W.Find("T52 Ławka przy stole");
        var chair = W.Find("chair");
        SetPath("Miejsce kolejnej pary", LeftPath(boundary, pair.position));
        SetPath("Szklarnia", GreenhousePath(greenhouse));
        SetPath("Dojście do Basi", new Vector2(-.15f, -.55f), new Vector2(1.2f, -.55f), new Vector2(2.7f, -.55f), basia.GetComponent<SceneLayoutSubject>().Ground, new Vector2(3.8f, 0f));
        Reach(Path("Dojście do Basi"), bench.GetComponent<SceneLayoutSubject>().Ground);
        Reach(Path("Dojście do Basi"), chair.GetComponent<SceneLayoutSubject>().Ground);
        Reach(Path("Dojście do Basi"), basia.GetComponent<SceneLayoutSubject>().Ground);
        SetApproach(greenhouse, greenhouse.position);
        SetApproach(pair, pair.position);
        SetApproach(basia, basia.GetComponent<SceneLayoutSubject>().Ground);

        foreach (var subject in W.GetComponentsInChildren<SceneLayoutSubject>())
            if (subject.contactShadow && subject.kind is SceneLayoutSubject.Kind.Character or SceneLayoutSubject.Kind.Furniture or SceneLayoutSubject.Kind.Stall or SceneLayoutSubject.Kind.Building)
                FitShadow(subject);

        var stallBox = SceneLayoutValidator.VisibleBounds(stall);
        var crate = Built("T52 Skrzynka kwiatów", GardenBuiltProp.Shape.Crate, new Vector2(.62f, .42f), new Vector2(stallBox.min.x - .36f, stallBox.min.y + .21f), "T14; makieta-v3-start: skrzynka z kwiatami po lewej straganu");
        var barrel = Built("T52 Beczka kwiatów", GardenBuiltProp.Shape.Barrel, new Vector2(.40f, .68f), new Vector2(stallBox.max.x + .26f, stallBox.min.y + .34f), "T14; makieta-v3-start: beczka z kwiatami po prawej straganu");
        FlowerBunch("T52 Kwiaty w skrzynce", crate, .50f, false);
        FlowerBunch("T52 Kwiaty na beczce", barrel, .36f, true);
        var cherry = Art("T52 Skrzynka czerwonych plonów", Cherry, stall, .40f, new Vector2(stallBox.center.x, stallBox.min.y + stallBox.size.y * .40f));
        var cherryBox = SceneLayoutValidator.VisibleBounds(cherry);
        var cherrySubject = Subject(cherry, SceneLayoutSubject.Kind.Goods, "T14; makieta-v3-start: czerwone plony na ladzie", new Vector2(cherryBox.center.x, cherryBox.min.y + .01f), cherryBox.center, false, true);
        cherrySubject.supportedBy = stall;
        Sign(stall, stallBox);
        Reach(Path("Dojście do straganu"), crate.GetComponent<SceneLayoutSubject>().Ground);
        Reach(Path("Dojście do straganu"), barrel.GetComponent<SceneLayoutSubject>().Ground);

        var camera = G.gardenCamera;
        string pose = FitFrame(camera);
        var marker = new GameObject("T52 runda 3");
        Undo.RegisterCreatedObjectUndo(marker, "T52 round 3");
        marker.transform.SetParent(Parcel, false);

        T52V3Layout.Render("Library/SelfCheck/v3r3-iter1.png");
        var beforeSave = Fails();
        T52V3Layout.SaveBaseline();
        var afterSave = Fails();
        var report = pose + "\nbefore-save " + beforeSave + "\nafter-save " + afterSave;
        File.WriteAllText("/tmp/t52-r3-apply.txt", report);
        return report;
    }

    static Vector2[] LeftPath(GardenPlotBoundary boundary, Vector2 para)
    {
        var points = new List<Vector2> { new Vector2(-2.30f, -2.45f), new Vector2(-2.55f, -3.20f), new Vector2(para.x, para.y) };
        Vector2 exit = para;
        for (int i = 1; i <= 40; i++)
        {
            var p = new Vector2(para.x, para.y - .40f * i);
            if (!boundary.Contains(p)) { exit = p; break; }
        }
        points.Add(exit);
        return points.ToArray();
    }

    static Vector2[] GreenhousePath(Transform marker)
    {
        var box = SceneLayoutValidator.SubjectBounds(marker.GetComponent<SceneLayoutSubject>());
        float y = Mathf.Max(box.min.y - .02f, 4.48f);
        return new[] { new Vector2(-2.6f, -.65f), new Vector2(-3.15f, 1.1f), new Vector2(-3.15f, y), new Vector2(box.center.x, y), (Vector2)marker.position };
    }

    static string FitFrame(Camera camera)
    {
        var found = Search(camera);
        int moves = 0;
        while (!found.HasValue && moves < 4)
        {
            MoveNeGateOutward();
            moves++;
            found = Search(camera);
        }
        if (found.HasValue)
        {
            camera.transform.position = found.Value;
            return "pose " + found.Value + " gate-moves " + moves;
        }
        return "NO POSE gate-moves " + moves + " " + LastFence;
    }

    static string LastFence = "";
    static Vector3? Search(Camera camera)
    {
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var gesture = camera.GetComponent<GardenCameraGesture>();
        float size = gesture.SizeForZoom(1, 1080f / 2340f);
        float z = camera.transform.position.z;
        var cache = FrameTargets();
        Vector3? best = null;
        float bestDistance = float.MaxValue;
        var home = new Vector2(0f, .5f);
        for (float y = .22f; y <= .88f; y += .08f)
            for (float x = -1.20f; x <= .50f; x += .08f)
            {
                var clamped = boundary.ClampCenter(new Vector3(x, y, z), size, 1080f / 2340f);
                camera.transform.position = clamped;
                if (!FrameOk(camera, cache)) continue;
                float distance = Vector2.Distance(clamped, home);
                if (distance < bestDistance) { bestDistance = distance; best = clamped; }
            }
        return best;
    }

    static List<Bounds> FrameTargets()
    {
        var list = new List<Bounds>();
        void Add(Transform t) { if (t) list.Add(SceneLayoutValidator.VisibleBounds(t)); }
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        Add(boundary.house);
        Add(W.Find("table"));
        Add(W.Find("Basia"));
        Add(W.Find("chair"));
        Add(W.Find("T52 Ławka przy stole"));
        Add(Parcel.Find("T52 v3 Stragan"));
        Add(Parcel.Find("T52 Skrzynka kwiatów"));
        Add(Parcel.Find("T52 Beczka kwiatów"));
        foreach (var bed in G.beds)
            list.Add(bed.root.GetComponentsInChildren<SpriteRenderer>().Single(s => s.sprite && s.sprite.name == "bed-frame").bounds);
        foreach (var name in new[] { "Szklarnia · Poziom 5 · 420", "Para · 40" })
            list.Add(SceneLayoutValidator.SubjectBounds(Parcel.Find("Granice odblokowań/" + name).GetComponent<SceneLayoutSubject>()));
        return list;
    }

    static bool FrameOk(Camera camera, List<Bounds> targets)
    {
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var gesture = camera.GetComponent<GardenCameraGesture>();
        foreach (float aspect in new[] { 1080f / 2340f, 390f / 844f, 540f / 960f })
        {
            float size = gesture.SizeForZoom(1, aspect);
            Vector2 center = boundary.ClampCenter(camera.transform.position, size, aspect);
            foreach (var box in targets)
            {
                var view = SceneLayoutValidator.View(box, camera, size, aspect, center);
                if (view.xMin < 0 || view.xMax > 1 || view.yMin < .10f || view.yMax > .85f) return false;
            }
            var gate = SceneLayoutValidator.View(new Bounds(boundary.gates[3].position, Vector3.zero), camera, size, aspect, center);
            if (gate.xMin < 0 || gate.xMax > 1 || gate.yMin < .10f || gate.yMax > .85f) return false;
        }
        var fence = SceneLayoutValidator.ValidateVisibleFence(W, camera);
        LastFence = fence["measured"].ToString();
        return (string)fence["status"] == "PASS";
    }

    static void MoveNeGateOutward()
    {
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var fence = Parcel.Find("Płot obwodowy");
        var panels = fence.Cast<Transform>().Where(t => t.name.StartsWith("Przęsło ") || t.name.StartsWith("Brama ")).ToArray();
        int gateIndex = Array.IndexOf(panels, boundary.gates[3]);
        if (gateIndex % 20 == 0) throw new InvalidOperationException("NE gate reached the corner");
        MakeSolid(panels[gateIndex], gateIndex % 20);
        MakeGate(panels[gateIndex - 1]);
        boundary.gates[3] = panels[gateIndex - 1];
        EditorUtility.SetDirty(boundary);
        PointPathAtGate(panels[gateIndex - 1], boundary);
    }

    static void MakeSolid(Transform section, int index)
    {
        foreach (var line in section.GetComponentsInChildren<LineRenderer>().ToArray()) UnityEngine.Object.DestroyImmediate(line.gameObject);
        var subject = section.GetComponent<SceneLayoutSubject>();
        if (subject) UnityEngine.Object.DestroyImmediate(subject);
        section.name = "Przęsło NE " + index.ToString("D2");
        Vector2 a = Post(index), z = Post(index + 1);
        int order = 5000 - Mathf.RoundToInt(section.position.y / Mathf.Sin(.72f) * 100);
        Rail(section, "Obrys belki 0.12", a + Vector2.up * .12f, z + Vector2.up * .12f, .065f, Ink, order);
        Rail(section, "Belka 0.12", a + Vector2.up * .12f, z + Vector2.up * .12f, .037f, Wood, order + 1);
        Rail(section, "Obrys belki 0.27", a + Vector2.up * .27f, z + Vector2.up * .27f, .065f, Ink, order);
        Rail(section, "Belka 0.27", a + Vector2.up * .27f, z + Vector2.up * .27f, .037f, Wood, order + 1);
    }

    static void MakeGate(Transform section)
    {
        foreach (var line in section.GetComponentsInChildren<LineRenderer>().ToArray()) UnityEngine.Object.DestroyImmediate(line.gameObject);
        section.name = "Brama NE";
        var subject = section.GetComponent<SceneLayoutSubject>() ?? section.gameObject.AddComponent<SceneLayoutSubject>();
        subject.kind = SceneLayoutSubject.Kind.Fence;
        subject.planSource = "MAPA-v3: brama NE";
        subject.interactive = true;
        subject.requiredInStartFrame = false;
        subject.groundLocal = section.InverseTransformPoint(section.position);
        subject.approachLocal = subject.groundLocal;
        EditorUtility.SetDirty(subject);
    }

    static void PointPathAtGate(Transform gate, GardenPlotBoundary boundary)
    {
        var line = Path("NE Okolica");
        Vector2 g = gate.position, outside = g + ((Vector2)g - boundary.center).normalized;
        for (int i = 1; i <= 12; i++)
        {
            var p = g + ((Vector2)g - boundary.center).normalized * (.4f * i);
            if (!boundary.Contains(p)) { outside = p; break; }
        }
        int n = line.positionCount;
        line.SetPosition(n - 2, new Vector3(g.x, g.y, .1f));
        line.SetPosition(n - 1, new Vector3(outside.x, outside.y, .1f));
    }

    static Vector2 Post(int index)
    {
        var line = Parcel.Find("Płot obwodowy").GetComponentsInChildren<LineRenderer>().First(l => l.name == "Słupek NE " + index);
        return line.GetPosition(0);
    }

    static void Rail(Transform section, string name, Vector2 a, Vector2 b, float width, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(section, false);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.alignment = LineAlignment.TransformZ;
        line.sharedMaterial = Material;
        line.positionCount = 2;
        line.SetPositions(new[] { new Vector3(a.x, a.y, .1f), new Vector3(b.x, b.y, .1f) });
        line.widthMultiplier = width;
        line.numCapVertices = 6;
        line.numCornerVertices = 6;
        line.startColor = line.endColor = color;
        line.sortingOrder = order;
    }

    static Transform Built(string name, GardenBuiltProp.Shape shape, Vector2 worldSize, Vector2 center, string source)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "T52 round 3");
        go.transform.SetParent(Parcel, false);
        go.transform.position = center;
        var prop = go.AddComponent<GardenBuiltProp>();
        var scale = go.transform.lossyScale;
        prop.shape = shape;
        prop.size = new Vector2(worldSize.x / scale.x, worldSize.y / scale.y);
        prop.wood = new Color(.78f, .55f, .32f, 1f);
        prop.edge = new Color(.42f, .26f, .15f, 1f);
        prop.sharedMaterial = Material;
        prop.Rebuild();
        GroundNew(go.transform, SceneLayoutSubject.Kind.Furniture, source);
        return go.transform;
    }

    static void FlowerBunch(string name, Transform support, float width, bool onTop)
    {
        var art = Art(name, Flower, Parcel, width, support.position);
        var box = support.GetComponent<Renderer>().bounds;
        var bunch = SceneLayoutValidator.VisibleBounds(art);
        float target = onTop ? box.max.y - .12f : box.min.y + .04f;
        art.position += new Vector3(box.center.x - bunch.center.x, target - bunch.min.y, 0);
        bunch = SceneLayoutValidator.VisibleBounds(art);
        var subject = Subject(art, SceneLayoutSubject.Kind.Goods, "T14; makieta-v3-start: kwiaty przy straganie, oryginał a2-04-flowering", new Vector2(bunch.center.x, bunch.min.y + .01f), bunch.center, false, true);
        subject.supportedBy = support;
        art.GetComponent<SpriteRenderer>().sortingOrder = support.GetComponent<SortingGroup>().sortingOrder + 6;
    }

    static void Sign(Transform stall, Bounds stallBox)
    {
        var go = new GameObject("T52 Szyld straganu", typeof(RectTransform), typeof(Canvas), typeof(RoundedGardenPanel));
        Undo.RegisterCreatedObjectUndo(go, "T52 round 3");
        go.transform.SetParent(Parcel, false);
        float world = .006f;
        go.transform.localScale = Vector3.one * (world / Parcel.lossyScale.x);
        float width = .78f, height = .30f;
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width / world, height / world);
        go.transform.position = new Vector3(stallBox.center.x, stallBox.max.y + height * .42f, 0);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = stall.GetComponent<SortingGroup>().sortingOrder + 8;
        var panel = go.GetComponent<RoundedGardenPanel>();
        panel.color = new Color(.93f, .74f, .46f, 1f);
        panel.radius = height / world * .48f;
        panel.border = 3.2f;
        panel.raycastTarget = false;
    }

    static void GroundNew(Transform t, SceneLayoutSubject.Kind kind, string source)
    {
        var box = SceneLayoutValidator.VisibleBounds(t);
        Vector2 foot = new Vector2(box.center.x, box.min.y + .01f);
        var subject = Subject(t, kind, source, foot, foot, false, true);
        var depth = t.GetComponent<CozyWorldDepth>() ?? t.gameObject.AddComponent<CozyWorldDepth>();
        depth.footOffset = foot.y - t.position.y;
        depth.Refresh();
        var shadowObject = new GameObject("Kontakt · " + t.name);
        Undo.RegisterCreatedObjectUndo(shadowObject, "T52 round 3");
        shadowObject.transform.SetParent(Parcel, false);
        var shadow = shadowObject.AddComponent<GardenContactShadow>();
        shadow.groundTarget = t;
        shadow.offset = foot - (Vector2)t.position;
        shadow.sharedMaterial = Material;
        shadow.sortingOrder = -3990;
        shadow.tint = new Color(.22f, .16f, .10f, .26f);
        subject.contactShadow = shadow;
        Subject(shadow.transform, SceneLayoutSubject.Kind.Ground, source, foot, foot);
        FitShadow(subject);
    }

    static void FitShadow(SceneLayoutSubject subject)
    {
        var art = SceneLayoutValidator.VisibleBounds(subject.transform);
        var shadow = subject.contactShadow;
        var scale = shadow.transform.lossyScale;
        float worldW = art.size.x * 1.02f;
        float worldH = Mathf.Clamp(art.size.x * .16f, .22f, .36f);
        shadow.size = new Vector2(worldW / Mathf.Max(.0001f, scale.x), worldH / Mathf.Max(.0001f, scale.y));
        shadow.tint = new Color(.22f, .16f, .10f, .26f);
        shadow.Rebuild();
        EditorUtility.SetDirty(shadow);
    }

    static void Retarget(Transform t)
    {
        var box = SceneLayoutValidator.VisibleBounds(t);
        Vector2 foot = new Vector2(box.center.x, box.min.y + .015f);
        var subject = t.GetComponent<SceneLayoutSubject>();
        subject.groundLocal = t.InverseTransformPoint(foot);
        subject.approachLocal = subject.groundLocal;
        var depth = t.GetComponent<CozyWorldDepth>();
        if (depth) { depth.footOffset = foot.y - t.position.y; depth.Refresh(); }
        if (subject.contactShadow)
        {
            subject.contactShadow.offset = foot - (Vector2)t.position;
            subject.contactShadow.Rebuild();
        }
        EditorUtility.SetDirty(subject);
    }

    static void SetApproach(Transform t, Vector2 world)
    {
        var subject = t.GetComponent<SceneLayoutSubject>();
        subject.approachLocal = t.InverseTransformPoint(world);
        EditorUtility.SetDirty(subject);
    }

    static SceneLayoutSubject Subject(Transform t, SceneLayoutSubject.Kind kind, string source, Vector2 ground, Vector2 approach, bool interactive = false, bool inFrame = false)
    {
        var subject = t.GetComponent<SceneLayoutSubject>() ?? t.gameObject.AddComponent<SceneLayoutSubject>();
        subject.kind = kind;
        subject.planSource = source;
        subject.groundLocal = t.InverseTransformPoint(ground);
        subject.approachLocal = t.InverseTransformPoint(approach);
        subject.interactive = interactive;
        subject.requiredInStartFrame = inFrame;
        EditorUtility.SetDirty(subject);
        return subject;
    }

    static Transform Art(string name, string path, Transform parent, float width, Vector2 center)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "T52 round 3");
        go.transform.SetParent(parent, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        renderer.sortingOrder = 2;
        go.transform.localScale *= width / renderer.bounds.size.x;
        var box = SceneAutoFixer.BoundsOf(go.transform);
        go.transform.position += (Vector3)(center - (Vector2)box.center);
        return go.transform;
    }

    static void Archive(Transform t)
    {
        Undo.SetTransformParent(t, W.Find("_Odlozone"), "T52 archive");
        t.gameObject.SetActive(false);
    }

    static LineRenderer Path(string name) => Parcel.Find("Ścieżki do czterech bram/" + name).GetComponent<LineRenderer>();

    static void SetPath(string name, params Vector2[] points)
    {
        var line = Path(name);
        line.positionCount = points.Length;
        line.SetPositions(points.Select(p => new Vector3(p.x, p.y, .1f)).ToArray());
    }

    static void Reach(LineRenderer line, Vector2 point)
    {
        if (SceneLayoutValidator.PathDistance(point, new[] { line }) <= .22f) return;
        int best = 1;
        float bestDistance = float.MaxValue;
        for (int i = 1; i < line.positionCount; i++)
        {
            float distance = SceneLayoutValidator.PointSegment(point, line.GetPosition(i - 1), line.GetPosition(i));
            if (distance < bestDistance) { bestDistance = distance; best = i; }
        }
        var points = new Vector3[line.positionCount + 1];
        for (int i = 0; i < best; i++) points[i] = line.GetPosition(i);
        points[best] = new Vector3(point.x, point.y, .1f);
        for (int i = best; i < line.positionCount; i++) points[i + 1] = line.GetPosition(i);
        line.positionCount = points.Length;
        line.SetPositions(points);
    }

    static string Fails()
    {
        var report = T52LayoutValidator.Validate();
        var fails = report["checks"].Where(c => (string)c["status"] == "FAIL" && (string)c["name"] != "Saved authored scene").Select(c => (string)c["name"] + " " + c["measured"]).ToArray();
        return fails.Length == 0 ? "PASS" : string.Join("\n", fails);
    }

    public static string Correct()
    {
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var stall = Parcel.Find("T52 v3 Stragan");
        var stallBox = SceneLayoutValidator.VisibleBounds(stall);
        var crate = Parcel.Find("T52 Skrzynka kwiatów");
        var crateFlowers = Parcel.Find("T52 Kwiaty w skrzynce");
        var crateBox = SceneLayoutValidator.VisibleBounds(crate);
        float crateCenterX = stallBox.min.x + .16f;
        var crateShift = new Vector3(crateCenterX - crateBox.center.x, stallBox.min.y - .04f - crateBox.min.y, 0);
        crate.position += crateShift;
        crateFlowers.position += crateShift;
        Retarget(crate);
        FitShadow(crate.GetComponent<SceneLayoutSubject>());
        SeatGoods(crateFlowers, crate, false);

        var barrel = Parcel.Find("T52 Beczka kwiatów");
        var barrelFlowers = Parcel.Find("T52 Kwiaty na beczce");
        var prop = barrel.GetComponent<GardenBuiltProp>();
        var scale = barrel.lossyScale;
        prop.size = new Vector2(.52f / scale.x, .56f / scale.y);
        prop.Rebuild();
        var barrelBox = SceneLayoutValidator.VisibleBounds(barrel);
        barrel.position += new Vector3(stallBox.max.x + .34f - barrelBox.center.x, stallBox.min.y - barrelBox.min.y, 0);
        prop.Rebuild();
        Retarget(barrel);
        FitShadow(barrel.GetComponent<SceneLayoutSubject>());
        var flower = barrelFlowers.GetComponent<SpriteRenderer>();
        flower.transform.localScale *= .52f / flower.bounds.size.x;
        SeatGoods(barrelFlowers, barrel, true);

        var cherryTransform = stall.Find("T52 Skrzynka czerwonych plonów");
        var cherry = cherryTransform.GetComponent<SpriteRenderer>();
        var cherryBefore = SceneLayoutValidator.VisibleBounds(cherryTransform);
        cherry.sortingOrder = 20;
        cherry.transform.localScale *= .48f / Mathf.Max(.01f, cherry.bounds.size.x);
        var cherryAfter = SceneLayoutValidator.VisibleBounds(cherryTransform);
        cherryTransform.position += (Vector3)((Vector2)cherryBefore.center - (Vector2)cherryAfter.center);
        var cherryNow = SceneLayoutValidator.VisibleBounds(cherryTransform);
        var cherrySubject = cherryTransform.GetComponent<SceneLayoutSubject>();
        cherrySubject.groundLocal = cherryTransform.InverseTransformPoint(new Vector2(cherryNow.center.x, cherryNow.min.y + .01f));
        EditorUtility.SetDirty(cherrySubject);

        var sign = Parcel.Find("T52 Szyld straganu");
        float signHeight = sign.GetComponent<RectTransform>().sizeDelta.y * sign.lossyScale.y;
        sign.position = new Vector3(stallBox.center.x, stallBox.max.y - .06f + signHeight * .5f, 0);

        var tableBox = SceneLayoutValidator.VisibleBounds(W.Find("table"));
        var basia = W.Find("Basia");
        var basiaBox = SceneLayoutValidator.VisibleBounds(basia);
        float half = basiaBox.size.x * .5f;
        float centerX = tableBox.max.x + .05f + half;
        basia.position += new Vector3(centerX - basiaBox.center.x, 0, 0);
        Retarget(basia);
        FitShadow(basia.GetComponent<SceneLayoutSubject>());
        Reach(Path("Dojście do Basi"), basia.GetComponent<SceneLayoutSubject>().Ground);
        Reach(Path("Dojście do straganu"), crate.GetComponent<SceneLayoutSubject>().Ground);
        Reach(Path("Dojście do straganu"), barrel.GetComponent<SceneLayoutSubject>().Ground);

        var marker = Parcel.Find("Granice odblokowań/Szklarnia · Poziom 5 · 420");
        var markerBox = SceneLayoutValidator.SubjectBounds(marker.GetComponent<SceneLayoutSubject>());
        float pathY = Mathf.Max(4.50f, markerBox.min.y - .03f);
        SetPath("Szklarnia", new Vector2(-2.6f, -.65f), new Vector2(-3.15f, 1.1f), new Vector2(-3.10f, 2.50f), new Vector2(-3.15f, pathY), new Vector2(markerBox.center.x, pathY), marker.position);

        Vector3 chosen = G.gardenCamera.transform.position;
        int chosenGate = GateLocal();
        string chosenWhy = "none";
        int bestScore = int.MaxValue;
        foreach (int target in new[] { 11, 12, 10 })
        {
            MoveGateTo(target);
            var cache = FrameTargets();
            var (pose, score, why) = BestPose(G.gardenCamera, cache);
            if (score < bestScore)
            {
                bestScore = score;
                chosen = pose;
                chosenGate = target;
                chosenWhy = why;
            }
            if (score == 0) break;
        }
        MoveGateTo(chosenGate);
        G.gardenCamera.transform.position = chosen;
        T52V3Layout.Render("Library/SelfCheck/v3r3-iter2.png");
        T52V3Layout.SaveBaseline();
        var report = "gate " + chosenGate + " cam " + chosen + " score " + bestScore + " " + chosenWhy + "\n" + Fails();
        File.WriteAllText("/tmp/t52-r3-correct.txt", report);
        return report;
    }

    static void SeatGoods(Transform art, Transform support, bool onTop)
    {
        var box = support.GetComponent<Renderer>().bounds;
        var bunch = SceneLayoutValidator.VisibleBounds(art);
        float target = onTop ? box.max.y - .08f : box.center.y;
        art.position += new Vector3(box.center.x - bunch.center.x, target - bunch.min.y, 0);
        bunch = SceneLayoutValidator.VisibleBounds(art);
        var subject = art.GetComponent<SceneLayoutSubject>();
        Vector2 foot = new Vector2(bunch.center.x, bunch.min.y + .01f);
        subject.groundLocal = art.InverseTransformPoint(foot);
        subject.approachLocal = subject.groundLocal;
        subject.supportedBy = support;
        art.GetComponent<SpriteRenderer>().sortingOrder = support.GetComponent<SortingGroup>().sortingOrder + 8;
        EditorUtility.SetDirty(subject);
    }

    static int GateLocal()
    {
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var panels = Parcel.Find("Płot obwodowy").Cast<Transform>().Where(t => t.name.StartsWith("Przęsło ") || t.name.StartsWith("Brama ")).ToArray();
        return Array.IndexOf(panels, boundary.gates[3]) % 20;
    }

    static void MoveInward()
    {
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var panels = Parcel.Find("Płot obwodowy").Cast<Transform>().Where(t => t.name.StartsWith("Przęsło ") || t.name.StartsWith("Brama ")).ToArray();
        int gateIndex = Array.IndexOf(panels, boundary.gates[3]);
        if (gateIndex % 20 == 19) throw new InvalidOperationException("NE gate reached the house corner");
        MakeSolid(panels[gateIndex], gateIndex % 20);
        MakeGate(panels[gateIndex + 1]);
        boundary.gates[3] = panels[gateIndex + 1];
        EditorUtility.SetDirty(boundary);
        PointPathAtGate(panels[gateIndex + 1], boundary);
    }

    static void MoveGateTo(int local)
    {
        int guard = 0;
        while (GateLocal() < local && guard++ < 8) MoveInward();
        while (GateLocal() > local && guard++ < 16) MoveNeGateOutward();
    }

    static (Vector3 pose, int score, string why) BestPose(Camera camera, List<Bounds> cache)
    {
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var gesture = camera.GetComponent<GardenCameraGesture>();
        float size = gesture.SizeForZoom(1, 1080f / 2340f);
        float z = camera.transform.position.z;
        Vector3 best = camera.transform.position;
        int bestScore = int.MaxValue;
        string bestWhy = "";
        float bestDistance = float.MaxValue;
        for (float y = .28f; y <= .78f; y += .06f)
            for (float x = -.90f; x <= .30f; x += .06f)
            {
                var clamped = boundary.ClampCenter(new Vector3(x, y, z), size, 1080f / 2340f);
                camera.transform.position = clamped;
                var (score, why) = FrameScore(camera, cache);
                float distance = Vector2.Distance(new Vector2(clamped.x, clamped.y), new Vector2(0f, .5f));
                if (score < bestScore || score == bestScore && distance < bestDistance)
                {
                    bestScore = score;
                    best = clamped;
                    bestWhy = why;
                    bestDistance = distance;
                }
            }
        return (best, bestScore, bestWhy);
    }

    static (int score, string why) FrameScore(Camera camera, List<Bounds> targets)
    {
        var boundary = Parcel.GetComponent<GardenPlotBoundary>();
        var gesture = camera.GetComponent<GardenCameraGesture>();
        var misses = new List<string>();
        foreach (float aspect in new[] { 1080f / 2340f, 390f / 844f, 540f / 960f })
        {
            float size = gesture.SizeForZoom(1, aspect);
            Vector2 center = boundary.ClampCenter(camera.transform.position, size, aspect);
            for (int i = 0; i < targets.Count; i++)
            {
                var view = SceneLayoutValidator.View(targets[i], camera, size, aspect, center);
                if (view.xMin < 0 || view.xMax > 1 || view.yMin < .10f || view.yMax > .85f) misses.Add(aspect.ToString("F2") + ":" + i);
            }
            var gate = SceneLayoutValidator.View(new Bounds(boundary.gates[3].position, Vector3.zero), camera, size, aspect, center);
            if (gate.xMin < 0 || gate.xMax > 1 || gate.yMin < .10f || gate.yMax > .85f) misses.Add(aspect.ToString("F2") + ":gate");
        }
        var fence = SceneLayoutValidator.ValidateVisibleFence(W, camera);
        if ((string)fence["status"] != "PASS") misses.Add("fence");
        return (misses.Count, misses.Count == 0 ? "clear" : string.Join(",", misses.Take(8)) + " " + fence["measured"]);
    }

    // One shot after Correct(). Do not call Apply or Correct again.
    public static string Settle()
    {
        if (Parcel.Find("T52 runda 3 osiadło")) throw new InvalidOperationException("Settle already applied");
        var stall = Parcel.Find("T52 v3 Stragan");
        var stallBox = SceneLayoutValidator.VisibleBounds(stall);
        var sign = Parcel.Find("T52 Szyld straganu");
        float signH = .28f;
        float signW = .76f;
        float world = sign.lossyScale.x;
        var rect = sign.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(signW / world, signH / world);
        sign.position = new Vector3(stallBox.center.x, stallBox.max.y - .05f, sign.position.z);
        var panel = sign.GetComponent<RoundedGardenPanel>();
        panel.color = new Color(.80f, .56f, .34f, 1f);
        panel.radius = 7f;
        panel.border = 3.5f;
        var canvas = sign.GetComponent<Canvas>();
        var stallGroup = stall.GetComponent<UnityEngine.Rendering.SortingGroup>();
        canvas.sortingOrder = (stallGroup ? stallGroup.sortingOrder : 0) + 40;
        EditorUtility.SetDirty(panel);

        Tuck(Parcel.Find("T52 Kwiaty w skrzynce"), Parcel.Find("T52 Skrzynka kwiatów"));
        var barrel = Parcel.Find("T52 Beczka kwiatów");
        var prop = barrel.GetComponent<GardenBuiltProp>();
        var scale = barrel.lossyScale;
        prop.size = new Vector2(.50f / scale.x, .64f / scale.y);
        prop.sortingOrder = 8;
        prop.Rebuild();
        Retarget(barrel);
        FitShadow(barrel.GetComponent<SceneLayoutSubject>());
        Tuck(Parcel.Find("T52 Kwiaty na beczce"), barrel);
        var crate = Parcel.Find("T52 Skrzynka kwiatów");
        var crateProp = crate.GetComponent<GardenBuiltProp>();
        crateProp.sortingOrder = 8;
        crateProp.Rebuild();

        foreach (var subject in W.GetComponentsInChildren<SceneLayoutSubject>(false))
        {
            var shadow = subject.contactShadow;
            if (!shadow) continue;
            shadow.tint = new Color(.22f, .16f, .10f, .26f);
            shadow.Rebuild();
            EditorUtility.SetDirty(shadow);
        }

        var marker = Parcel.Find("Granice odblokowań/Szklarnia · Poziom 5 · 420");
        marker.position += new Vector3(.17f, -.25f, 0);
        var markerBox = SceneLayoutValidator.SubjectBounds(marker.GetComponent<SceneLayoutSubject>());
        float pathY = Mathf.Max(4.35f, markerBox.min.y - .04f);
        SetPath("Szklarnia", new Vector2(-2.6f, -.65f), new Vector2(-3.15f, 1.1f), new Vector2(-3.10f, 2.50f), new Vector2(-3.15f, pathY), new Vector2(markerBox.center.x, pathY), marker.position);
        SetApproach(marker, marker.position);

        var done = new GameObject("T52 runda 3 osiadło");
        Undo.RegisterCreatedObjectUndo(done, "T52 settle");
        done.transform.SetParent(Parcel, false);
        T52V3Layout.Render("Library/SelfCheck/v3r3-iter3.png");
        T52V3Layout.SaveBaseline();
        var report = "marker " + marker.position + " box " + markerBox + "\n" + Fails();
        File.WriteAllText("/tmp/t52-r3-settle.txt", report);
        return report;
    }

    static void Tuck(Transform art, Transform support)
    {
        var prop = support.GetComponent<GardenBuiltProp>();
        if (prop) { prop.sortingOrder = 8; prop.Rebuild(); }
        var box = SceneLayoutValidator.VisibleBounds(support);
        var bunch = SceneLayoutValidator.VisibleBounds(art);
        float top = box.max.y + bunch.size.y * .38f;
        art.position += new Vector3(box.center.x - bunch.center.x, top - bunch.max.y, 0);
        var sprite = art.GetComponent<SpriteRenderer>();
        sprite.sortingOrder = support.GetComponent<Renderer>().sortingOrder - 1;
        var subject = art.GetComponent<SceneLayoutSubject>();
        Vector2 foot = box.center;
        subject.groundLocal = art.InverseTransformPoint(foot);
        subject.approachLocal = subject.groundLocal;
        subject.supportedBy = support;
        EditorUtility.SetDirty(subject);
        Reach(Path("Dojście do straganu"), support.GetComponent<SceneLayoutSubject>().Ground);
    }

    // Last visual pass: seat the sign on the awning and put the flowers in the props.
    public static string Dress()
    {
        if (Parcel.Find("T52 runda 3 ubrane")) throw new InvalidOperationException("Dress already applied");
        var stall = Parcel.Find("T52 v3 Stragan");
        var sign = Parcel.Find("T52 Szyld straganu");
        sign.position += new Vector3(0f, -.10f, 0f);
        Plant(Parcel.Find("T52 Kwiaty w skrzynce"), Parcel.Find("T52 Skrzynka kwiatów"), 0f);
        Plant(Parcel.Find("T52 Kwiaty na beczce"), Parcel.Find("T52 Beczka kwiatów"), -.16f);
        var done = new GameObject("T52 runda 3 ubrane");
        Undo.RegisterCreatedObjectUndo(done, "T52 dress");
        done.transform.SetParent(Parcel, false);
        T52V3Layout.Render("Library/SelfCheck/v3r3-iter4.png");
        T52V3Layout.SaveBaseline();
        var report = Fails();
        File.WriteAllText("/tmp/t52-r3-dress.txt", report);
        return report;
    }

    static void Plant(Transform art, Transform support, float sink)
    {
        var box = SceneLayoutValidator.VisibleBounds(support);
        var bunch = SceneLayoutValidator.VisibleBounds(art);
        float bottom = box.max.y + sink;
        art.position += new Vector3(box.center.x - bunch.center.x, bottom - bunch.min.y, 0);
        art.GetComponent<SpriteRenderer>().sortingOrder = support.GetComponent<Renderer>().sortingOrder + 4;
        var subject = art.GetComponent<SceneLayoutSubject>();
        Vector2 foot = box.center;
        subject.groundLocal = art.InverseTransformPoint(foot);
        subject.approachLocal = subject.groundLocal;
        subject.supportedBy = support;
        EditorUtility.SetDirty(subject);
    }
}
