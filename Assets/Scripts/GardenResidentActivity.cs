using UnityEngine;

/// <summary>
/// Basia observes the real tabletop bouquets. This component drives presentation
/// only: it never creates, removes, claims or rewards a bouquet, and never saves.
/// The native Animator owns every joint pose and its return to the idle stance.
/// </summary>
[DisallowMultipleComponent]
public sealed class GardenResidentActivity : MonoBehaviour
{
    public Animator animator;
    public GardenBouquetDisplay display;
    [Min(.2f)] public float firstReactionDelay = 1.15f;
    [Min(8f)] public float repeatDelay = 24f;

    static readonly int Arrange = Animator.StringToHash("ArrangeBouquet");
    static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    static readonly int ActivityState = Animator.StringToHash("Base Layer.ArrangeBouquet");

    GardenBouquets subscribed;
    float nextInspection, nextActivity, lastActivityProgress;
    int observedFirst, observedSecond;
    bool wasVisible, configurationValid, started, wasArranging;

    public GardenResidentSchedule Schedule { get; private set; }

    public int StartedActivities { get; private set; }
    public int CompletedActivities { get; private set; }
    public int InterruptedActivities { get; private set; }
    public bool IsArranging => animator && animator.isActiveAndEnabled &&
        animator.GetCurrentAnimatorStateInfo(0).fullPathHash == ActivityState;
    public bool HasDisplayedBouquet => display && display.isActiveAndEnabled && display.VisibleCount > 0;

    void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();
        configurationValid = animator && animator.runtimeAnimatorController && display;
        if (!configurationValid) return;
        Schedule = gameObject.AddComponent<GardenResidentSchedule>();
        Schedule.Configure(this, display.transform, () => HasDisplayedBouquet,
            () => IsArranging || animator.IsInTransition(0), RequestArrangement, CancelArrangement, 7, () => Time.time >= nextActivity);
        configurationValid = false;
        foreach (var parameter in animator.parameters)
            if (parameter.nameHash == Arrange && parameter.type == AnimatorControllerParameterType.Trigger)
                configurationValid = true;
        if (!configurationValid)
            Debug.LogWarning("Basia's bouquet activity requires the installed ArrangeBouquet Animator trigger.", this);
    }

    void OnEnable()
    {
        if (Schedule) Schedule.Resume(firstReactionDelay);
        Subscribe();
        nextInspection = 0;
        nextActivity = Time.time + firstReactionDelay;
        wasVisible = wasArranging = false;
        observedFirst = observedSecond = 0;
        if (started && configurationValid && animator.isActiveAndEnabled)
        {
            animator.ResetTrigger(Arrange);
            animator.Play(Idle, 0, 0);
        }
    }

    void Start() { started = true; nextInspection = 0; }

    void Subscribe()
    {
        var backend = display ? display.bouquets : null;
        if (subscribed == backend) return;
        if (subscribed) subscribed.Changed -= DisplayChanged;
        subscribed = backend;
        if (subscribed) subscribed.Changed += DisplayChanged;
    }

    void DisplayChanged() => nextInspection = 0;

    void OnDisable()
    {
        if (Schedule) Schedule.Suspend();
        if (subscribed) subscribed.Changed -= DisplayChanged;
        subscribed = null;
        if (configurationValid && animator && animator.isActiveAndEnabled)
        {
            animator.ResetTrigger(Arrange);
            animator.Play(Idle, 0, 0);
        }
        wasArranging = false;
    }

    void Update()
    {
        if (!configurationValid || !animator.isActiveAndEnabled) return;
        bool arranging = IsArranging;
        if (arranging && !wasArranging) StartedActivities++;
        if (arranging) lastActivityProgress = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        if (!arranging && wasArranging)
        {
            if (lastActivityProgress >= .94f && HasDisplayedBouquet) CompletedActivities++;
            else InterruptedActivities++;
        }
        wasArranging = arranging;

        if (Time.time >= nextInspection)
        {
            // Reading raw IDs avoids the backend's Ensure/normalization mutations.
            // VisibleCount proves the installed display actually renders the entry.
            Subscribe();
            var entries = display && display.bouquets && display.bouquets.garden && display.bouquets.garden.state != null
                ? display.bouquets.garden.state.bouquets?.displayPending : null;
            int first = entries != null && entries.Length > 0 && entries[0] != null ? entries[0].id : 0;
            int second = entries != null && entries.Length > 1 && entries[1] != null ? entries[1].id : 0;
            bool visible = HasDisplayedBouquet;
            if (visible && (!wasVisible || first != observedFirst || second != observedSecond))
                nextActivity = Time.time + firstReactionDelay;
            if (!visible && wasVisible)
            {
                animator.ResetTrigger(Arrange);
                if (arranging) animator.CrossFadeInFixedTime(Idle, .22f, 0);
            }
            wasVisible = visible;
            observedFirst = first; observedSecond = second;
            nextInspection = Time.time + .3f;
        }

        if (!Schedule && wasVisible && Time.time >= nextActivity && !animator.IsInTransition(0) &&
            animator.GetCurrentAnimatorStateInfo(0).fullPathHash == Idle)
            RequestArrangement();
    }

    void CancelArrangement()
    {
        if (!animator || !animator.isActiveAndEnabled) return;
        animator.ResetTrigger(Arrange);
        if (IsArranging) animator.CrossFadeInFixedTime(Idle, .22f, 0);
    }

    /// <summary>Presentation request for an already visible bouquet; no game-state change.</summary>
    public bool RequestArrangement()
    {
        if (!configurationValid || !animator.isActiveAndEnabled || !HasDisplayedBouquet) return false;
        if (animator.IsInTransition(0) || animator.GetCurrentAnimatorStateInfo(0).fullPathHash != Idle) return false;
        if (Schedule && !Schedule.TryBeginRequest()) return false;
        animator.SetTrigger(Arrange);
        nextActivity = Time.time + Mathf.Max(8f, repeatDelay);
        return true;
    }
}
