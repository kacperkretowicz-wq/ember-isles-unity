using UnityEngine;

namespace Ember.W2Farm
{
    // Isolated construction preview. No save, economy, input or production hooks.
    [ExecuteAlways]
    public sealed class W2FarmRoot : MonoBehaviour
    {
        public string sourcePlanSha256, compositionSha256;
        public int seed;
        public bool geometryPreview = true;
        public Camera phoneCamera;

        // Camera's per-instance transparency sort settings (and aspect) are not
        // serialized by Unity. Restore them for scene/prefab loads, also in EditMode.
        void OnEnable()=>ConfigurePhoneCamera();
        public void ConfigurePhoneCamera()
        {
            if(!phoneCamera)return;
            phoneCamera.transparencySortMode=TransparencySortMode.CustomAxis;
            phoneCamera.transparencySortAxis=Vector3.up;
            phoneCamera.aspect=1080f/2340;
        }
    }
}
