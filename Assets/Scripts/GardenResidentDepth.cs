using UnityEngine;
using UnityEngine.Rendering;

// Keep the cutout parts together while sorting the resident by her foot position.
[RequireComponent(typeof(SortingGroup))]
public class GardenResidentDepth : MonoBehaviour
{
    SortingGroup group;
    public float footOffset;
    void Awake(){group=GetComponent<SortingGroup>();}
    void LateUpdate(){group.sortingOrder=5000-Mathf.RoundToInt((transform.position.y+footOffset)/Mathf.Sin(.72f)*100)+15;}
}
