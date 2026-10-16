using Ember.Quality.DepthRule;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Ember.SceneBuild
{
    // Rasterize the connected brush once. The original paving's surface colours/texture supply the
    // road, without repeatedly drawing its raised outside bevel on top of neighboring pavers.
    public static class W1PathSurface
    {
        public const string Source="Assets/ImportedEmber/decorations_path_default.png";
        public static void Draw(Transform parent,Grid grid,IEnumerable<(Point,Point,double)> segments)
        {
            var paths=segments.ToArray();
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);source.LoadImage(File.ReadAllBytes(Source));
            const int w=2048,h=1536;const float x0=-13,y0=-17,spanX=26,spanY=19.5f;
            var pixels=new Color32[w*h];var surface=source.GetPixels();
            var center=source.GetPixel(source.width/2,source.height/2);
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                double wx=x0+(x+.5)*spanX/w,wy=y0+(y+.5)*spanY/h;
                double px=wx/grid.Width-wy/grid.Height,py=-wx/grid.Width-wy/grid.Height;
                double best=9e9;
                foreach(var s in paths)
                {
                    double dx=s.Item2.X-s.Item1.X,dy=s.Item2.Y-s.Item1.Y;
                    double t=Math.Max(0,Math.Min(1,((px-s.Item1.X)*dx+(py-s.Item1.Y)*dy)/(dx*dx+dy*dy)));
                    double ax=px-s.Item1.X-t*dx,ay=py-s.Item1.Y-t*dy;
                    best=Math.Min(best,Math.Sqrt(ax*ax+ay*ay)/(s.Item3*.5));
                }
                if(best>1.04) continue;
                int tx=source.width/3+(x%Math.Max(1,source.width/3)),ty=source.height/2+(y%5)-2;
                var c=surface[ty*source.width+tx];if(c.a<.9f)c=center;
                c=Color.Lerp(center,c,.3f);c=Color.Lerp(c,new Color(1,.94f,.79f),.2f);
                float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,1,(float)best));
                c=Color.Lerp(c,new Color(.63f,.47f,.30f),edge*.35f);
                c.a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.96f,1.04f,(float)best));pixels[y*w+x]=c;
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);texture.Apply();
            var go=new GameObject("Illustrated path surface",typeof(SpriteRenderer));go.transform.SetParent(parent,false);
            go.transform.position=new Vector3(x0+spanX/2,y0+spanY/2,0);
            go.transform.localScale=Vector3.one*(spanX/w*100);
            var sr=go.GetComponent<SpriteRenderer>();sr.sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            SceneDepth.Ground(sr,PlanSceneBuilder.PathOrder);UnityEngine.Object.DestroyImmediate(source);
        }
        public static bool Matches(Color c)=>c.r>c.g*1.06f&&c.g>c.b*1.12f&&c.r>.34f;
    }
}
