using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ember.SceneBuild
{
    public static class W1StartComposition
    {
        public const string PlanPath="Tools/SceneLoop/Composition/w1-r4.plan.json";
        public const string RegistryPath="Tools/SceneLoop/Composition/w1-r4.registry.json";
        public const float HouseTopFraction=.202f;
        public const float StallOpacity=.265f;
        public static readonly Vector2 StallAnchor=new Vector2(-1.1f,-6.565f);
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
            return (new Vector2(.95f,house.Visual.max.y+(HouseTopFraction-.5f)*size*2),size);
        }
    }
}
