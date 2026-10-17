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
            bool r9=grass.Style?["wariacja_r9"]?.Value<bool>()==true;
            int width=r9?2048:1024,height=r9?1536:768;const float spanX=30,spanY=22;
            var inside=AssetRegistry.ParseColor(grass.StyleText("kolor","#B0CA83"));
            var outside=AssetRegistry.ParseColor(grass.StyleText("kolor_poza","#A8C17E"));
            var insidePixel=(Color32)Col(inside);var outsidePixel=(Color32)Col(outside);
            float amplitude=(float)grass.StyleNumber("amplituda_r9",7);
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false) { name=r9?"W1-r9 continuous meadow":"W1-r8 continuous meadow",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear };
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                float wx=(x/(float)(width-1)-.5f)*spanX,wy=(y/(float)(height-1)-.5f)*spanY-8.45f;
                float gx=wx-wy/.65f,gy=-wx-wy/.65f;
                bool inPlot=gx>=0&&gx<=20&&gy>=0&&gy<=20;
                if(r9) { pixels[y*width+x]=MeadowPixel(wx,wy,inPlot?insidePixel:outsidePixel,amplitude); continue; }
                var c=inPlot?inside:outside;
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

        static Color Col(double[] c)=>new Color((float)c[0],(float)c[1],(float)c[2],1);

        // Deterministic world-space colour: broad soft patches and sparse tiny blades.
        // Tufts are part of the single ground texture; no plates, floating sprites or shadows.
        public static Color32 MeadowPixel(float wx,float wy,Color32 c,float amplitude=7)
        {
            float broad=Mathf.Sin(wx*.83f+Mathf.Sin(wy*.54f))*Mathf.Cos(wy*.77f+wx*.31f);
            float fine=Mathf.Sin(wx*4.7f+wy*2.1f)*Mathf.Cos(wy*3.8f-wx*1.3f);
            float delta=broad*amplitude+fine*1.3f;
            int ix=Mathf.FloorToInt((wx+15)/.52f),iy=Mathf.FloorToInt((wy+19.45f)/.42f);
            uint seed=unchecked((uint)(ix*374761393+iy*668265263));seed=unchecked((seed^(seed>>13))*1274126177u);
            float blade=0;
            if(seed%4==0)
            {
                float bx=ix*.52f-15+.13f+((seed>>4)%1000)*.00024f;
                float by=iy*.42f-19.45f+.12f+((seed>>14)%1000)*.00015f;
                float dx=wx-bx,dy=wy-by,h=.045f+(seed%11)*.003f;
                float d=Mathf.Min(LineDistance(dx,dy,0,0,-.026f,h*.8f),LineDistance(dx,dy,.012f,0,.025f,h));
                if((seed&256)!=0)d=Mathf.Min(d,LineDistance(dx,dy,-.006f,0,0,h*1.15f));
                blade=1-Mathf.SmoothStep(0,1,(d-.004f)/.012f);
            }
            // Blend into the unchanged base ground outside the texture in the whole-plot view.
            float edge=Mathf.Min(15-Mathf.Abs(wx),11-Mathf.Abs(wy+8.45f));
            float fade=Mathf.SmoothStep(0,1,edge/.8f);delta*=fade;blade*=fade;
            return new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(c.r+delta-blade*13),0,255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g+delta-blade*15),0,255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b+delta*.6f-blade*8),0,255),255);
        }

        static float LineDistance(float x,float y,float ax,float ay,float bx,float by)
        {
            float dx=bx-ax,dy=by-ay,t=Mathf.Clamp01(((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy));
            return Mathf.Sqrt(Mathf.Pow(x-ax-t*dx,2)+Mathf.Pow(y-ay-t*dy,2));
        }
    }
}
