using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ember.SceneBuild
{
    // Adapter W0 (#38). Nigdy nie otwiera ani nie zapisuje sceny produkcyjnej.
    // Pozostałe PR-y są opcjonalnymi zależnościami kompilacji, wymaganymi w wykonaniu.
    public static class AutoFixBatch
    {
        static readonly JArray Findings = new JArray();
        static ScenePlan plan;
        static Grid grid;
        static string output;

        public static void Run()
        {
            int code = 2;
            try
            {
                if (!Application.isBatchMode || Environment.GetEnvironmentVariable("AF_UNITY_LOCKED") != "1")
                    throw new InvalidOperationException("Wymagany wrapper AutoFixLoop z blokadą flock");
                var args = Environment.GetCommandLineArgs();
                string Arg(string key)
                {
                    int i = Array.IndexOf(args, key);
                    if (i < 0 || i + 1 >= args.Length) throw new ArgumentException("Brak argumentu batch");
                    return args[i + 1];
                }
                var request = JObject.Parse(File.ReadAllText(Arg("-autoFixConfig")));
                if ((bool?)request["testBuildApproved"] != true || (bool?)request["calibrated"] != true)
                    throw new ArgumentException("Brak zgody na budowę testową lub kalibracji");
                output = Path.GetFullPath((string)request["outputDir"]);
                Directory.CreateDirectory(output);
                Findings.Clear();
                foreach (var name in new[] { "ShadowContact.ShadowContactBatch", "DepthRule.DepthAudit", "ZoomSheet.ZoomSheetBatch" })
                    Tool(name);
                var calibration = request["grid"];
                if ((bool?)calibration?["calibrated"] != true)
                    throw new ArgumentException("Wymagana jawna kalibracja siatki podglądu");
                var views = (JArray)request["views"];
                if (views == null || views.Count != 2 ||
                    !views.Select(v => (string)v["name"]).OrderBy(n => n).SequenceEqual(new[] { "overview", "start" }))
                    throw new ArgumentException("Wymagane kadry start i overview (całość)");
                plan = ScenePlan.Parse(File.ReadAllText((string)request["plan"]));
                // Zgoda dotyczy WYŁĄCZNIE niezapisywanej sceny testowej. JSON pozostaje nietknięty.
                plan.ApplyAllowed = true;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var settings = ScriptableObject.CreateInstance<PlanGridSettings>();
                settings.tileWidth = (float)calibration["tileWidth"];
                settings.tileHeight = (float)calibration["tileHeight"];
                settings.origin = new Vector2((float?)calibration["originX"] ?? 0, (float?)calibration["originY"] ?? 0);
                settings.calibrated = true;
                grid = settings.ToGrid();
                bool buildError = false;
                void OnLog(string message, string stack, LogType type)
                { if (type == LogType.Error || type == LogType.Exception) buildError = true; }
                GameObject built;
                Application.logMessageReceived += OnLog;
                try { built = PlanSceneBuilder.Build(plan, settings); }
                finally { Application.logMessageReceived -= OnLog; UnityEngine.Object.DestroyImmediate(settings); }
                if (buildError) throw new InvalidOperationException("Builder zgłosił błąd; brak wiarygodnego renderu");
                var frames = new JArray();
                foreach (var view in views)
                    frames.Add(RenderView(built, view));
                Depth();
                var checks = new JArray();
                foreach (var frame in new[] { "start", "overview" })
                {
                    AddChecks(checks, "ShadowContact", frame, frame + "-shadow/0/obiekt.shadowcheck.json");
                    AddChecks(checks, "ZoomSheet", frame, frame + "-zoom/" + frame + ".zoomsheet.json");
                }
                AddChecks(checks, "DepthRule", null, "depth/depth-audit.json");
                File.WriteAllText(Path.Combine(output, "batch-result.json"), new JObject {
                    ["schema"] = 1, ["frames"] = frames, ["checks"] = checks
                }.ToString());
                code = 0; // FAIL-e metryk są w visual.json, kod 2 oznacza błąd wykonania.
            }
            catch
            {
                // Bez zrzutu obcych wyjątków lub konfiguracji kont do logu.
                Debug.LogError("AUTOFIX: nie udało się wykonać kompletu kontroli. Sprawdź zależności i settings.");
            }
            EditorApplication.Exit(code);
        }

        static void AddChecks(JArray checks, string tool, string frame, string report)
        {
            var findings = Findings.Where(f => (string)f["zrodlo"] == tool && (string)f["kadr"] == frame).ToArray();
            if (findings.Length == 0)
                checks.Add(new JObject { ["tool"] = tool, ["status"] = "PASS", ["frame"] = frame, ["report"] = report });
            foreach (var f in findings)
                checks.Add(new JObject { ["tool"] = tool, ["status"] = f["poziom"], ["report"] = f["report"] ?? report,
                    ["rule"] = f["regula"], ["message"] = f["opis"], ["object"] = f["obiekt"],
                    ["tile"] = f["kafel"], ["pixel"] = f["piksel"], ["frame"] = f["kadr"], ["location"] = f["lokalizacja"] });
        }

        static JObject RenderView(GameObject built, JToken view)
        {
            string frame = (string)view["name"];
            int width = (int)view["width"], height = (int)view["height"];
            float size = (float)view["orthographicSize"];
            if (width < 4 || height < 4 || width > 4096 || height > 4096 || !Finite(size) || size <= 0)
                throw new ArgumentException("Nieprawidłowe wymiary kadru");
            float x = (float)view["center"][0], y = (float)view["center"][1];
            if (!Finite(x) || !Finite(y)) throw new ArgumentException("Nieprawidłowa kamera");
            var cameraObject = new GameObject("AutoFix Camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.aspect = (float)width / height;
            camera.transform.position = new Vector3(x, y, -100);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(172 / 255f, 210 / 255f, 118 / 255f, 1);
            string shotPath = Path.Combine(output, frame + ".png");
            Texture2D shot = null, mockup = null;
            try
            {
                shot = Capture(camera, width, height);
                File.WriteAllBytes(shotPath, shot.EncodeToPNG());
                string mockupPath = (string)view["mockup"];
                if (string.IsNullOrEmpty(mockupPath) || !File.Exists(mockupPath))
                    throw new ArgumentException("Brak wzorca dla kadru");
                mockup = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!mockup.LoadImage(File.ReadAllBytes(mockupPath))) throw new ArgumentException("Błędny PNG wzorca");
                float px = height / (2 * size);
                Vector2 Pixel(Point p) => new Vector2(((float)p.X - x) * px + width / 2f, ((float)p.Y - y) * px + height / 2f);
                var origin = Pixel(grid.World(new Point(0, 0)));
                var mapping = new PixelMapping { origin = origin,
                    axisX = Pixel(grid.World(new Point(1, 0))) - origin,
                    axisY = Pixel(grid.World(new Point(0, 1))) - origin };
                var options = new RenderOptions { background = camera.backgroundColor };
                var regions = new JArray();
                foreach (var obj in plan.Objects.Where(o => o.Draw))
                {
                    var root = Child(built, obj.Id);
                    var bounds = BoundsOf(root.GetComponentsInChildren<Renderer>());
                    var min = Pixel(new Point(bounds.min.x, bounds.min.y));
                    var max = Pixel(new Point(bounds.max.x, bounds.max.y));
                    options.bounds[obj.Id] = new Rect(min, max - min);
                    int left = Mathf.FloorToInt(min.x), top = Mathf.FloorToInt(height - max.y);
                    int right = Mathf.CeilToInt(max.x), bottom = Mathf.CeilToInt(height - min.y);
                    if (left < 0 || top < 0 || right > width || bottom > height)
                        Add("ZoomSheet", "poza-kadrem", "Obiekt nie mieści się w kadrze.", obj.Id, frame, obj.Feet,
                            new Vector2((left + right) / 2f, (top + bottom) / 2f), "środek obwiedni obiektu");
                    left = Mathf.Clamp(left, 0, width); right = Mathf.Clamp(right, 0, width);
                    top = Mathf.Clamp(top, 0, height); bottom = Mathf.Clamp(bottom, 0, height);
                    if (right > left && bottom > top)
                        regions.Add(new JObject { ["id"] = obj.Id, ["x"] = left, ["y"] = top, ["w"] = right - left, ["h"] = bottom - top });
                }
                var report = RenderCheck.Write(shot, plan, mapping, options, mockup, Path.Combine(output, frame + "-rendercheck"));
                foreach (var f in report.findings.Where(f => !f.pass))
                {
                    var obj = plan.Objects.FirstOrDefault(o => o.Id == f.id);
                    Point? tile = obj?.Feet;
                    Vector2? pixel = tile.HasValue ? (Vector2?)mapping.Pixel(tile.Value) : null;
                    string location = "kotwica obiektu; nie dokładny piksel usterki";
                    if (pixel.HasValue) pixel = new Vector2(pixel.Value.x, height - 1 - pixel.Value.y);
                    if (f.rule == "image-difference" && int.TryParse(f.id, out int cell))
                    {
                        pixel = new Vector2((cell % options.diffColumns + .5f) * width / options.diffColumns,
                            height - 1 - (cell / options.diffColumns + .5f) * height / options.diffRows);
                        tile = Inverse(mapping, new Vector2(pixel.Value.x, height - 1 - pixel.Value.y));
                        location = "środek komórki różnicy obrazu";
                    }
                    if (f.rule == "path")
                    {
                        var segment = plan.Paths.FirstOrDefault(s => s.Id == f.id);
                        if (segment != null)
                        {
                            tile = Point.Lerp(segment.A, segment.B, .5);
                            var p = mapping.Pixel(tile.Value);
                            pixel = new Vector2(p.x, height - 1 - p.y);
                            location = "środek badanego odcinka ścieżki";
                        }
                    }
                    Add("RenderCheck", f.rule, RenderDescription(f.rule), f.id, frame, tile, pixel, location);
                }
                // Rozszerzenie surowego raportu o rzeczywiste mapowanie i lokalizację.
                var raw = JObject.Parse(JsonUtility.ToJson(report));
                foreach (var entry in raw["findings"].Where(e => !(bool)e["pass"]))
                {
                    var located = Findings.First(f => (string)f["zrodlo"] == "RenderCheck" &&
                        (string)f["kadr"] == frame && (string)f["regula"] == (string)entry["rule"] && (string)f["obiekt"] == (string)entry["id"]);
                    entry["tile"] = located["kafel"]; entry["pixel"] = located["piksel"];
                    entry["location"] = located["lokalizacja"]; entry["message"] = located["opis"];
                }
                File.WriteAllText(Path.Combine(output, frame + "-rendercheck.json"), raw.ToString());
                Shadows(built, camera, width, height, frame, mapping);
                Zoom(shotPath, frame, regions);
                return new JObject { ["id"] = frame, ["image"] = frame + ".png",
                    ["renderCheck"] = frame + "-rendercheck.json", ["width"] = width, ["height"] = height,
                    ["mapping"] = new JObject { ["origin"] = new JArray(origin.x, origin.y),
                        ["axisX"] = new JArray(mapping.axisX.x, mapping.axisX.y), ["axisY"] = new JArray(mapping.axisY.x, mapping.axisY.y) } };
            }
            finally
            {
                if (shot) UnityEngine.Object.DestroyImmediate(shot);
                if (mockup) UnityEngine.Object.DestroyImmediate(mockup);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        static void Shadows(GameObject built, Camera camera, int width, int height, string frame, PixelMapping map)
        {
            var renderers = built.GetComponentsInChildren<Renderer>();
            var states = renderers.Select(r => r.enabled).ToArray();
            Color background = camera.backgroundColor;
            try
            {
                camera.backgroundColor = Color.clear;
                int index = 0;
                foreach (var obj in plan.Objects.Where(o => o.Draw))
                {
                    string dir = Path.Combine(output, frame + "-shadow", (index++).ToString());
                    Directory.CreateDirectory(dir);
                    var objectRenderers = Child(built, obj.Id).GetComponentsInChildren<Renderer>();
                    var shadowRenderers = Child(built, obj.Id + " ContactShadow").GetComponentsInChildren<Renderer>();
                    string sprite = Path.Combine(dir, "obiekt.png"), shadow = Path.Combine(dir, "cien.png");
                    foreach (var group in new[] { objectRenderers, shadowRenderers })
                    {
                        foreach (var r in renderers) r.enabled = false;
                        foreach (var r in group) r.enabled = true;
                        var image = Capture(camera, width, height);
                        try { File.WriteAllBytes(group == objectRenderers ? sprite : shadow, image.EncodeToPNG()); }
                        finally { UnityEngine.Object.DestroyImmediate(image); }
                    }
                    var pairType = Tool("ShadowContact.ShadowContactPair");
                    var pairs = Array.CreateInstance(pairType, 1);
                    // Numer katalogu/pliku zamiast nieufnego identyfikatora z planu.
                    pairs.SetValue(Activator.CreateInstance(pairType, "obiekt", sprite, shadow), 0);
                    var reports = (IEnumerable)Call("ShadowContact.ShadowContactBatch", "Run", pairs, dir,
                        Activator.CreateInstance(Tool("ShadowContact.ShadowContactOptions")));
                    foreach (var result in reports)
                    {
                        var json = JObject.Parse(JsonUtility.ToJson(result))["result"];
                        foreach (var problem in json["problems"].Where(p => (string)p["severity"] != "PASS"))
                        {
                            var gap = json["contactGaps"].FirstOrDefault();
                            Vector2 p;
                            string location;
                            if (gap != null && (string)problem["code"] == "CONTACT_GAP")
                            {
                                p = new Vector2(((float)gap["xFrom"] + (float)gap["xTo"]) / 2,
                                    ((float)gap["bottomYMin"] + (float)gap["bottomYMax"]) / 2);
                                location = "środek pierwszej luki styku";
                            }
                            else
                            {
                                var anchor = map.Pixel(obj.Feet);
                                p = new Vector2(anchor.x, height - 1 - anchor.y);
                                location = "kotwica obiektu; metryka dotyczy całego cienia";
                            }
                            Add("ShadowContact", (string)problem["code"], (string)problem["description"], obj.Id,
                                frame, Inverse(map, new Vector2(p.x, height - 1 - p.y)), p, location, (string)problem["severity"]);
                            Findings.Last["report"] = frame + "-shadow/" + (index - 1) + "/obiekt.shadowcheck.json";
                        }
                    }
                }
            }
            finally
            {
                for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = states[i];
                camera.backgroundColor = background;
            }
        }

        static void Zoom(string shot, string frame, JArray regions)
        {
            if (regions.Count == 0) throw new InvalidOperationException("Brak regionów kontroli zoomu");
            string dir = Path.Combine(output, frame + "-zoom");
            File.WriteAllText(Path.Combine(output, frame + "-regions.json"), new JObject { ["regions"] = regions }.ToString());
            var type = Tool("ZoomSheet.ZoomSheetRegion");
            var array = Array.CreateInstance(type, regions.Count);
            for (int i = 0; i < regions.Count; i++) array.SetValue(JsonUtility.FromJson(regions[i].ToString(), type), i);
            var reports = (IEnumerable)Call("ZoomSheet.ZoomSheetBatch", "Run", new[] { shot }, dir, array,
                Call("ZoomSheet.ZoomSheetDeviceProfile", "Defaults"), Activator.CreateInstance(Tool("ZoomSheet.ZoomSheetFocus")),
                Activator.CreateInstance(Tool("ZoomSheet.ZoomSheetOptions")));
            foreach (var report in reports)
            {
                var json = JObject.Parse(JsonUtility.ToJson(report));
                foreach (var r in json["regions"].Where(r => (string)r["verdict"] != "PASS"))
                {
                    var obj = plan.Objects.First(o => o.Id == (string)r["id"]);
                    var rect = r["sourceRect"];
                    Add("ZoomSheet", "czytelnosc", (string)r["description"], obj.Id, frame, obj.Feet,
                        new Vector2((float)rect["x"] + (float)rect["width"] / 2, (float)rect["y"] + (float)rect["height"] / 2),
                        "środek regionu detalu", (string)r["verdict"]);
                }
            }
        }

        static void Depth()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            var run = Call("DepthRule.DepthAudit", "Run", root, Path.Combine(output, "depth"),
                Path.Combine(root, "Assets/Editor/Quality/DepthRule/depth-baseline.json"));
            var comparison = run.GetType().GetField("Comparison").GetValue(run);
            foreach (string field in new[] { "NewCodeFindings", "NewYamlFindings" })
                foreach (var item in (IEnumerable)comparison.GetType().GetField(field).GetValue(comparison))
                {
                    var f = JObject.Parse(JsonUtility.ToJson(item));
                    Add("DepthRule", "kolejnosc-rysowania", "Nowe ręczne ustawienie kolejności: " + (string)f["path"] +
                        (f["line"] != null ? ":" + (string)f["line"] : ""),
                        (string)f["gameObjectName"], null, null, null, "audyt źródeł; piksel i kafelek nie dotyczą kodu");
                }
        }

        static Type Tool(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("Ember.Quality." + name)).FirstOrDefault(t => t != null)
            ?? throw new InvalidOperationException("Brak narzędzia " + name);

        static object Call(string type, string method, params object[] args) => Tool(type)
            .GetMethods(BindingFlags.Public | BindingFlags.Static).Single(m => m.Name == method && m.GetParameters().Length == args.Length)
            .Invoke(null, args);

        static GameObject Child(GameObject parent, string name) => parent.transform.Cast<Transform>()
            .Single(t => t.name == name).gameObject;

        static Bounds BoundsOf(Renderer[] renderers)
        {
            if (renderers.Length == 0) throw new InvalidOperationException("Brak rendererów obiektu");
            var result = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) result.Encapsulate(r.bounds);
            return result;
        }

        static Texture2D Capture(Camera camera, int width, int height)
        {
            var oldActive = RenderTexture.active;
            var oldTarget = camera.targetTexture;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D shot = null;
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                shot = new Texture2D(width, height, TextureFormat.RGBA32, false);
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0); shot.Apply(); return shot;
            }
            catch { if (shot) UnityEngine.Object.DestroyImmediate(shot); throw; }
            finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; RenderTexture.ReleaseTemporary(target); }
        }

        static Point Inverse(PixelMapping m, Vector2 pixel)
        {
            var p = pixel - m.origin;
            double determinant = m.axisX.x * m.axisY.y - m.axisX.y * m.axisY.x;
            return new Point((p.x * m.axisY.y - p.y * m.axisY.x) / determinant,
                (m.axisX.x * p.y - m.axisX.y * p.x) / determinant);
        }

        static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);

        static string RenderDescription(string rule)
        {
            if (rule == "ground") return "Brak widocznego podparcia pod obiektem.";
            if (rule == "shadow") return "Cień pod obiektem jest niewidoczny albo za słaby.";
            if (rule == "path") return "Przerwana lub zasłonięta ścieżka.";
            if (rule.StartsWith("safe-area/")) return "Obiekt wpada pod HUD lub poza bezpieczny kadr.";
            return "Różnica względem wzorca przekracza próg RenderCheck.";
        }

        static void Add(string source, string rule, string description, string id, string frame, Point? tile,
            Vector2? pixel, string location, string severity = "FAIL")
        {
            Findings.Add(new JObject { ["zrodlo"] = source, ["regula"] = rule, ["opis"] = description,
                ["obiekt"] = id, ["kadr"] = frame, ["poziom"] = severity, ["lokalizacja"] = location,
                ["kafel"] = tile.HasValue ? new JArray(tile.Value.X, tile.Value.Y) : null,
                ["piksel"] = pixel.HasValue ? new JArray(pixel.Value.x, pixel.Value.y) : null });
        }
    }
}
