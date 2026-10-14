using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(SortingGroup))]
public sealed class CozyWorldDepth : MonoBehaviour
{
    public float footOffset;
    SortingGroup group;
    void Awake(){group=GetComponent<SortingGroup>();Refresh();}
    void LateUpdate()=>Refresh();
    public void Refresh(){if(!group)group=GetComponent<SortingGroup>();group.sortingOrder=5000-Mathf.RoundToInt((transform.position.y+footOffset)/Mathf.Sin(.72f)*100);}
}
