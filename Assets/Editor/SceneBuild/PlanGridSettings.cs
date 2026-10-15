using UnityEngine;
namespace Ember.SceneBuild
{
    [CreateAssetMenu(menuName="Ember/Plan Scene/Grid")]
    public sealed class PlanGridSettings : ScriptableObject
    {
        public float tileWidth=1, tileHeight=.5f;
        public Vector2 origin;
        public bool calibrated;
        public Grid ToGrid()
        {
            if(tileWidth<=0||tileHeight<=0) throw new System.ArgumentException("Grid dimensions must be positive");
            return new Grid { Width=tileWidth,Height=tileHeight,OriginX=origin.x,OriginY=origin.y };
        }
    }
}
