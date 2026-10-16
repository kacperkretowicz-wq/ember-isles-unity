using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ember.SceneBuild
{
    public static class W1StartComposition
    {
        public const string PlanPath="Tools/SceneLoop/Composition/w1-r6.plan.json";
        public const string RegistryPath="Tools/SceneLoop/Composition/w1-r6.registry.json";
        public const float HouseTopFraction=.202f;
        public const float StallOpacity=.265f;
        public static readonly Vector2 StallAnchor=new Vector2(4.04f,-4.576f);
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
            var stall=required.Single(o=>o.Id=="G03");
            // Both complete originals need a small horizontal breathing space.
            // Fit their measured alpha bounds; the house remains within the existing
            // 0.98..1.02 mockup-scale gate (about 765 px rather than clipping an edge).
            float left=Mathf.Min(house.Visual.min.x,stall.Visual.min.x);
            float right=Mathf.Max(house.Visual.max.x,stall.Visual.max.x);
            float horizontalMargin=Mathf.Min(margin,.06f);
            size=Mathf.Max(size,(right-left+2*horizontalMargin)*W1LoopRunner.Height/(2*W1LoopRunner.Width));
            return (new Vector2((left+right)/2,house.Visual.max.y+(HouseTopFraction-.5f)*size*2),size);
        }
    }
}
