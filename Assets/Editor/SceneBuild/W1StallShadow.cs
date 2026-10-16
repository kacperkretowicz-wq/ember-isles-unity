using Ember.Quality.DepthRule;
using System.IO;
using UnityEngine;

namespace Ember.SceneBuild
{
    // A contact profile from the original sprite alpha and a soft cast toward bottom-right.
    // No source image or importer is changed. Pixels use the source's bottom-left convention.
    public static class W1StallShadow
    {
        public const int Padding=96;

        static Bounds Illustrated(SpriteRenderer renderer,AssetRegistry registry,RegistryEntry entry,Vector2 anchor)
        {
            var source=W1SpriteVariants.Load(entry,true);
            int w=source.width,h=source.height,pad=Padding,width=w+2*pad,height=h+2*pad;
            float upp=(float)registry.UnitsPerPixel(entry);
            var alpha=new float[width*height];var src=source.GetPixels32();
            // Trace the real lowest opaque pixel in every column. Each leg/sole gets contact,
            // rather than an ellipse hidden behind the object's middle-pivot position.
            int radius=Mathf.Max(3,Mathf.CeilToInt(.06f/upp));
            for(int x=0;x<w;x++)
            {
                int bottom=-1;
                for(int y=0;y<h;y++) if(src[y*w+x].a>=128) { bottom=y;break; }
                if(bottom<0 || bottom>h*(entry.Id=="w4-drzewo"?.18f:.58f)) continue;
                for(int dx=-radius;dx<=radius;dx++) for(int dy=-radius;dy<=radius;dy++)
                {
                    int px=x+dx+pad,py=bottom+dy+pad;
                    if(px<0||py<0||px>=width||py>=height) continue;
                    float r=Mathf.Sqrt(dx*dx+dy*dy)/(float)radius;
                    float a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1,r));
                    alpha[py*width+px]=Mathf.Max(alpha[py*width+px],a);
                }
            }
            var visible=PlanSceneBuilder.AlphaBounds(registry,entry,anchor);
            float castH=Mathf.Max(.16f,visible.size.y*.22f),castW=visible.size.x*1.05f;
            var castCenter=new Vector2(visible.center.x+visible.size.y*.09f,visible.min.y-castH*.17f);
            // Only these two r7 spans: the low (left) post is offset from the
            // picture centre. Keep its contact and cast over the projected base.
            if(entry.Id=="r7-plot")
            {
                castW=Mathf.Max(castW,(float)(entry.Shadow.Width*(entry.BaseW+entry.BaseH)/2*registry.TileWidth));
                castCenter.x=anchor.x+(float)(entry.Shadow.OffsetX*registry.TileWidth);
            }
            // Union contact and cast BEFORE compositing, so crossing regions do not become black.
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
            {
                float wx=anchor.x+(x-pad-(float)entry.PivotX*w)*upp;
                float wy=anchor.y+(y-pad-(float)entry.PivotY*h)*upp;
                float r=new Vector2((wx-castCenter.x)/(castW/2),(wy-castCenter.y)/(castH/2)).magnitude;
                float a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1,r));
                alpha[y*width+x]=Mathf.Max(alpha[y*width+x],a);
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false) { filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color[alpha.Length];for(int i=0;i<pixels.Length;i++) pixels[i]=new Color(1,1,1,alpha[i]);
            texture.SetPixels(pixels);texture.Apply();
            var pivot=new Vector2(((float)entry.PivotX*w+pad)/width,((float)entry.PivotY*h+pad)/height);
            renderer.sprite=Sprite.Create(texture,new Rect(0,0,width,height),pivot,100,0,SpriteMeshType.FullRect);
            renderer.transform.position=anchor;renderer.transform.localScale=Vector3.one*(upp*100);
            // Two individually soft, <=.28 layers give ~38% darkening where contact meets cast.
            // The tint has the grass hue, not the old brown/black blob.
            renderer.color=new Color(.105f,.145f,.068f,.265f);
            var go=new GameObject(renderer.name+" Cast ContactShadow",typeof(SpriteRenderer));
            go.transform.SetParent(renderer.transform.parent,false);
            var cast=go.GetComponent<SpriteRenderer>();cast.sprite=renderer.sprite;
            cast.color=renderer.color;SceneDepth.Ground(cast,PlanSceneBuilder.ShadowOrder);
            go.transform.position=renderer.transform.position;
            go.transform.localScale=renderer.transform.localScale;
            var bounds=visible;bounds.center=new Vector3(visible.center.x,visible.min.y,0);bounds.size=new Vector3(visible.size.x+.12f,.14f,0);
            bounds.Encapsulate(new Bounds(castCenter,new Vector3(castW,castH,0)));
            Object.DestroyImmediate(source);return bounds;
        }
        static Sprite softEllipse;
        static Sprite SoftEllipse
        {
            get
            {
                if(softEllipse) return softEllipse;
                var t=new Texture2D(128,64,TextureFormat.RGBA32,false);
                for(int y=0;y<64;y++) for(int x=0;x<128;x++)
                {
                    float r=new Vector2((x-63.5f)/63.5f,(y-31.5f)/31.5f).magnitude;
                    t.SetPixel(x,y,new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1,r))));
                }
                t.Apply();softEllipse=Sprite.Create(t,new Rect(0,0,128,64),Vector2.one*.5f,128,0,SpriteMeshType.FullRect);
                // Native sprite height .5; normalize to a unit ellipse for predictable world dimensions.
                return softEllipse;
            }
        }

        public static Bounds Apply(SpriteRenderer renderer,AssetRegistry registry,RegistryEntry entry,Vector2 anchor,bool illustrated=false)
        {
            string authored=(string)entry.Metadata?["cien_asset"];
            if(!string.IsNullOrEmpty(authored)) return Authored(renderer,registry,entry,anchor,authored);
            if(illustrated) return Illustrated(renderer,registry,entry,anchor);
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            source.LoadImage(File.ReadAllBytes(entry.Sprite));
            int w=source.width,h=source.height,pad=Padding;
            var original=source.GetPixels32();
            var alpha=new byte[(w+2*pad)*(h+2*pad)];
            int width=w+2*pad,height=h+2*pad;
            int pivotY=Mathf.RoundToInt((float)entry.PivotY*h);
            for(int x=0;x<w;x++)
            {
                int bottom=-1;
                for(int y=0;y<h;y++) if(original[y*w+x].a>=128) { bottom=y; break; }
                if(bottom<0) continue;
                // Opaque core reaches the ground pivot; the visible edge extends below each contact.
                int upper=Mathf.Max(bottom+10,pivotY+2);
                for(int dx=-4;dx<=4;dx++) for(int y=bottom-14;y<=upper;y++)
                {
                    int px=x+dx+pad,py=y+pad;
                    if(px<0||px>=width||py<0||py>=height) continue;
                    float edge=Mathf.Min(Mathf.Clamp01((y-(bottom-14))/4f),Mathf.Clamp01((5-Mathf.Abs(dx))/2f));
                    byte a=(byte)Mathf.RoundToInt(edge*255);
                    int index=py*width+px; if(a>alpha[index]) alpha[index]=a;
                }
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false) { name="W1 stall contact profile",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color32[alpha.Length];
            int x0=width,y0=height,x1=0,y1=0;
            for(int i=0;i<pixels.Length;i++)
            {
                pixels[i]=new Color32(255,255,255,alpha[i]);
                if(alpha[i]<128) continue;
                x0=Mathf.Min(x0,i%width); x1=Mathf.Max(x1,i%width+1);
                y0=Mathf.Min(y0,i/width); y1=Mathf.Max(y1,i/width+1);
            }
            texture.SetPixels32(pixels); texture.Apply();
            var pivot=new Vector2(((float)entry.PivotX*w+pad)/width,((float)entry.PivotY*h+pad)/height);
            renderer.sprite=Sprite.Create(texture,new Rect(0,0,width,height),pivot,100,0,SpriteMeshType.FullRect);
            renderer.transform.position=anchor;
            float scale=(float)registry.UnitsPerPixel(entry)*100;
            renderer.transform.localScale=new Vector3(scale,scale,1);
            Object.DestroyImmediate(source);
            float upp=scale/100;
            return new Bounds(anchor+new Vector2(((x0+x1)/2f-pivot.x*width)*upp,((y0+y1)/2f-pivot.y*height)*upp),new Vector3((x1-x0)*upp,(y1-y0)*upp,0));
        }

        static Bounds Authored(SpriteRenderer renderer,AssetRegistry registry,RegistryEntry entry,Vector2 anchor,string path)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false) { filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            if(!texture.LoadImage(File.ReadAllBytes(path))||texture.width!=entry.PixelW||texture.height!=entry.PixelH)
                throw new System.InvalidOperationException("Authored shadow must share its object's canvas: "+path);
            var pivot=new Vector2((float)entry.PivotX,(float)entry.PivotY);
            renderer.sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),pivot,100,0,SpriteMeshType.FullRect);
            renderer.color=Color.white; // Colour and <=.28 alpha are already authored in the separate PNG.
            renderer.transform.position=anchor;
            float upp=(float)registry.UnitsPerPixel(entry);
            renderer.transform.localScale=Vector3.one*(upp*100);
            int x0=texture.width,y0=texture.height,x1=0,y1=0;
            var pixels=texture.GetPixels32();
            for(int y=0;y<texture.height;y++) for(int x=0;x<texture.width;x++)
                if(pixels[y*texture.width+x].a>=4)
                { x0=Mathf.Min(x0,x);x1=Mathf.Max(x1,x+1);y0=Mathf.Min(y0,y);y1=Mathf.Max(y1,y+1); }
            return new Bounds(anchor+new Vector2((x0+x1)/2f-pivot.x*texture.width,(y0+y1)/2f-pivot.y*texture.height)*upp,
                new Vector3((x1-x0)*upp,(y1-y0)*upp,0));
        }
    }
}
