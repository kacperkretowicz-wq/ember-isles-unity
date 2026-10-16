using UnityEngine;

/// <summary>Single pointer arbitration shared by touch and mouse. No gameplay commits here.</summary>
public sealed class GardenGestureState
{
    public enum Phase { Idle, Pending, Pan, Selecting, Cancelled }
    public Phase Current { get; private set; }
    public bool Tap { get; private set; }
    public Vector2 Start { get; private set; }
    public Vector2 Last { get; private set; }
    public Vector2 Delta { get; private set; }
    float began, threshold;
    public static float PixelsPerDp(float dpi) => dpi > 0 && float.IsFinite(dpi) ? dpi / 160f : 1;
    public void Begin(Vector2 position, float now, float dpi, bool blocked)
    {
        Start = Last = position; began = now; threshold = 12 * PixelsPerDp(dpi);
        Tap = false; Current = blocked ? Phase.Cancelled : Phase.Pending;
    }
    public void Move(Vector2 position, float now, bool blocked)
    {
        Delta = position - Last; Last = position;
        if (blocked) { Cancel(); return; }
        if (Current != Phase.Pending) return;
        // Movement wins when the threshold is crossed before the hold was observed.
        if (Vector2.Distance(position, Start) > threshold) Current = Phase.Pan;
        else if (now - began >= .350f) Current = Phase.Selecting;
    }
    public void End(Vector2 position, float now, bool blocked)
    {
        Move(position, now, blocked); Tap = Current == Phase.Pending;
        Current = Phase.Idle;
    }
    public void Cancel() { Tap = false; Current = Phase.Cancelled; }
}
