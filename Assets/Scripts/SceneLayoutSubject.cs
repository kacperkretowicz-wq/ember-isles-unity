using UnityEngine;

// Authored physical meaning, independent of any particular card or scene name.
public sealed class SceneLayoutSubject : MonoBehaviour
{
    public enum Kind { Character, Building, Furniture, Bed, Stall, Unlock, Fence, Path, Ground, Goods, Tool }
    public Kind kind;
    public string planSource;
    public bool interactive;
    public bool requiredInStartFrame;
    public Vector2 groundLocal;
    public Vector2 approachLocal;
    public GardenContactShadow contactShadow;
    public Transform supportedBy;
    public Vector2 Ground => transform.TransformPoint(groundLocal);
    public Vector2 Approach => transform.TransformPoint(approachLocal);
}
