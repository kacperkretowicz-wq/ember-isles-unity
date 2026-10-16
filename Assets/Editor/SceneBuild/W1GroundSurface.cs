using UnityEngine;
using Newtonsoft.Json.Linq;
using Ember.Quality.DepthRule;

namespace Ember.SceneBuild
{
    // One continuous ground material. No raised grass plates, source edits or extra shadows.
    public static class W1GroundSurface
    {
        public static void Add(Transform parent,AssetRegistry registry)
        {
            var grass=registry.Entries.Find(e=>e.Role=="teren");
            if(grass?.Style?["wariacja_r8"]?.Value<bool>()!=true)return;
            const int width=1024,height=768;const float spanX=30,spanY=22;
            var inside=AssetRegistry.ParseColor(grass.StyleText("kolor","#B0CA83"));
            var outside=AssetRegistry.ParseColor(grass.StyleText("kolor_poza","#A8C17E"));
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false) { name="W1-r8 continuous meadow",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear };
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                float wx=(x/(float)(width-1)-.5f)*spanX,wy=(y/(float)(height-1)-.5f)*spanY-8.45f;
                float gx=wx-wy/.65f,gy=-wx-wy/.65f;
                var c=gx>=0&&gx<=20&&gy>=0&&gy<=20?inside:outside;
                float n=Mathf.Sin(wx*.83f+Mathf.Sin(wy*.54f))*Mathf.Cos(wy*.77f+wx*.31f);
                // <=5 levels: subtle warm mottling, still counted as empty grass by QA.
                int delta=Mathf.RoundToInt(n*4);
                uint seed=unchecked((uint)(x*374761393+y*668265263));seed=(seed^(seed>>13))*1274126177u;
                int tuft=(seed%521<3&&x%3==0)?-5:0;
                pixels[y*width+x]=new Color32((byte)Mathf.Clamp((float)c[0]*255+delta+tuft,0,255),
                    (byte)Mathf.Clamp((float)c[1]*255+delta+tuft,0,255),(byte)Mathf.Clamp((float)c[2]*255+delta*.6f+tuft,0,255),255);
            }
            texture.SetPixels32(pixels);texture.Apply();
            var go=new GameObject("Continuous meadow surface",typeof(SpriteRenderer));go.transform.SetParent(parent,false);
            var sr=go.GetComponent<SpriteRenderer>();sr.sprite=Sprite.Create(texture,new Rect(0,0,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            go.transform.position=new Vector3(0,-8.45f,0);go.transform.localScale=new Vector3(spanX*100/width,spanY*100/height,1);
            SceneDepth.Ground(sr,PlanSceneBuilder.GroundOrder+1);
        }
    }
}
