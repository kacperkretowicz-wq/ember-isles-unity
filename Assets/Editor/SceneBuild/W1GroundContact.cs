using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Ember.SceneBuild
{
    // r8's measured basal contour is shared by the offline lint and the preview.
    // A single alpha union keeps contact and the short cast connected, without dark stacking.
    public static class W1GroundContact
    {
        public static bool Enabled(RegistryEntry e)=>e.Metadata?["kontakt_r8"] is JObject;
        public static IEnumerable<string> Errors(RegistryEntry e)=>GroundContactContract.Errors(e);
        public static float FootOffset(AssetRegistry registry,RegistryEntry e)
            =>((float)e.Metadata["kontakt_r8"]["dol_px"]-(float)e.PivotY*e.PixelH)*(float)registry.UnitsPerPixel(e);

        // Samples the actual generated sprite after its complete world transform.
        public static float Coverage(SpriteRenderer shadow,AssetRegistry registry,RegistryEntry e,Vector2 anchor)
        {
            if(!shadow||!shadow.enabled||!shadow.gameObject.activeInHierarchy||!shadow.sprite||shadow.color.a<=0)return 0;
            int hits=0,count=0;float upp=(float)registry.UnitsPerPixel(e);var sprite=shadow.sprite;
            foreach(var p in e.Metadata["kontakt_r8"]["probki"])
            {
                var w=anchor+new Vector2((float)p[0]-(float)e.PivotX*e.PixelW,(float)p[1]-(float)e.PivotY*e.PixelH)*upp;
                var local=shadow.transform.InverseTransformPoint(w);
                float tx=local.x*sprite.pixelsPerUnit+sprite.pivot.x,ty=local.y*sprite.pixelsPerUnit+sprite.pivot.y;
                count++;
                if(tx<0||ty<0||tx>=sprite.rect.width||ty>=sprite.rect.height)continue;
                if(sprite.texture.GetPixelBilinear(tx/sprite.texture.width,ty/sprite.texture.height).a*shadow.color.a>=.12f)hits++;
            }
            return count==0?0:hits/(float)count;
        }

        public static Bounds Apply(SpriteRenderer renderer,AssetRegistry registry,RegistryEntry e,Vector2 anchor)
        {
            var errors=Errors(e).ToArray();
            if(errors.Length>0) throw new InvalidOperationException(e.Id+": "+string.Join(", ",errors));
            var c=e.Metadata["kontakt_r8"];float upp=(float)registry.UnitsPerPixel(e);
            int pad=Mathf.CeilToInt(.18f/upp),width=e.PixelW+2*pad,height=e.PixelH+2*pad;
            var alpha=new float[width*height];
            float radius=(float)c["promien_u"]/upp;
            var cast=new Vector2((float)c["rzut_u"][0]/upp,(float)c["rzut_u"][1]/upp);
            var offset=new Vector2((float)c["offset_u"][0]/upp,(float)c["offset_u"][1]/upp);
            int x0=width,y0=height,x1=0,y1=0;
            foreach(var p in c["probki"])
            {
                float cx=(float)p[0]+pad+offset.x,cy=(float)p[1]+pad+offset.y;
                // Contact at t=0 and a connected cast; neither uses the canopy bounds.
                for(int t=0;t<=4;t++)
                {
                    var q=new Vector2(cx,cy)+cast*(t/4f);
                    float rx=radius*(1+t*.10f),ry=radius*.7f;
                    for(int y=Mathf.Max(0,Mathf.FloorToInt(q.y-ry));y<=Mathf.Min(height-1,Mathf.CeilToInt(q.y+ry));y++)
                    for(int x=Mathf.Max(0,Mathf.FloorToInt(q.x-rx));x<=Mathf.Min(width-1,Mathf.CeilToInt(q.x+rx));x++)
                    {
                        float r=new Vector2((x-q.x)/rx,(y-q.y)/ry).magnitude;
                        if(r>=1)continue;
                        float a=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1,r)))*(1-t*.1f);
                        alpha[y*width+x]=Mathf.Max(alpha[y*width+x],a);
                        x0=Mathf.Min(x0,x);y0=Mathf.Min(y0,y);x1=Mathf.Max(x1,x+1);y1=Mathf.Max(y1,y+1);
                    }
                }
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false) { name="W1-r8 basal contact",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color[alpha.Length];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color(1,1,1,alpha[i]);
            texture.SetPixels(pixels);texture.Apply();
            var pivot=new Vector2(((float)e.PivotX*e.PixelW+pad)/width,((float)e.PivotY*e.PixelH+pad)/height);
            renderer.sprite=Sprite.Create(texture,new Rect(0,0,width,height),pivot,100,0,SpriteMeshType.FullRect);
            renderer.transform.position=anchor;renderer.transform.localScale=Vector3.one*(upp*100);
            renderer.color=new Color(.26f,.28f,.15f,(float)c["alfa"]);
            return new Bounds(anchor+new Vector2((x0+x1)/2f-pivot.x*width,(y0+y1)/2f-pivot.y*height)*upp,
                new Vector3((x1-x0)*upp,(y1-y0)*upp,0));
        }
    }
}
