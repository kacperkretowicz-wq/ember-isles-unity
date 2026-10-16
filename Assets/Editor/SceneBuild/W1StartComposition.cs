using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ember.SceneBuild
{
    // W1-r2 preview composition. The approved map and path graph remain read-only inputs.
    public static class W1StartComposition
    {
        public const float HouseTopFraction=.215f;
        public const float StallOpacity=.27f;
        public static readonly Vector2 StallAnchor=new Vector2(-.95f,-7.05f);

        public static void Configure(PlanBuildOptions options)
        {
            options.AnchorOverride["G03"]=StallAnchor;
            options.ShadowAlphaOverride["G03"]=StallOpacity;
            options.StallContactProfile=true;
        }

        public static (Vector2 center,float size) Frame(List<BuiltObject> required,float margin)
        {
            var house=required.Single(o=>o.Id=="G01");
            var bounds=required[0].Visual; foreach(var o in required.Skip(1)) bounds.Encapsulate(o.Visual);
            float aspect=W1LoopRunner.Width/(float)W1LoopRunner.Height;
            float size=house.Visual.size.x*W1LoopRunner.Height/(2*W1LoopRunner.MockupHouseWidthPx);
            var center=new Vector2(bounds.center.x,house.Visual.max.y+(HouseTopFraction-.5f)*size*2);
            float left=center.x-size*aspect,right=center.x+size*aspect;
            float bottom=center.y-size+2*size*W1LoopRunner.SafeBottom,top=center.y+size-2*size*W1LoopRunner.SafeTop;
            if(bounds.min.x<left+margin||bounds.max.x>right-margin||bounds.min.y<bottom+margin||bounds.max.y>top-margin)
                throw new InvalidOperationException("W1-r2 composition no longer fits the measured required bounds; review numbers before rendering.");
            return (center,size);
        }
    }
}
