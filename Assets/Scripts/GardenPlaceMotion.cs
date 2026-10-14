using UnityEngine;

// Loops a child only. The place root stays on the ground.
public class GardenPlaceMotion : MonoBehaviour
{
    public Transform moving;
    public float swayDegrees = 3.4f;
    public float scaleAmount = 0.12f;
    public float period = 3.2f;
    Quaternion restRotation;
    Vector3 restScale;

    void Awake()
    {
        if (!moving) moving = transform;
        restRotation = moving.localRotation;
        restScale = moving.localScale;
    }

    void Update() => ApplyAt(Time.time);

    public void ApplyAt(float time)
    {
        if (!moving) moving = transform;
        if (restScale == Vector3.zero) Awake();
        float wave = Mathf.Sin(time * (Mathf.PI * 2f / Mathf.Max(0.2f, period)));
        moving.localRotation = restRotation * Quaternion.Euler(0f, 0f, wave * swayDegrees);
        moving.localScale = restScale * (1f + wave * scaleAmount);
    }
}
