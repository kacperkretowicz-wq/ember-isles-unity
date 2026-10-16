using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Ember.Quality.ReloadPixelParity
{
    /// <summary>
    /// Bramka „render po zbudowaniu == render po zapisie/reloadzie == render instancji prefabu”.
    /// Przebieg: build → zapis sceny (domyślnie kopia w Assets/__ReloadPixelParityTemp, usuwana) →
    /// reload (Single/Additive) → [instancja prefabu]. Każdy moment renderowany 3×:
    /// surowo, tylko z SortingGroup+rozgrzewką, w pełni przygotowany (stan kamery z buildu),
    /// co pozwala nazwać przyczynę rozjazdu.
    /// Batchmode: -executeMethod Ember.Quality.ReloadPixelParity.ReloadPixelParityGate.RunCli
    ///   -rppScene Assets/...unity [-rppCamera Nazwa|Ścieżka] [-rppPrefab Assets/...prefab] -rppOut DIR
    ///   [-rppMaxPixels N] [-rppMaxDelta N] [-rppCountThreshold N] [-rppWidth 1080] [-rppHeight 2340] [-rppMsaa 1]
    ///   [-rppWarmup 2] [-rppReload Single|Additive] [-rppSave copy|inplace] [-rppPrefabCamera X]
    ///   [-rppBuild Namespace.Typ.Metoda] [-rppStrictCamera] [-rppKeepTemp] [-rppNoImages]
    /// Kody wyjścia: 0 PASS, 1 FAIL, 2 błąd wywołania/wyjątek.
    /// </summary>
    public static class ReloadPixelParityGate
    {
        public const string MenuPath = "Tools/Ember/Quality/Reload Pixel Parity";
        public const string TempFolder = "Assets/__ReloadPixelParityTemp";
        const string TempCameraName = "__RPP_TempCamera";

        // ---------- wejścia ----------

        /// <summary>Otwiera scenę z dysku (Single) i uruchamia bramkę.</summary>
        public static ReloadParityReport Run(ReloadParityOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrEmpty(options.scenePath)) throw new ArgumentException("Brak ścieżki sceny (scenePath / -rppScene)");
            if (!File.Exists(options.scenePath)) throw new FileNotFoundException("Brak sceny: " + options.scenePath, options.scenePath);
            var scene = EditorSceneManager.OpenScene(options.scenePath, OpenSceneMode.Single);
            return RunOnScene(scene, null, options);
        }

        /// <summary>
        /// Bramka na scenie już zbudowanej w pamięci (np. przez generator W1/W2).
        /// <paramref name="camera"/> = null → wybór wg options.camera / MainCamera / pierwsza kamera.
        /// Po zakończeniu w trybie Copy+Single zostaje otwarta pusta scena (kopia jest usuwana).
        /// </summary>
        public static ReloadParityReport RunOnScene(Scene scene, Camera camera, ReloadParityOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (!scene.IsValid() || !scene.isLoaded) throw new ArgumentException("Scena nie jest wczytana");
            camera = camera ? camera : FindCamera(scene, options.camera);
            if (!camera) throw new InvalidOperationException("Nie znaleziono kamery '" + options.camera + "' w scenie " + scene.name);

            var o = options;
            var t = o.tolerance ?? ParityTolerance.Exact;
            string outDir = string.IsNullOrEmpty(o.outDir)
                ? Path.Combine("Logs", "ReloadPixelParity", DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture))
                : o.outDir;
            Directory.CreateDirectory(outDir);
            var report = new ReloadParityReport
            {
                scene = !string.IsNullOrEmpty(scene.path) ? scene.path
                    : string.IsNullOrEmpty(scene.name) ? "(niezapisana scena w pamięci)" : "(niezapisana: " + scene.name + ")",
                prefabPath = o.prefabPath ?? "",
                camera = DeterministicRender.HierarchyPath(camera.transform),
                width = o.width, height = o.height, msaa = Math.Max(1, o.msaa),
                reloadMode = o.reloadMode.ToString(), saveMode = o.saveMode.ToString(),
                tolerance = t, outDir = Path.GetFullPath(outDir),
            };

            var textures = new List<Texture2D>();
            Texture2D Keep(Texture2D tex)
            {
                // OpenScene(Single) zwalnia nieużywane obiekty w pamięci — bez tej flagi render buildu znika przed porównaniem.
                tex.hideFlags = HideFlags.HideAndDontSave;
                textures.Add(tex);
                return tex;
            }
            RenderOptions Raw() => RenderOptions.Raw(o.width, o.height, o.msaa);
            RenderOptions Groups() => RenderOptions.Prepared(o.width, o.height, null, o.msaa, o.warmupFrames);
            RenderOptions Prepared(CameraState s) => RenderOptions.Prepared(o.width, o.height, s, o.msaa, o.warmupFrames);
            Texture2D Shot(Camera cam, RenderOptions r, string file)
            {
                var tex = Keep(DeterministicRender.RenderToTexture(cam, r));
                if (o.writeImages) DeterministicRender.SavePng(tex, Path.Combine(outDir, file));
                return tex;
            }
            PixelParityResult Pair(string name, Texture2D a, Texture2D b)
            {
                var result = PixelParity.Compare(a, b, t, name);
                if (o.writeImages && !result.equal)
                {
                    result.diff_png = Path.Combine(outDir, "roznice-" + name + ".png");
                    PixelParity.SaveDiffMap(a, b, result.diff_png, t.countThreshold);
                }
                return result;
            }

            string savedPath = null;
            Scene reloaded = default;
            bool createdTempFolder = false;
            GameObject instance = null, tempCamera = null;
            var deactivated = new List<GameObject>();
            try
            {
                // 1) build — pierwszy render bez przygotowania i render przygotowany
                var buildState = DeterministicRender.CaptureCameraState(camera);
                report.cameraStates.build = buildState;
                var buildRaw = Shot(camera, Raw(), "build-surowy.png");
                var build = Shot(camera, Prepared(buildState), "build.png");
                report.firstRender = Pair("pierwszy-render", buildRaw, build);

                // 2) zapis sceny
                if (o.saveMode == SaveMode.InPlace)
                {
                    if (string.IsNullOrEmpty(scene.path)) throw new InvalidOperationException("Tryb inplace wymaga sceny z zapisaną ścieżką");
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Nie udało się zapisać sceny " + scene.path);
                    savedPath = scene.path;
                }
                else
                {
                    createdTempFolder = !AssetDatabase.IsValidFolder(TempFolder);
                    if (createdTempFolder) AssetDatabase.CreateFolder("Assets", TempFolder.Substring("Assets/".Length));
                    savedPath = TempFolder + "/" + SafeName(scene.name) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".unity";
                    if (!EditorSceneManager.SaveScene(scene, savedPath, true)) throw new IOException("Nie udało się zapisać kopii sceny " + savedPath);
                }
                report.savedScenePath = savedPath;
                var savedState = DeterministicRender.CaptureCameraState(camera);
                report.cameraStates.saved = savedState;
                report.saved = Phase("saved", buildState, savedState, build,
                    Shot(camera, Raw(), "saved-surowy.png"),
                    Shot(camera, Groups(), "saved-grupy.png"),
                    Shot(camera, Prepared(buildState), "saved.png"), Pair);

                // 3) reload
                string cameraPath = report.camera;
                bool sameScene = o.saveMode == SaveMode.InPlace && o.reloadMode == ReloadMode.Additive;
                if (sameScene) throw new InvalidOperationException("Additive reload tej samej sceny (inplace) jest niemożliwy — użyj -rppReload Single albo -rppSave copy");
                reloaded = EditorSceneManager.OpenScene(savedPath,
                    o.reloadMode == ReloadMode.Additive ? OpenSceneMode.Additive : OpenSceneMode.Single);
                camera = null; // stara kamera mogła zostać zniszczona
                var reloadedCamera = FindByPath(reloaded, cameraPath) ?? FindCamera(reloaded, o.camera);
                if (!reloadedCamera) throw new InvalidOperationException("Po reloadzie nie ma kamery " + cameraPath);
                var reloadState = DeterministicRender.CaptureCameraState(reloadedCamera);
                report.cameraStates.reload = reloadState;
                var reloadRaw = Shot(reloadedCamera, Raw(), "reload-surowy.png");
                var reloadGroups = Shot(reloadedCamera, Groups(), "reload-grupy.png");
                var reloadPrepared = Shot(reloadedCamera, Prepared(buildState), "reload.png");
                report.reload = Phase("reload", buildState, reloadState, build, reloadRaw, reloadGroups, reloadPrepared, Pair);

                // 4) prefab
                if (!string.IsNullOrEmpty(o.prefabPath))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(o.prefabPath);
                    if (!prefab) throw new FileNotFoundException("Brak prefabu: " + o.prefabPath, o.prefabPath);
                    foreach (var root in reloaded.GetRootGameObjects())
                        if (root.activeSelf) { root.SetActive(false); deactivated.Add(root); }
                    instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, reloaded);
                    instance.SetActive(true);
                    var prefabCamera = FindPrefabCamera(instance, o.prefabCamera, buildState);
                    if (prefabCamera) report.prefabCameraSource = "prefab:" + DeterministicRender.HierarchyPath(prefabCamera.transform);
                    else
                    {
                        tempCamera = new GameObject(TempCameraName);
                        SceneManager.MoveGameObjectToScene(tempCamera, reloaded);
                        prefabCamera = tempCamera.AddComponent<Camera>();
                        DeterministicRender.ApplyCameraState(prefabCamera, buildState);
                        report.prefabCameraSource = "kopia stanu kamery z buildu (prefab nie ma kamery)";
                    }
                    var prefabState = DeterministicRender.CaptureCameraState(prefabCamera);
                    report.cameraStates.prefab = prefabState;
                    var prefabRaw = Shot(prefabCamera, Raw(), "prefab-surowy.png");
                    var prefabGroups = Shot(prefabCamera, Groups(), "prefab-grupy.png");
                    var prefabPrepared = Shot(prefabCamera, Prepared(buildState), "prefab.png");
                    report.prefab = Phase("prefab", buildState, prefabState, build, prefabRaw, prefabGroups, prefabPrepared, Pair);
                }
                else
                {
                    report.prefab = new ParityPhase { name = "prefab", @checked = false, within_tolerance = true, summary_pl = "prefab: nie sprawdzano", cause = "not-checked" };
                }

                Finish(report, o);
            }
            finally
            {
                if (instance) Object.DestroyImmediate(instance);
                if (tempCamera) Object.DestroyImmediate(tempCamera);
                foreach (var g in deactivated) if (g) g.SetActive(true);
                foreach (var tex in textures) if (tex) Object.DestroyImmediate(tex);
                if (o.saveMode == SaveMode.Copy && !string.IsNullOrEmpty(savedPath) && !o.keepTemp)
                {
                    if (reloaded.IsValid() && reloaded.isLoaded)
                    {
                        if (SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(reloaded, true);
                        else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    }
                    AssetDatabase.DeleteAsset(savedPath);
                    if (AssetDatabase.IsValidFolder(TempFolder) && AssetDatabase.FindAssets("", new[] { TempFolder }).Length == 0)
                        AssetDatabase.DeleteAsset(TempFolder);
                }
            }

            File.WriteAllText(Path.Combine(outDir, "reload-parity.json"), report.ToJson() + "\n");
            File.WriteAllText(Path.Combine(outDir, "raport.txt"), ReportPl(report));
            return report;
        }

        // ---------- diagnoza ----------

        static ParityPhase Phase(string name, CameraState buildState, CameraState state, Texture2D reference,
            Texture2D raw, Texture2D groups, Texture2D prepared, Func<string, Texture2D, Texture2D, PixelParityResult> pair)
        {
            var phase = new ParityPhase { name = name, @checked = true };
            phase.cameraChanges = DeterministicRender.CompareCameraStates(buildState, state);
            phase.raw = pair(name + "-surowy", reference, raw);
            phase.groupsOnly = groups ? pair(name + "-grupy", reference, groups) : null;
            phase.Adopt(pair(name, reference, prepared));
            Diagnose(phase);
            return phase;
        }

        /// <summary>Nazywa przyczynę rozjazdu na podstawie trzech renderów tego samego momentu.</summary>
        public static void Diagnose(ParityPhase p)
        {
            string changes = p.cameraChanges.Count == 0 ? "" : string.Join("; ", p.cameraChanges.Select(c => c.ToString()));
            bool rawOk = p.raw == null || p.raw.within_tolerance;
            bool groupsOk = p.groupsOnly != null && p.groupsOnly.within_tolerance;
            if (!p.within_tolerance)
            {
                p.fixedByPrepareForRender = false;
                p.cause = "content";
                p.cause_pl = "rozjazd zostaje po PrepareForRender — różni się treść sceny/prefabu (np. siatki, materiały, tekstury lub sprite'y tylko w pamięci, nie zapisane jako assety)"
                    + (changes.Length > 0 ? "; dodatkowo zmieniony stan kamery: " + changes : "");
                return;
            }
            if (rawOk)
            {
                p.fixedByPrepareForRender = false;
                p.cause = "none";
                p.cause_pl = "brak rozjazdu także bez przygotowania"
                    + (changes.Length > 0 ? "; stan kamery się zmienił (" + changes + "), ale render tego nie pokazał" : "");
                return;
            }
            p.fixedByPrepareForRender = true;
            if (groupsOk)
            {
                p.cause = "sorting-groups-warmup";
                p.cause_pl = "rozjazd znika po SortingGroup.UpdateAllSortingGroups() + rozgrzewce (nieaktualna natywna lista SortingGroup / zimna kamera lub RT)";
            }
            else
            {
                p.cause = "camera-state";
                p.cause_pl = changes.Length > 0
                    ? "rozjazd znika dopiero po przywróceniu stanu kamery z buildu: " + changes
                    : "rozjazd znika dopiero po przywróceniu stanu kamery z buildu (zapisany stan bez widocznych zmian — sprawdź globalne GraphicsSettings)";
            }
        }

        static void Finish(ReloadParityReport r, ReloadParityOptions o)
        {
            foreach (var phase in new[] { r.reload, r.prefab })
            {
                if (!phase.@checked) continue;
                var lost = phase.cameraChanges.Where(c => c.property != "aspect").ToList();
                if (phase.cameraChanges.Count > 0)
                    r.warnings.Add(phase.name + ": stan kamery nie wraca z pliku (" + string.Join("; ", phase.cameraChanges.Select(c => c.ToString()))
                        + "). W grze potrzebny komponent ustawiający to w Awake/OnEnable (jak W2FarmRoot) — inaczej Play Mode wygląda inaczej niż render.");
                if (o.strictCameraState && lost.Count > 0)
                    r.warnings.Add(phase.name + ": tryb strict — utrata stanu kamery traktowana jako FAIL (aspect pomijany, render i tak ustala go z RT).");
            }
            if (!r.firstRender.within_tolerance)
                r.warnings.Add("pierwszy render buildu bez przygotowania różni się od przygotowanego (" + r.firstRender.summary_pl
                    + ") — zawsze używaj DeterministicRender.PrepareForRender/RenderToTexture zamiast gołego Camera.Render.");

            bool strictFail = o.strictCameraState && new[] { r.reload, r.prefab }
                .Any(p => p.@checked && p.cameraChanges.Any(c => c.property != "aspect"));
            r.pass = r.saved.within_tolerance && r.reload.within_tolerance && (!r.prefab.@checked || r.prefab.within_tolerance) && !strictFail;
            r.verdict = r.pass ? "PASS" : "FAIL";
            var lines = new List<string> { r.saved.summary_pl, r.reload.summary_pl, r.prefab.summary_pl };
            r.summary_pl = r.verdict + " — " + string.Join("; ", lines);
        }

        public static string ReportPl(ReloadParityReport r)
        {
            var b = new StringBuilder();
            b.AppendLine("ReloadPixelParity — " + r.verdict);
            b.AppendLine("scena: " + r.scene + " (zapis: " + r.saveMode + " → " + r.savedScenePath + ", reload: " + r.reloadMode + ")");
            b.AppendLine("kamera: " + r.camera + (string.IsNullOrEmpty(r.prefabPath) ? "" : "; prefab: " + r.prefabPath + " (" + r.prefabCameraSource + ")"));
            b.AppendLine("render: " + r.width + "×" + r.height + ", MSAA " + r.msaa + ", tolerancja " + r.tolerance.Describe());
            b.AppendLine("pierwszy render (surowy vs przygotowany): " + r.firstRender.summary_pl);
            foreach (var p in new[] { r.saved, r.reload, r.prefab })
            {
                b.AppendLine();
                b.AppendLine("• " + p.summary_pl);
                if (!p.@checked) continue;
                if (p.raw != null) b.AppendLine("  bez przygotowania: " + p.raw.summary_pl);
                if (p.groupsOnly != null && p.groupsOnly.width > 0) b.AppendLine("  tylko grupy+rozgrzewka: " + p.groupsOnly.summary_pl);
                if (p.cameraChanges.Count > 0) b.AppendLine("  zmiany kamery: " + string.Join("; ", p.cameraChanges.Select(c => c.ToString())));
                b.AppendLine("  przyczyna: " + p.cause_pl);
            }
            if (r.warnings.Count > 0)
            {
                b.AppendLine();
                b.AppendLine("Ostrzeżenia:");
                foreach (var w in r.warnings) b.AppendLine("- " + w);
            }
            return b.ToString();
        }

        // ---------- kamera ----------

        public static Camera FindCamera(Scene scene, string nameOrPath)
        {
            var cameras = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true))
                .Where(c => c.gameObject.name != TempCameraName).ToArray();
            if (!string.IsNullOrEmpty(nameOrPath))
            {
                if (nameOrPath.Contains("/"))
                    return cameras.FirstOrDefault(c => DeterministicRender.HierarchyPath(c.transform) == nameOrPath)
                        ?? cameras.FirstOrDefault(c => DeterministicRender.HierarchyPath(c.transform).EndsWith("/" + nameOrPath, StringComparison.Ordinal));
                return cameras.FirstOrDefault(c => c.gameObject.name == nameOrPath);
            }
            return cameras.FirstOrDefault(c => c.CompareTag("MainCamera")) ?? cameras.FirstOrDefault();
        }

        static Camera FindByPath(Scene scene, string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            return scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(c => DeterministicRender.HierarchyPath(c.transform) == path);
        }

        static Camera FindPrefabCamera(GameObject instance, string nameOrPath, CameraState buildState)
        {
            var cameras = instance.GetComponentsInChildren<Camera>(true);
            if (cameras.Length == 0) return null;
            string Relative(Camera c) => DeterministicRender.HierarchyPath(c.transform);
            if (!string.IsNullOrEmpty(nameOrPath))
                return cameras.FirstOrDefault(c => c.gameObject.name == nameOrPath || Relative(c).EndsWith(nameOrPath, StringComparison.Ordinal));
            string buildName = buildState.objectPath.Split('/').Last();
            return cameras.FirstOrDefault(c => c.gameObject.name == buildName) ?? (cameras.Length == 1 ? cameras[0] : null);
        }

        static string SafeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "scena";
            var chars = name.Select(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' ? ch : '_').ToArray();
            return new string(chars);
        }

        // ---------- menu i CLI ----------

        [MenuItem(MenuPath)]
        static void RunFromMenu()
        {
            var scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                EditorUtility.DisplayDialog("Reload Pixel Parity", "Zapisz najpierw aktywną scenę — bramka porównuje render z jej kopią po zapisie i reloadzie.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            string prefab = Selection.activeObject is GameObject g && PrefabUtility.IsPartOfPrefabAsset(g) ? AssetDatabase.GetAssetPath(g) : "";
            try
            {
                var report = Run(new ReloadParityOptions { scenePath = scene.path, prefabPath = prefab });
                EditorUtility.DisplayDialog("Reload Pixel Parity — " + report.verdict, ReportPl(report) + "\nWyniki: " + report.outDir, "OK");
                EditorUtility.RevealInFinder(Path.Combine(report.outDir, "reload-parity.json"));
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Reload Pixel Parity — błąd", ex.Message, "OK");
            }
            finally
            {
                if (setup != null && setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        public static void RunCli()
        {
            int code;
            IDisposable owned = null;
            try
            {
                var args = Environment.GetCommandLineArgs();
                var o = ParseArgs(args);
                Scene scene;
                string build = Arg(args, "-rppBuild");
                if (!string.IsNullOrEmpty(build))
                {
                    var result = InvokeBuilder(build);
                    owned = result as IDisposable;
                    scene = result is Scene s ? s : result is GameObject go ? go.scene : SceneManager.GetActiveScene();
                }
                else
                {
                    if (string.IsNullOrEmpty(o.scenePath)) throw new ArgumentException("Wymagane: -rppScene ŚCIEŻKA (albo -rppBuild Typ.Metoda)");
                    if (!File.Exists(o.scenePath)) throw new FileNotFoundException("Brak sceny: " + o.scenePath);
                    scene = EditorSceneManager.OpenScene(o.scenePath, OpenSceneMode.Single);
                }
                var report = RunOnScene(scene, null, o);
                Debug.Log("[ReloadPixelParity] " + report.summary_pl + "\n" + ReportPl(report));
                code = report.pass ? 0 : 1;
            }
            catch (Exception ex)
            {
                Debug.LogError("[ReloadPixelParity] " + ex);
                try
                {
                    string dir = Arg(Environment.GetCommandLineArgs(), "-rppOut");
                    if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "ERROR.txt"), ex.ToString()); }
                }
                catch { /* raport błędu najlepszym wysiłkiem */ }
                code = 2;
            }
            finally
            {
                try { owned?.Dispose(); } catch (Exception ex) { Debug.LogWarning("[ReloadPixelParity] Dispose: " + ex.Message); }
            }
            EditorApplication.Exit(code);
        }

        public static ReloadParityOptions ParseArgs(string[] args)
        {
            var o = new ReloadParityOptions
            {
                scenePath = Arg(args, "-rppScene") ?? "",
                camera = Arg(args, "-rppCamera") ?? "",
                prefabPath = Arg(args, "-rppPrefab") ?? "",
                prefabCamera = Arg(args, "-rppPrefabCamera") ?? "",
                outDir = Arg(args, "-rppOut") ?? "",
                keepTemp = args.Contains("-rppKeepTemp"),
                strictCameraState = args.Contains("-rppStrictCamera"),
                writeImages = !args.Contains("-rppNoImages"),
            };
            o.tolerance = new ParityTolerance
            {
                maxChangedPixels = Int(args, "-rppMaxPixels", 0),
                maxChannelDelta = Int(args, "-rppMaxDelta", 0),
                countThreshold = Int(args, "-rppCountThreshold", 0),
            };
            o.width = Int(args, "-rppWidth", o.width);
            o.height = Int(args, "-rppHeight", o.height);
            o.msaa = Int(args, "-rppMsaa", 1);
            o.warmupFrames = Int(args, "-rppWarmup", o.warmupFrames);
            string reload = Arg(args, "-rppReload");
            if (!string.IsNullOrEmpty(reload))
                o.reloadMode = string.Equals(reload, "additive", StringComparison.OrdinalIgnoreCase) ? ReloadMode.Additive
                    : string.Equals(reload, "single", StringComparison.OrdinalIgnoreCase) ? ReloadMode.Single
                    : throw new ArgumentException("-rppReload: Single albo Additive, podano " + reload);
            string save = Arg(args, "-rppSave");
            if (!string.IsNullOrEmpty(save))
                o.saveMode = string.Equals(save, "inplace", StringComparison.OrdinalIgnoreCase) ? SaveMode.InPlace
                    : string.Equals(save, "copy", StringComparison.OrdinalIgnoreCase) ? SaveMode.Copy
                    : throw new ArgumentException("-rppSave: copy albo inplace, podano " + save);
            if (o.tolerance.maxChangedPixels < 0 || o.tolerance.maxChannelDelta < 0 || o.tolerance.countThreshold < 0)
                throw new ArgumentException("Progi tolerancji nie mogą być ujemne");
            return o;
        }

        static object InvokeBuilder(string qualified)
        {
            int dot = qualified.LastIndexOf('.');
            if (dot <= 0) throw new ArgumentException("-rppBuild: oczekiwano Namespace.Typ.Metoda, podano " + qualified);
            string typeName = qualified.Substring(0, dot), method = qualified.Substring(dot + 1);
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(typeName, false)).FirstOrDefault(x => x != null)
                ?? throw new ArgumentException("-rppBuild: nie ma typu " + typeName);
            var info = type.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null)
                ?? throw new ArgumentException("-rppBuild: nie ma statycznej bezargumentowej metody " + qualified);
            return info.Invoke(null, null);
        }

        static string Arg(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        static int Int(string[] args, string name, int fallback)
        {
            string v = Arg(args, name);
            if (v == null) return fallback;
            if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                throw new ArgumentException(name + ": oczekiwano liczby całkowitej, podano " + v);
            return n;
        }
    }
}
