using Ember.Quality.DepthRule;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Ember.SceneBuild
{
    // One connected surface, with the complete existing stone texture projected onto the ground.
    // UVs share the plan grid: junctions never restart the pattern or stack raised tile borders.
    public static class W1PathSurface
    {
        public const string Source="Assets/ImportedEmber/stone.png";
        public static void Draw(Transform parent,Grid grid,IEnumerable<(Point,Point,double)> segments)
        {
            var paths=segments.ToArray();
            var degree=new Dictionary<Point,int>();
            foreach(var s in paths)
                foreach(var p in new[]{s.Item1,s.Item2}) degree[p]=degree.TryGetValue(p,out var n)?n+1:1;
            var strips=paths.Select(s=>
            {
                double dx=s.Item2.X-s.Item1.X,dy=s.Item2.Y-s.Item1.Y,len=s.Item1.Distance(s.Item2),hw=s.Item3/2;
                return (a:s.Item1,ux:dx/len,uy:dy/len,len,hw,ea:degree[s.Item1]>1?hw:0,eb:degree[s.Item2]>1?hw:0);
            }).ToArray();
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            source.LoadImage(File.ReadAllBytes(Source));
            const int w=2048,h=1536;const float x0=-13,y0=-17,spanX=26,spanY=19.5f;
            var pixels=new Color32[w*h];var stones=source.GetPixels32();
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                double wx=x0+(x+.5)*spanX/w,wy=y0+(y+.5)*spanY/h;
                double px=wx/grid.Width-wy/grid.Height,py=-wx/grid.Width-wy/grid.Height;
                double distance=9e9;
                foreach(var s in strips)
                {
                    double dx=px-s.a.X,dy=py-s.a.Y,t=dx*s.ux+dy*s.uy,v=Math.Abs(-dx*s.uy+dy*s.ux);
                    distance=Math.Min(distance,Math.Max(v-s.hw,Math.Max(-s.ea-t,t-s.len-s.eb)));
                }
                if(distance>.016) continue;
                // Repeat every 2.4 tiles, approximately two or three irregular stones across the path.
                double u=px/2.4,vv=py/2.4;
                int tx=(int)((u-Math.Floor(u))*source.width),ty=(int)((vv-Math.Floor(vv))*source.height);
                Color c=stones[ty*source.width+tx];
                float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.045f,0,(float)distance));
                c=Color.Lerp(c,new Color(.57f,.46f,.34f),edge*.4f);
                c.a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.008f,.016f,(float)distance));
                pixels[y*w+x]=c;
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);texture.Apply();
            var go=new GameObject("Illustrated path surface",typeof(SpriteRenderer));go.transform.SetParent(parent,false);
            go.transform.position=new Vector3(x0+spanX/2,y0+spanY/2,0);
            go.transform.localScale=Vector3.one*(spanX/w*100);
            var sr=go.GetComponent<SpriteRenderer>();sr.sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            SceneDepth.Ground(sr,PlanSceneBuilder.PathOrder);UnityEngine.Object.DestroyImmediate(source);
        }
        // Warm neutral stone and the historical warm paving both differ from green grass.
        public static bool Matches(Color c)=>c.r>=c.g*.99f&&c.g>=c.b*.94f&&c.r>.4f;
    }
}
