// Ember Isles - tryb agenta w Unity Editor (15.10.2026, Grok Bot).
// Cel: agenci (Codex/Grok/Claude) nie wyciagaja Unity na pierwszy plan i nie zostawiaja
// wlascicielowi okien do klikania. Dziala TYLKO gdy:
//   - istnieje plik %USERPROFILE%\ember-agent-logs\agent-mode.on, albo
//   - zmienna srodowiskowa EMBER_AGENT_MODE=1 (np. batchmode uruchamiany przez agenta).
// Bez flagi skrypt nic nie robi (zachowanie Unity bez zmian). Usuniecie flagi przywraca ustawienia.
// Log: %USERPROFILE%\ember-agent-logs\agent-automation.log (+ Console z prefiksem [AgentAutomation]).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ember.EditorTools.AgentAutomation
{
    [InitializeOnLoad]
    public static class AgentAutomation
    {
        const string PrefPrevPlayBehavior = "EmberAgent.PrevEnterPlayModeBehavior";
        const string PrefWasActive = "EmberAgent.WasActive";
        static readonly string LogDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ember-agent-logs");
        static readonly string FlagFile = Path.Combine(LogDir, "agent-mode.on");
        static readonly string LogFile = Path.Combine(LogDir, "agent-automation.log");
        const string SceneSetupFile = "Library/AgentAutomation/open-scenes.txt";

        static bool s_Active;
        static double s_NextCheck;
        static readonly Dictionary<string, double> s_LastSave = new Dictionary<string, double>();

        /// <summary>Czy scena byla zapisana przez sam Editor w ostatnich sekundach (wtedy to nie zmiana zewnetrzna).</summary>
        internal static bool SavedRecently(string path, double seconds = 10.0) =>
            s_LastSave.TryGetValue(path, out var t) && EditorApplication.timeSinceStartup - t < seconds;

        static AgentAutomation()
        {
            s_Active = ComputeActive();
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += OnUpdate;
            EditorSceneManager.sceneSaved += sc => s_LastSave[sc.path] = EditorApplication.timeSinceStartup;
            // Po przeladowaniu domeny ponownie ustaw "Play Unfocused" (nowe okna Game).
            if (s_Active) EditorApplication.delayCall += () => ApplyAgentSettings("init");
        }

        /// <summary>Czy tryb agenta jest wlaczony (flaga lub env).</summary>
        public static bool IsActive => s_Active;

        static bool ComputeActive()
        {
            try
            {
                if (Environment.GetEnvironmentVariable("EMBER_AGENT_MODE") == "1") return true;
                return File.Exists(FlagFile);
            }
            catch { return false; }
        }

        static void OnUpdate()
        {
            if (EditorApplication.timeSinceStartup < s_NextCheck) return;
            s_NextCheck = EditorApplication.timeSinceStartup + 3.0;
            var now = ComputeActive();
            if (now == s_Active) return;
            s_Active = now;
            if (now) ApplyAgentSettings("flag on");
            else RestoreOwnerSettings("flag off");
        }

        static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (!s_Active || change != PlayModeStateChange.ExitingEditMode) return;
            // Zawsze zapisujemy przed Play, zeby Unity nie pytal o zapis i nic nie zginelo.
            SaveAll("before play");
            SetPlayUnfocused();
        }

        // ---------- API dla agentow (unity command run_script/eval albo menu Tools/Ember Agent) ----------

        /// <summary>Zapisuje otwarte sceny i assety bez pytania.</summary>
        public static bool SaveAll(string reason = "agent")
        {
            try
            {
                var dirty = DirtyScenes().Select(s => s.path).ToArray();
                bool ok = true;
                if (dirty.Length > 0) ok = EditorSceneManager.SaveOpenScenes();
                AssetDatabase.SaveAssets();
                Log($"SaveAll ({reason}): dirty=[{string.Join(", ", dirty)}] ok={ok}");
                return ok;
            }
            catch (Exception e) { Log("SaveAll error: " + e.Message); return false; }
        }

        /// <summary>
        /// Wolac PRZED git checkout/merge/pull/stash w zywym projekcie: zapisuje sceny, zapamietuje
        /// uklad scen i laduje pusta scene. Dzieki temu Unity nie pokaze okna
        /// "The open scene(s) have been modified externally".
        /// </summary>
        public static string PrepareForExternalChange()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Error: wyjdz z Play Mode";
            SaveAll("prepare external change");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var lines = setup.Where(s => !string.IsNullOrEmpty(s.path))
                             .Select(s => $"{(s.isActive ? 1 : 0)}|{(s.isLoaded ? 1 : 0)}|{s.path}").ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(SceneSetupFile));
            File.WriteAllLines(SceneSetupFile, lines);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var msg = "PrepareForExternalChange: zapisano i zamknieto " + lines.Length + " scen(y)";
            Log(msg);
            return msg;
        }

        /// <summary>Wolac PO operacji git: odswieza assety i otwiera z dysku sceny zapamietane wczesniej.</summary>
        public static string RestoreAfterExternalChange()
        {
            if (!File.Exists(SceneSetupFile)) return "Error: brak zapisanego ukladu scen";
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var setup = new List<SceneSetup>();
            foreach (var line in File.ReadAllLines(SceneSetupFile))
            {
                var p = line.Split(new[] { '|' }, 3);
                if (p.Length != 3 || !File.Exists(p[2])) { Log("Restore: pomijam " + line); continue; }
                setup.Add(new SceneSetup { isActive = p[0] == "1", isLoaded = p[1] == "1", path = p[2] });
            }
            if (setup.Count == 0) return "Error: zadna zapamietana scena nie istnieje na dysku";
            if (!setup.Any(s => s.isActive)) setup[0].isActive = true;
            EditorSceneManager.RestoreSceneManagerSetup(setup.ToArray());
            File.Delete(SceneSetupFile);
            var msg = "RestoreAfterExternalChange: otwarto " + string.Join(", ", setup.Select(s => s.path));
            Log(msg);
            return msg;
        }

        /// <summary>Otwiera scene bez okna "Save changes?" (najpierw zapisuje biezace).</summary>
        public static string OpenSceneNoPrompt(string path)
        {
            SaveAll("open scene " + path);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            return "Opened " + path;
        }

        public static string Status() =>
            $"AgentAutomation active={s_Active} flag={File.Exists(FlagFile)} env={Environment.GetEnvironmentVariable("EMBER_AGENT_MODE")} batch={Application.isBatchMode} play={EditorApplication.isPlaying} dirty=[{string.Join(", ", DirtyScenes().Select(s => s.path))}]";

        [MenuItem("Tools/Ember Agent/Status")] static void MenuStatus() => Debug.Log("[AgentAutomation] " + Status());
        [MenuItem("Tools/Ember Agent/Save All")] static void MenuSave() => SaveAll("menu");
        [MenuItem("Tools/Ember Agent/Prepare For Git Change")] static void MenuPrepare() => Debug.Log(PrepareForExternalChange());
        [MenuItem("Tools/Ember Agent/Restore After Git Change")] static void MenuRestore() => Debug.Log(RestoreAfterExternalChange());

        // ---------- Ustawienia ----------

        static void ApplyAgentSettings(string reason)
        {
            Log("Agent mode ON (" + reason + ")");
            EditorPrefs.SetBool(PrefWasActive, true);
            SetPlayUnfocused();
        }

        static void RestoreOwnerSettings(string reason)
        {
            Log("Agent mode OFF (" + reason + ")");
            if (EditorPrefs.HasKey(PrefPrevPlayBehavior))
            {
                SetEnterPlayModeBehavior(EditorPrefs.GetString(PrefPrevPlayBehavior), remember: false);
                EditorPrefs.DeleteKey(PrefPrevPlayBehavior);
            }
            EditorPrefs.DeleteKey(PrefWasActive);
        }

        /// <summary>Okna Game ustawiamy na "Play Unfocused": wejscie w Play nie aktywuje okna Unity.</summary>
        static void SetPlayUnfocused() => SetEnterPlayModeBehavior("PlayUnfocused", remember: true);

        static void SetEnterPlayModeBehavior(string valueName, bool remember)
        {
            try
            {
                var asm = typeof(EditorWindow).Assembly;
                var viewType = asm.GetType("UnityEditor.PlayModeView") ?? asm.GetType("UnityEditor.GameView");
                if (viewType == null) { Log("PlayModeView: typ nie znaleziony"); return; }
                const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var prop = viewType.GetProperty("enterPlayModeBehavior", all);
                if (prop == null || !prop.PropertyType.IsEnum || !prop.CanWrite) { Log("PlayModeView.enterPlayModeBehavior niedostepne w tej wersji Unity"); return; }
                if (!Enum.GetNames(prop.PropertyType).Contains(valueName)) { Log("Brak wartosci " + valueName); return; }
                var target = Enum.Parse(prop.PropertyType, valueName);
                int changed = 0;
                foreach (var view in Resources.FindObjectsOfTypeAll(viewType))
                {
                    var cur = prop.GetValue(view, null);
                    if (Equals(cur, target)) continue;
                    if (remember && !EditorPrefs.HasKey(PrefPrevPlayBehavior)) EditorPrefs.SetString(PrefPrevPlayBehavior, cur.ToString());
                    prop.SetValue(view, target, null);
                    changed++;
                }
                if (changed > 0) Log($"enterPlayModeBehavior -> {valueName} ({changed} okien)");
            }
            catch (Exception e) { Log("SetEnterPlayModeBehavior error: " + e.Message); }
        }

        internal static IEnumerable<Scene> DirtyScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.isDirty) yield return s;
            }
        }

        internal static void Log(string msg)
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {msg}";
            Debug.Log("[AgentAutomation] " + msg);
            try { Directory.CreateDirectory(LogDir); File.AppendAllText(LogFile, line + Environment.NewLine); } catch { }
        }
    }

    /// <summary>
    /// Najlepszy wysilek: gdy w trybie agenta scena otwarta w Editorze zmieni sie na dysku (np. git checkout),
    /// a w pamieci NIE ma niezapisanych zmian, przeladowujemy ja z dysku bez pytania.
    /// Pewna droga to PrepareForExternalChange/RestoreAfterExternalChange.
    /// </summary>
    class AgentSceneReloader : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!AgentAutomation.IsActive || Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var changed = new HashSet<string>(imported.Where(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)));
            if (changed.Count == 0) return;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (!s.IsValid() || !changed.Contains(s.path) || AgentAutomation.SavedRecently(s.path)) continue;
                if (s.isDirty) { AgentAutomation.Log("Scena " + s.path + " zmieniona na dysku, ale ma niezapisane zmiany w pamieci - NIE przeladowuje"); continue; }
                if (SceneManager.sceneCount != 1) { AgentAutomation.Log("Scena " + s.path + " zmieniona na dysku; kilka scen otwartych - uzyj RestoreAfterExternalChange"); continue; }
                var path = s.path;
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode && !SceneManager.GetActiveScene().isDirty)
                    {
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                        AgentAutomation.Log("Przeladowano z dysku: " + path);
                    }
                };
            }
        }
    }

    /// <summary>Do uzycia w narzedziach projektu zamiast EditorUtility.DisplayDialog: w trybie agenta loguje i zwraca odpowiedz domyslna.</summary>
    public static class AgentDialogs
    {
        public static bool DisplayDialog(string title, string message, string ok, string cancel = "", bool agentAnswer = true)
        {
            if (AgentAutomation.IsActive || Application.isBatchMode)
            {
                AgentAutomation.Log($"Dialog pominiety '{title}': {message} -> {(agentAnswer ? ok : cancel)}");
                return agentAnswer;
            }
            return string.IsNullOrEmpty(cancel) ? EditorUtility.DisplayDialog(title, message, ok) : EditorUtility.DisplayDialog(title, message, ok, cancel);
        }
    }
}
