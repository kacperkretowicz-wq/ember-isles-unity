using UnityEngine;

// Records the source projection's conversion after the Director's measured rescale.
public sealed class CozyWorldLayout : MonoBehaviour
{
    public Transform world;
    public bool normalized;
    public bool pathsNormalized;
    public float sourceToWorldScale=1;
    public float bedVisualScale=1;
}
