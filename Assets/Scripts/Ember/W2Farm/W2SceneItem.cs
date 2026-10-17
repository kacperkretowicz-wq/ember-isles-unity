using UnityEngine;

namespace Ember.W2Farm
{
    public sealed class W2SceneItem : MonoBehaviour
    {
        public string id, kind, registryId, sourceGuid, landscapeGroup, sourceAsset;
        public Rect footprint;
        public bool locked, protectedObject;
        public SpriteRenderer visual, contactShadow;
        // A small baked numeral on the W4 board; excluded from grass coverage.
        public SpriteRenderer levelNumber;
        public int proposedLevel, removalCost, removalSeconds, removalDay, removalXp;
        public string removalKind, removalMaterial;
        public SpriteRenderer removalBadge;
        public Vector2 shadowContact, shadowCast;
        public float shadowDarkening;
    }
}
