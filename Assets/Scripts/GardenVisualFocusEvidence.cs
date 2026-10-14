using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Explicit, isolated Play Mode evidence for the real screen, EventSystem hits and
/// visual presentation. Begin refuses the player profile before changing any UI.
/// This helper never writes game state, calls Save/RefreshState or buys/harvests.
/// </summary>
public sealed class GardenVisualFocusEvidence : MonoBehaviour
{
    [Serializable] public sealed class Result
    {
        public bool passed;
        public int checks, screenWidth, screenHeight, bedCount;
        public string validationProfile, normalProfileBefore, normalProfileAfter;
        public string[] evidence, errors;
        public BedTouchEvidence[] bedTouches;
    }

    [Serializable] public sealed class BedTouchEvidence
    {
        public int index, resolvedBed;
        public string name, firstUiHit, ownCollider;
        public Vector2 screenCenter, colliderScreenMin, colliderScreenMax;
        public Rect safeArea, cameraViewport, gardenScreenArea;
        public string[] physicsHits;
        public bool insideSafeArea, insideCamera, unobstructedUi, ownColliderHit, worldPriorityClear;
    }

    sealed class SourceFlower
    {
        public SpriteRenderer renderer;
        public Transform parent;
        public Vector3 position, scale;
    }

    public NativeGarden garden;
    public bool Finished { get; private set; }
    public bool Passed { get; private set; }
    public string Failure { get; private set; }
    public int CheckCount => evidence.Count;
    public string Report { get; private set; }
    readonly List<string> evidence = new List<string>();
    readonly List<string> errors = new List<string>();
    readonly List<RaycastResult> raycasts = new List<RaycastResult>();
    readonly List<BedTouchEvidence> bedTouches = new List<BedTouchEvidence>();
    readonly Vector3[] corners = new Vector3[4];
    GardenHudFocus focus;
    GardenContactShadow[] shadows;
    bool[] shadowEnabled;
    string expectedProfile, outputDirectory, normalProfile, normalHash, originalStatus;
    int requestedWidth, requestedHeight, expectedBedCount, originalBed, originalCoins;
    GameObject originalSelectedUi;
    bool running, restored;
    Color32[] shadowPixelsOn, shadowPixelsOff;
    SourceFlower[] sourceFlowers;

    public static void RequireIsolatedProfile(NativeGarden value, string expectedPath)
    {
        if (!Application.isPlaying || !value || string.IsNullOrWhiteSpace(value.SaveProfilePath))
            throw new InvalidOperationException("Start the existing garden in Play Mode with a prepared validation profile.");
        if (string.IsNullOrWhiteSpace(expectedPath) || !Path.IsPathRooted(expectedPath))
            throw new InvalidOperationException("Provide the exact absolute validation profile path.");
        string player = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "moj-ogrodek-unity-prototype-v1.json"));
        string expected = Path.GetFullPath(expectedPath), actual = Path.GetFullPath(value.SaveProfilePath);
        if (string.Equals(expected, player, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase) ||
            UnderDirectory(expected, Path.GetFullPath(Application.persistentDataPath)))
            throw new InvalidOperationException("Visual evidence requires the exact separate QA profile outside the player profile directory.");
    }

    static bool UnderDirectory(string path, string directory) => path.StartsWith(
        directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar,
        StringComparison.OrdinalIgnoreCase);

    /// <summary>Call after the garden has loaded an eight-bed QA file and the actual Game View is sized.</summary>
    public void Begin(string validationProfilePath, string evidenceDirectory, int viewportWidth, int viewportHeight, int bedCount = 8)
    {
        if (running) throw new InvalidOperationException("Visual focus evidence is already running.");
        if (!garden) garden = GetComponent<NativeGarden>();
        RequireIsolatedProfile(garden, validationProfilePath);
        if (viewportWidth < 1 || viewportHeight < viewportWidth || bedCount < 8)
            throw new ArgumentException("Provide a portrait viewport and at least eight existing QA beds.");
        if (string.IsNullOrWhiteSpace(evidenceDirectory) || !Path.IsPathRooted(evidenceDirectory))
            throw new ArgumentException("Provide an absolute evidence output directory.");
        string output = Path.GetFullPath(evidenceDirectory);
        if (UnderDirectory(output, Path.GetFullPath(Application.persistentDataPath)) ||
            string.Equals(output, Path.GetFullPath(Application.persistentDataPath), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Evidence output cannot use the player profile directory.");
        if (garden.sheet && garden.sheet.activeInHierarchy)
            throw new InvalidOperationException("Close the garden drawer before beginning evidence.");
        focus = garden.GetComponent<GardenHudFocus>();
        if (!focus || !focus.taskButton || !focus.taskHitArea || !EventSystem.current || !garden.workshop || !garden.journal)
            throw new InvalidOperationException("The installed visual focus, workshop and EventSystem are required.");
        expectedProfile = Path.GetFullPath(validationProfilePath); outputDirectory = output;
        requestedWidth = viewportWidth; requestedHeight = viewportHeight; expectedBedCount = bedCount;
        normalProfile = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "moj-ogrodek-unity-prototype-v1.json"));
        normalHash = HashProfileFamily(normalProfile);
        originalStatus = garden.statusLabel.text; originalBed = garden.SelectedBed; originalCoins = garden.state.coins;
        originalSelectedUi = EventSystem.current.currentSelectedGameObject;
        shadows = garden.halina.parent.GetComponentsInChildren<GardenContactShadow>(true);
        shadowEnabled = new bool[shadows.Length];
        for (int i = 0; i < shadows.Length; i++) shadowEnabled[i] = shadows[i].enabled;
        sourceFlowers = CaptureSourceFlowers();
        evidence.Clear(); errors.Clear(); bedTouches.Clear(); Finished = Passed = restored = false; Failure = Report = null;
        Directory.CreateDirectory(outputDirectory); running = true;
        StartCoroutine(GuardedRun());
    }

    IEnumerator GuardedRun()
    {
        var work = RunChecks();
        while (true)
        {
            object wait = null; bool more;
            try { more = work.MoveNext(); if (more) wait = work.Current; }
            catch (Exception error) { errors.Add(error.GetType().Name + ": " + error.Message); Failure = error.Message; break; }
            if (!more) break;
            yield return wait;
        }
        try { RestorePresentation(); }
        catch (Exception error) { errors.Add("Restore: " + error.Message); Failure = error.Message; }
        string after = HashProfileFamily(normalProfile);
        if (after != normalHash) { errors.Add("The normal player profile or backup changed during isolated evidence."); Failure = errors[errors.Count - 1]; }
        else evidence.Add("PASS normal player profile, .bak and .tmp hashes are unchanged.");
        Passed = errors.Count == 0; Finished = true; running = false;
        Report = JsonUtility.ToJson(new Result {
            passed = Passed, checks = evidence.Count, screenWidth = Screen.width, screenHeight = Screen.height,
            bedCount = garden && garden.beds != null ? garden.beds.Length : 0, validationProfile = expectedProfile,
            normalProfileBefore = normalHash, normalProfileAfter = after, evidence = evidence.ToArray(), errors = errors.ToArray(),
            bedTouches = bedTouches.ToArray()
        }, true);
        File.WriteAllText(Path.Combine(outputDirectory, "visual-focus-validation.json"), Report);
        if (Passed) Debug.Log("GARDEN_VISUAL_FOCUS_PASS " + evidence.Count + " checks, actual " + Screen.width + "×" + Screen.height);
        else Debug.LogWarning("GARDEN_VISUAL_FOCUS_FAIL " + string.Join("; ", errors));
    }

    void Check(bool condition, string description)
    {
        evidence.Add((condition ? "PASS " : "FAIL ") + description);
        if (!condition) throw new InvalidOperationException(description);
    }

    IEnumerator RunChecks()
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        bool playerRejected = false, mismatchRejected = false;
        try { RequireIsolatedProfile(garden, normalProfile); } catch (InvalidOperationException) { playerRejected = true; }
        try { RequireIsolatedProfile(garden, Path.Combine(outputDirectory, "not-the-active-qa-profile.json")); }
        catch (InvalidOperationException) { mismatchRejected = true; }
        Check(playerRejected && mismatchRejected,
            "The runtime QA guard rejects both the normal player path and a different unprepared QA path without changing UI or game state.");
        Check(Screen.width == requestedWidth && Screen.height == requestedHeight,
            "Actual Screen is " + requestedWidth + "×" + requestedHeight + "; no substitute RenderTexture is used.");
        var viewport = garden.gardenCamera.pixelRect;
        Check(!garden.gardenCamera.targetTexture && Mathf.Abs(viewport.width - Screen.width) < .5f &&
            Mathf.Abs(viewport.height - Screen.height) < .5f && Mathf.Abs(viewport.x) < .5f && Mathf.Abs(viewport.y) < .5f,
            "The active garden camera renders the full actual screen viewport.");
        Check(garden.beds.Length == expectedBedCount && garden.state.plants.Length == expectedBedCount,
            "The prepared QA profile has " + expectedBedCount + " actual beds and matching saved plant entries.");
        CheckBedCenters();
        Check(garden.tabs.Length == 4, "Four actual source navigation entrances remain available.");
        Check(TouchBounds(focus.taskHitArea, true).height >= 44,
            "The compact Chronicle has at least 44 actual screen pixels of touch height.");
        foreach (var button in garden.tabs) CheckHit(button, "navigation " + button.name);
        CheckHit(garden.waterButton, "care: watering or draining");
        CheckHit(garden.harvestButton, "care: harvest or plant");
        CheckHit(garden.weatherButton, "weather");
        CheckHit(garden.journal.basketButton, "basket");

        garden.Status("QA: krótki komunikat o ogrodzie.");
        yield return new WaitForSecondsRealtime(.3f);
        Check(focus.StatusOpacity > .98f && !focus.IsStatusPersistent, "An ordinary QA message becomes visible.");
        CheckNoStatusHit();
        yield return new WaitForEndOfFrame(); Capture("Toast.png");
        yield return new WaitForSecondsRealtime(focus.messageSeconds + focus.fadeSeconds + .2f);
        Check(focus.StatusOpacity < .01f && garden.statusLabel.gameObject.activeInHierarchy,
            "After expiry the ordinary card is invisible while its authoritative Text stays active.");
        CheckNoStatusHit();
        yield return new WaitForEndOfFrame(); Capture("Ogrod.png");

        garden.Status("QA: Brakuje monet na nasiona.");
        yield return new WaitForSecondsRealtime(focus.messageSeconds + focus.fadeSeconds + .3f);
        Check(focus.IsStatusPersistent && focus.StatusOpacity > .98f,
            "A resource warning remains visible beyond the ordinary message lifetime.");
        CheckNoStatusHit();
        yield return new WaitForEndOfFrame(); Capture("Ostrzezenie.png");
        garden.Status("QA: krótki komunikat schowany na czas listu.");

        // Hit the expanded transparent area above the visible 44px card, using the
        // actual EventSystem target rather than invoking Button.onClick directly.
        Vector2 padded = ScreenPoint(focus.taskHitArea,
            new Vector2(focus.taskHitArea.rect.center.x, focus.taskHitArea.rect.yMax - 4));
        Click(focus.taskButton, padded);
        yield return new WaitForEndOfFrame();
        Check(garden.sheet.activeInHierarchy && garden.journal.ActiveTab == 3 && garden.journal.tasksRoot.activeInHierarchy,
            "A pointer in the expanded Chronicle touch area opens the real chapter drawer.");
        CheckHit(garden.tabs[0], "garden entrance while a drawer is open");
        for (int i = 1; i < garden.tabs.Length; i++) CheckHit(garden.tabs[i], "navigation " + garden.tabs[i].name + " while a drawer is open");
        CheckHit(garden.journal.basketButton, "basket while a drawer is open");
        CheckBlocked(garden.waterButton, "hidden care action under the drawer");
        CheckBlocked(garden.harvestButton, "hidden harvest action under the drawer");
        CheckBlocked(garden.weatherButton, "hidden weather action under the drawer");
        CheckBlocked(focus.taskButton, "hidden tracked-task card under the drawer");
        yield return new WaitForSecondsRealtime(focus.fadeSeconds + .05f);
        Check(focus.StatusOpacity < .01f, "An ordinary message is hidden while the drawer is open.");
        yield return new WaitForEndOfFrame(); Capture("Kronika.png");
        yield return new WaitForSecondsRealtime(focus.messageSeconds + .2f);
        Click(garden.tabs[0]);
        yield return new WaitForEndOfFrame();
        yield return new WaitForSecondsRealtime(.3f);
        Check(!garden.sheet.activeInHierarchy && focus.StatusOpacity > .98f,
            "Closing the drawer exposes the paused ordinary message instead of silently expiring it.");
        CheckHit(garden.waterButton, "care input restored after the drawer");
        CheckHit(garden.harvestButton, "harvest input restored after the drawer");
        CheckHit(garden.weatherButton, "weather input restored after the drawer");

        Click(garden.tabs[3]); yield return new WaitForEndOfFrame();
        var shop = garden.sheet.GetComponent<GardenSeedShop>();
        Check(shop && shop.IsOpen && shop.content.activeInHierarchy, "An actual pointer on Sklep opens the source seed shop.");
        Click(garden.tabs[0]); yield return new WaitForEndOfFrame();
        Click(garden.tabs[2]); yield return new WaitForEndOfFrame();
        Check(garden.journal.ActiveTab == 4 && garden.journal.orderRoot.activeInHierarchy,
            "An actual pointer on Okolica opens the source neighbor request.");
        Click(garden.tabs[0]); yield return new WaitForEndOfFrame();
        Click(garden.journal.basketButton); yield return new WaitForEndOfFrame();
        Check(garden.workshop.ActiveTab == 1 && garden.workshop.basketPage.activeInHierarchy,
            "An actual pointer on the original basket opens the real inventory drawer.");
        Click(garden.tabs[0]); yield return new WaitForEndOfFrame();

        int emptyBed = -1;
        for (int i = 6; i < garden.state.plants.Length; i++) if (!garden.state.plants[i].planted) { emptyBed = i; break; }
        Check(emptyBed >= 6, "The expanded QA layout includes a real empty added bed for selection UI.");
        garden.SelectBed(emptyBed); yield return new WaitForEndOfFrame();
        var change = garden.changeSpeciesButton;
        var changeHit = change ? change.transform.Find("Dotyk zmiany · 64") as RectTransform : null;
        Check(change && change.IsInteractable() && changeHit,
            "Selecting the new empty bed enables the existing species-change action with padded touch area.");
        Check(TouchBounds(changeHit, true).height >= 44,
            "Species change has at least 44 actual screen pixels of touch height.");
        Click(change, ScreenPoint(changeHit, new Vector2(changeHit.rect.center.x, changeHit.rect.yMax - 4)));
        yield return new WaitForEndOfFrame();
        Check(garden.workshop.ActiveTab == 5 && garden.workshop.plantingPage.activeInHierarchy,
            "A pointer in the species-change padding opens the existing planting drawer without buying seeds.");
        Click(garden.tabs[0]); garden.SelectBed(originalBed); yield return new WaitForEndOfFrame();

        Check(shadows.Length == 6, "Exactly six reused warm contact shadows exist.");
        foreach (var shadow in shadows)
        {
            var mesh = shadow.GetComponent<MeshFilter>().sharedMesh;
            var renderer = shadow.GetComponent<MeshRenderer>();
            Check(shadow.IsGrounded && shadow.enabled && renderer.enabled && mesh && mesh.vertexCount == 97 && mesh.triangles.Length == 480,
                "Actual contact mesh is enabled and grounded: " + shadow.name);
            Check(renderer.sortingOrder == -3990 && renderer.sharedMaterial == shadow.sharedMaterial &&
                shadow.tint.a > 0 && shadow.tint.a <= .2f,
                "Contact is below world objects with a shared low-opacity material: " + shadow.name);
        }
        garden.Status(""); yield return new WaitForSecondsRealtime(.2f);
        yield return new WaitForEndOfFrame(); shadowPixelsOn = Capture("Kontakt_on.png", true);
        foreach (var shadow in shadows) shadow.enabled = false;
        yield return new WaitForEndOfFrame(); shadowPixelsOff = Capture("Kontakt_off.png", true);
        int darker = CountDarkerContactPixels(shadowPixelsOn, shadowPixelsOff);
        foreach (var shadow in shadows) shadow.enabled = true;
        Check(darker >= 6, "Actual screen comparison finds " + darker + " darker contact sample pixels with shadows enabled (minimum 6).");
        Check(garden.state.coins == originalCoins, "UI evidence grants no currency and invokes no economic actions.");
        CheckSourceFlowers();
    }

    SourceFlower[] CaptureSourceFlowers()
    {
        if (garden.beds == null || garden.beds.Length < 6)
            throw new InvalidOperationException("The six original authored beds are required.");
        var result = new List<SourceFlower>();
        for (int i = 0; i < 6; i++)
            foreach (var flower in garden.beds[i].flowers)
                result.Add(new SourceFlower { renderer = flower, parent = flower.transform.parent,
                    position = flower.transform.localPosition, scale = flower.transform.localScale });
        if (result.Count != 36) throw new InvalidOperationException("The original six beds must retain 36 accepted flower instances.");
        return result.ToArray();
    }

    void CheckSourceFlowers()
    {
        var current = CaptureSourceFlowers();
        for (int i = 0; i < sourceFlowers.Length; i++)
        {
            var before = sourceFlowers[i]; var after = current[i];
            Check(before.renderer == after.renderer && before.parent == after.parent &&
                before.position == after.position && before.scale == after.scale,
                "Original flower instance/parent/local position/scale preserved during UI evidence: " + before.renderer.name + " [" + i + "].");
        }
        // NativeGarden owns the existing small wind rotation and crop phase selection.
        // Those live values are deliberately not mistaken for authored-art changes.
    }

    void CheckBedCenters()
    {
        int selectionBefore = garden.SelectedBed, actionsBefore = garden.CompletedActions;
        var safe = Screen.safeArea; var viewport = garden.gardenCamera.pixelRect;
        var area = Rect.MinMaxRect(Mathf.Max(safe.xMin, viewport.xMin), Mathf.Max(safe.yMin, viewport.yMin),
            Mathf.Min(safe.xMax, viewport.xMax), Mathf.Min(safe.yMax, viewport.yMax));
        for (int i = 0; i < garden.beds.Length; i++)
        {
            var bed = garden.beds[i];
            // This is the existing gameplay's bed-center target in NativeGarden.Update.
            // No pointer event, SelectBed, Save or economic callback is dispatched here.
            Vector3 world = bed.root.position + Vector3.up * .35f;
            Vector3 projected = garden.gardenCamera.WorldToScreenPoint(world);
            Vector2 screen = new Vector2(projected.x, projected.y);
            raycasts.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) {
                position = screen, button = PointerEventData.InputButton.Left, pointerId = -1
            }, raycasts);
            var hits = Physics2D.OverlapPointAll(world);
            var names = new List<string>(); Collider2D own = null;
            bool priorityClear = true;
            foreach (var hit in hits)
            {
                names.Add(hit.name + " [" + hit.GetEntityId() + "]");
                if (hit.transform.IsChildOf(bed.root)) own = hit;
                if ((garden.visitor && garden.visitor.gameObject.activeSelf && hit.transform.IsChildOf(garden.visitor)) ||
                    (garden.well && hit.transform.IsChildOf(garden.well)) ||
                    (garden.workshop && garden.workshop.display && garden.workshop.display.OwnsHit(hit.transform)))
                    priorityClear = false;
            }
            int nearest = -1; float distance = float.PositiveInfinity;
            for (int candidate = 0; candidate < garden.beds.Length; candidate++)
                if (Array.Exists(hits, h => h.transform.IsChildOf(garden.beds[candidate].root)))
                {
                    float d = ((Vector2)(garden.beds[candidate].root.position + Vector3.up * .35f - world)).sqrMagnitude;
                    if (d < distance) { nearest = candidate; distance = d; }
                }
            Vector2 min = Vector2.zero, max = Vector2.zero;
            if (own)
            {
                var bounds = own.bounds;
                Vector3 projectedMin = garden.gardenCamera.WorldToScreenPoint(bounds.min);
                Vector3 projectedMax = garden.gardenCamera.WorldToScreenPoint(bounds.max);
                min = Vector2.Min(projectedMin, projectedMax); max = Vector2.Max(projectedMin, projectedMax);
            }
            var record = new BedTouchEvidence {
                index = i, name = bed.root.name, screenCenter = screen, safeArea = safe, cameraViewport = viewport,
                gardenScreenArea = area, insideSafeArea = safe.Contains(screen), insideCamera = projected.z > 0 && viewport.Contains(screen),
                unobstructedUi = raycasts.Count == 0, firstUiHit = raycasts.Count == 0 ? "none" : raycasts[0].gameObject.name,
                ownCollider = own ? own.name : "none", colliderScreenMin = min, colliderScreenMax = max,
                ownColliderHit = own, worldPriorityClear = priorityClear, resolvedBed = nearest, physicsHits = names.ToArray()
            };
            bedTouches.Add(record);
        }
        // Keep all eight exact projected centers/collider bounds in the report even
        // when the first failing assertion stops the remaining presentation checks.
        foreach (var record in bedTouches)
        {
            string pixel = record.screenCenter.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "," +
                record.screenCenter.y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            Check(record.insideSafeArea && record.insideCamera && record.gardenScreenArea.Contains(record.screenCenter),
                "Bed " + record.index + " center at actual pixels (" + pixel + ") stays within garden viewport and Screen.safeArea; garden=" + record.gardenScreenArea + ".");
            Check(record.unobstructedUi, "Bed " + record.index + " center has no EventSystem UI obstruction; first=" + record.firstUiHit + ".");
            Check(record.ownColliderHit && record.worldPriorityClear && record.resolvedBed == record.index,
                "Physics2D bed " + record.index + " center resolves its own collider and source tap priority; collider=" + record.ownCollider + ", resolved=" + record.resolvedBed + ".");
        }
        Check(garden.SelectedBed == selectionBefore && garden.CompletedActions == actionsBefore,
            "All bed-center geometry/raycast checks dispatch no selection or gameplay actions.");
    }

    Camera UiCamera => garden.hud.renderMode == RenderMode.ScreenSpaceOverlay ? null : garden.hud.worldCamera;

    Vector2 ScreenPoint(RectTransform rect, Vector2 localPoint) =>
        RectTransformUtility.WorldToScreenPoint(UiCamera, rect.TransformPoint(localPoint));

    Rect TouchBounds(RectTransform rect, bool requireSafeArea)
    {
        rect.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity), max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < corners.Length; i++) { Vector2 p = RectTransformUtility.WorldToScreenPoint(UiCamera, corners[i]); min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        var bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        if (requireSafeArea)
        {
            var safe = Screen.safeArea;
            Check(bounds.xMin >= safe.xMin - 1 && bounds.xMax <= safe.xMax + 1 && bounds.yMin >= safe.yMin - 1 && bounds.yMax <= safe.yMax + 1,
                "Actual touch rect stays inside Screen.safeArea: " + rect.name + " at " + bounds);
        }
        return bounds;
    }

    UnityEngine.UI.Button ButtonAt(Vector2 point)
    {
        raycasts.Clear(); var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left, pointerId = -1 };
        EventSystem.current.RaycastAll(pointer, raycasts);
        return raycasts.Count > 0 ? raycasts[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() : null;
    }

    void CheckHit(UnityEngine.UI.Button button, string description)
    {
        Check(button && button.gameObject.activeInHierarchy, "Existing visible button: " + description);
        var rect = button.transform as RectTransform;
        var bounds = TouchBounds(rect, true);
        Check(bounds.height >= 44, "At least 44 actual screen pixels of touch height: " + description);
        Check(ButtonAt(ScreenPoint(rect, rect.rect.center)) == button,
            "EventSystem's first real screen hit reaches " + description + ".");
    }

    void CheckBlocked(UnityEngine.UI.Button button, string description)
    {
        var rect = button.transform as RectTransform;
        Check(ButtonAt(ScreenPoint(rect, rect.rect.center)) != button,
            "EventSystem cannot reach " + description + ".");
    }

    void CheckNoStatusHit()
    {
        ButtonAt(ScreenPoint(focus.statusCard, focus.statusCard.rect.center));
        bool blocked = false;
        foreach (var hit in raycasts) if (hit.gameObject.transform.IsChildOf(focus.statusCard)) blocked = true;
        Check(!blocked, "The actual EventSystem raycast ignores the active status card.");
    }

    void Click(UnityEngine.UI.Button button) => Click(button, ScreenPoint(button.transform as RectTransform, (button.transform as RectTransform).rect.center));

    void Click(UnityEngine.UI.Button button, Vector2 point)
    {
        Check(button && button.IsInteractable() && ButtonAt(point) == button,
            "Real pointer can press " + (button ? button.name : "missing button") + " at " + point + ".");
        var hit = raycasts[0];
        var pointer = new PointerEventData(EventSystem.current) {
            position = point, pressPosition = point, button = PointerEventData.InputButton.Left, pointerId = -1,
            pointerCurrentRaycast = hit, pointerPressRaycast = hit, eligibleForClick = true, clickCount = 1, clickTime = Time.unscaledTime
        };
        var pressed = ExecuteEvents.ExecuteHierarchy(hit.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        if (!pressed) pressed = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject);
        pointer.pointerPress = pressed; pointer.rawPointerPress = hit.gameObject;
        ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
        var clicked = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject);
        Check(clicked == button.gameObject && clicked == pressed, "Pointer-down and pointer-click resolve the same source button: " + button.name);
        ExecuteEvents.Execute(clicked, pointer, ExecuteEvents.pointerClickHandler);
        pointer.eligibleForClick = false; pointer.pointerPress = null; pointer.rawPointerPress = null;
    }

    Color32[] Capture(string name, bool retainPixels = false)
    {
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            Check(texture && texture.width == Screen.width && texture.height == Screen.height,
                "Screenshot captures actual viewport dimensions: " + name);
            File.WriteAllBytes(Path.Combine(outputDirectory, name), texture.EncodeToPNG());
            return retainPixels ? texture.GetPixels32() : null;
        }
        finally { if (texture) Destroy(texture); }
    }

    int CountDarkerContactPixels(Color32[] on, Color32[] off)
    {
        int darker = 0;
        foreach (var shadow in shadows)
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI * 2 / 32;
                Vector3 point = shadow.groundTarget.position + new Vector3(shadow.offset.x + Mathf.Cos(a) * shadow.size.x * .35f,
                    shadow.offset.y + Mathf.Sin(a) * shadow.size.y * .35f, 0);
                Vector3 screen = garden.gardenCamera.WorldToScreenPoint(point);
                int x = Mathf.RoundToInt(screen.x), y = Mathf.RoundToInt(screen.y);
                if (x < 0 || x >= Screen.width || y < 0 || y >= Screen.height) continue;
                int index = y * Screen.width + x;
                float luminanceOn = on[index].r * .2126f + on[index].g * .7152f + on[index].b * .0722f;
                float luminanceOff = off[index].r * .2126f + off[index].g * .7152f + off[index].b * .0722f;
                if (luminanceOff - luminanceOn > .8f) darker++;
            }
        return darker;
    }

    static string HashProfileFamily(string path)
    {
        var parts = new List<string>();
        using (var hash = SHA256.Create())
            foreach (string suffix in new[] { "", ".bak", ".tmp" })
                parts.Add(suffix + ":" + (File.Exists(path + suffix) ? BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path + suffix))).Replace("-", "") : "absent"));
        return string.Join("|", parts);
    }

    void RestorePresentation()
    {
        if (restored) return;
        restored = true;
        if (shadows != null) for (int i = 0; i < shadows.Length; i++) if (shadows[i]) shadows[i].enabled = shadowEnabled[i];
        if (garden) { garden.CloseSheet(); garden.SelectBed(originalBed); garden.Status(originalStatus); }
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(originalSelectedUi);
        shadowPixelsOn = shadowPixelsOff = null;
    }

    void OnDisable()
    {
        if (!running) return;
        StopAllCoroutines(); RestorePresentation(); running = false;
        if (!Finished) { Failure = "Visual focus evidence was interrupted before completion."; Passed = false; }
    }
}
