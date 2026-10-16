using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ember.SceneBuild
{
    public static class W1StartComposition
    {
        public const string PlanPath="Tools/SceneLoop/Composition/w1-r8.plan.json";
        public const string RegistryPath="Tools/SceneLoop/Composition/w1-r8.registry.json";
        public const float HouseTopFraction=.202f;
        public const float StallOpacity=.265f;
        public static readonly Vector2 StallAnchor=new Vector2(-1.6f,-6.76f);
        public static void Configure(PlanBuildOptions options)
        {
            options.AnchorOverride["G03"]=StallAnchor;
            options.ShadowAlphaOverride["G03"]=StallOpacity;
            options.StallContactProfile=true;
            options.ReviewArtwork=true;
        }
        public static (Vector2 center,float size) Frame(List<BuiltObject> required,float margin)
        {
            var house=required.Single(o=>o.Id=="G01");
            float size=house.Visual.size.x*W1LoopRunner.Height/(2*W1LoopRunner.MockupHouseWidthPx);
            // Every interactive original must fit, including the left corner of A05.
            // Decorations do not pull the camera away from the playable garden.
            var bounds=house.Visual;
            foreach(var o in required) bounds.Encapsulate(o.Visual);
            float left=bounds.min.x, right=bounds.max.x;
            float horizontalMargin=Mathf.Min(margin,.06f);
            size=Mathf.Max(size,(right-left+2*horizontalMargin)*W1LoopRunner.Height/(2*W1LoopRunner.Width));
            float band=1-W1LoopRunner.SafeTop-W1LoopRunner.SafeBottom;
            size=Mathf.Max(size,(bounds.size.y+2*horizontalMargin)/(2*band));
            float low=bounds.max.y+horizontalMargin-size+2*size*W1LoopRunner.SafeTop;
            float high=bounds.min.y-horizontalMargin+size-2*size*W1LoopRunner.SafeBottom;
            float preferred=house.Visual.max.y+(HouseTopFraction-.5f)*size*2;
            return (new Vector2((left+right)/2,Mathf.Clamp(preferred,low,high)),size);
        }
    }
}
