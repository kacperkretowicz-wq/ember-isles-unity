using System.IO;
using UnityEngine;

namespace Ember.SceneBuild
{
    // Review-only alpha variant of the approved source; source bytes/importer/pivot stay untouched.
    public static class W1SpriteVariants
    {
        static readonly Vector2[] Retained = {
            new Vector2(34,4),new Vector2(410,4),new Vector2(410,159),
            new Vector2(347,199),new Vector2(347,345),new Vector2(303,376),
            new Vector2(74,298),new Vector2(74,215),new Vector2(42,167),new Vector2(34,110)
        };
        public static Texture2D Load(RegistryEntry entry,bool variant)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            texture.LoadImage(File.ReadAllBytes(entry.Sprite));
            // The historic alpha crop is specific to estate_stall.png. W4 is already
            // a complete original; applying the old polygon would cut off its roof.
            if(!variant||entry.Id!="stragan"||entry.Sprite!="Assets/ImportedEmber/estate_stall.png") return texture;
            var pixels=texture.GetPixels32();
            for(int y=0;y<texture.height;y++) for(int x=0;x<texture.width;x++)
                if(!Inside(new Vector2(x,texture.height-1-y))) pixels[y*texture.width+x].a=0;
            texture.SetPixels32(pixels);texture.Apply();return texture;
        }
        static bool Inside(Vector2 p)
        {
            bool inside=false;
            for(int i=0,j=Retained.Length-1;i<Retained.Length;j=i++)
            {
                var a=Retained[i];var b=Retained[j];
                if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
            }
            return inside;
        }
        public static Sprite Stall(RegistryEntry entry)
        {
            var texture=Load(entry,true);
            return Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2((float)entry.PivotX,(float)entry.PivotY),100,0,SpriteMeshType.FullRect);
        }
    }
}
