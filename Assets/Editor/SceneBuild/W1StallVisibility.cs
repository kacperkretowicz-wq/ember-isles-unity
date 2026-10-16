using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Ember.SceneBuild
{
    // Actual Camera.Render comparison: isolate the stall, then check every opaque
    // screen pixel against the complete scene. Bounding boxes alone are insufficient
    // for a diagonal roof. The negative test restores the old, obscured position.
    public static class W1StallVisibility
    {
        public sealed class Result
        {
            public int opaquePixels,obscuredPixels;
            public float visibleFraction;
            public bool inFrame;
            public bool Pass=>inFrame&&opaquePixels>100&&obscuredPixels==0;
        }

        public static Result Measure(BuildResult built,AssetRegistry registry,Camera camera,Texture2D full,string isolatedPath=null,string objectId="G03")
        {
            var stall=built.Objects.Single(o=>o.Id==objectId);
            var entry=registry.Get(stall.RegistryId);
            var visual=built.Root.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.transform.parent.name==objectId&&s.name=="Visuals");
            var others=built.Root.GetComponentsInChildren<Renderer>().Where(r=>r!=visual&&r.enabled).ToArray();
            var target=RenderTexture.GetTemporary(full.width,full.height,24,RenderTextureFormat.ARGB32);
            var active=RenderTexture.active;var previous=camera.targetTexture;
            var isolated=new Texture2D(full.width,full.height,TextureFormat.RGB24,false);
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                foreach(var r in others) r.enabled=false;
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                isolated.ReadPixels(new Rect(0,0,full.width,full.height),0,0);isolated.Apply();
                if(isolatedPath!=null) File.WriteAllBytes(isolatedPath,isolated.EncodeToPNG());
                source.LoadImage(File.ReadAllBytes(entry.Sprite));
                float upp=(float)registry.UnitsPerPixel(entry);
                var origin=stall.Anchor-new Vector2((float)entry.PivotX*source.width,(float)entry.PivotY*source.height)*upp;
                var lo=camera.WorldToViewportPoint(stall.Visual.min);var hi=camera.WorldToViewportPoint(stall.Visual.max);
                var result=new Result { inFrame=lo.x>=0&&hi.x<=1&&lo.y>=0&&hi.y<=1 };
                var actual=full.GetPixels32();var expected=isolated.GetPixels32();
                for(int y=Mathf.Max(0,Mathf.FloorToInt(lo.y*full.height));y<Mathf.Min(full.height,Mathf.CeilToInt(hi.y*full.height));y++)
                for(int x=Mathf.Max(0,Mathf.FloorToInt(lo.x*full.width));x<Mathf.Min(full.width,Mathf.CeilToInt(hi.x*full.width));x++)
                {
                    var world=camera.ViewportToWorldPoint(new Vector3((x+.5f)/full.width,(y+.5f)/full.height,10));
                    float u=(world.x-origin.x)/(source.width*upp),v=(world.y-origin.y)/(source.height*upp);
                    // Keep one source pixel inside the opaque core to exclude filtered silhouettes.
                    float du=1f/source.width,dv=1f/source.height;
                    if(u<du||u>1-du||v<dv||v>1-dv||source.GetPixelBilinear(u,v).a<.999f||
                       source.GetPixelBilinear(u-du,v).a<.999f||source.GetPixelBilinear(u+du,v).a<.999f||
                       source.GetPixelBilinear(u,v-dv).a<.999f||source.GetPixelBilinear(u,v+dv).a<.999f) continue;
                    result.opaquePixels++;
                    int i=y*full.width+x;var a=actual[i];var b=expected[i];
                    if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>6) result.obscuredPixels++;
                }
                result.visibleFraction=result.opaquePixels==0?0:1-result.obscuredPixels/(float)result.opaquePixels;
                return result;
            }
            finally
            {
                foreach(var r in others) if(r) r.enabled=true;
                camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(isolated);
            }
        }
    }
}
