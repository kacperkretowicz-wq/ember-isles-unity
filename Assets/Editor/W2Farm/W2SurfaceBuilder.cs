using System;
using System.Linq;
using Ember.SceneBuild;
using Ember.Quality.DepthRule;
using UnityEngine;

namespace Ember.W2Farm
{
    internal sealed class W2SurfaceBuilder
    {
        readonly W2Build built;
        Material surface;
        public W2SurfaceBuilder(W2Build built) { this.built=built; }
        Material Surface
        {
            get
            {
                if(!surface) { surface=new Material(Shader.Find("Sprites/Default")) { name="W2 surface",mainTexture=Texture2D.whiteTexture };built.Transient.Add(surface); }
                return surface;
            }
        }
        internal static Material ShadowMaterial(W2Build built)
        {
            var material=built.Transient.OfType<Material>().FirstOrDefault(m=>m.name=="W2 multiply shadow");
            if(!material)
            {
                var shader=Shader.Find("Ember/W2/MultiplyShadow");
                if(!shader) throw new InvalidOperationException("Brak shadera W2 multiply");
                material=new Material(shader) { name="W2 multiply shadow" };built.Transient.Add(material);
            }
            return material;
        }
        static Color Colour(string hex) { ColorUtility.TryParseHtmlString(hex,out var c);return c; }
        internal void Ground()
        {
            // Match the fixed phone, including content slightly beyond it in Całość.
            var road=built.Manifest["roads"];var c=ToV(road["center"]);var s=ToV(road["size_u"])/2+Vector2.one*6;
            Poly(built.Root.transform,"Łąka W2",new[]{c+new Vector2(-s.x,-s.y),c+new Vector2(-s.x,s.y),c+s,c+new Vector2(s.x,-s.y)},Colour("#ACD276"),PlanSceneBuilder.GroundOrder);
        }
        static Vector2 ToV(Newtonsoft.Json.Linq.JToken t)=>new Vector2((float)t[0],(float)t[1]);
        internal void Parcel(Transform parent,PlanObject lot)
        {
            var p=new[]{W2FarmGenerator.Project(lot.X,lot.Y),W2FarmGenerator.Project(lot.X+lot.W,lot.Y),
                W2FarmGenerator.Project(lot.X+lot.W,lot.Y+lot.H),W2FarmGenerator.Project(lot.X,lot.Y+lot.H)};
            Poly(parent,"Zamknięta łąka — ciągłe wypełnienie",p,Colour("#91B16C"),PlanSceneBuilder.SpotOrder);
            for(int i=0;i<4;i++) Line(parent,"Ciągły obrys "+i,p[i],p[(i+1)%4],.045f,Colour("#6B8051"),PlanSceneBuilder.SpotOrder+1);
        }
        internal void Boundary(ScenePlan plan)
        {
            var parent=new GameObject("Ogrodzenie rdzenia 20×20 — W2").transform;parent.SetParent(built.Root.transform,false);
            var gates=plan.Objects.Where(o=>o.Type=="brama").Select(o=>o.Feet).ToArray();
            int id=0;
            for(int side=0;side<4;side++) for(int j=0;j<20;j++)
            {
                Point At(double t)=>side==0?new Point(t,0):side==1?new Point(20,t):side==2?new Point(20-t,20):new Point(0,20-t);
                var a=At(j);var b=At(j+1);var mid=At(j+.5);
                if(gates.Any(g=>g.Distance(mid)<.9)) continue;
                var wa=W2FarmGenerator.Project(a.X,a.Y);var wb=W2FarmGenerator.Project(b.X,b.Y);
                var go=new GameObject("W2-Fence-"+(id++).ToString("D3"));go.transform.SetParent(parent,false);
                var item=go.AddComponent<W2SceneItem>();item.id=go.name;item.kind="plot_rdzenia";
                go.transform.position=(wa+wb)/2;
                foreach(float y in new[]{.07f,.17f}) Line(go.transform,"Drewniana belka",wa+Vector2.up*y,wb+Vector2.up*y,.038f,Colour("#A87848"),PlanSceneBuilder.DepthOrder(go.transform.position.y));
                foreach(var point in new[]{wa,wb}) Line(go.transform,"Słupek",point,point+Vector2.up*.25f,.055f,Colour("#84603B"),PlanSceneBuilder.DepthOrder(go.transform.position.y)+1);
                var shadow=W2FarmGenerator.Sprite(built.Root.transform,item.id+" ContactShadow",
                    W2FarmGenerator.Generated+"shadow-r7-asset-32.png",(wa+wb)/2+new Vector2(.06f,-.04f),new Vector2(.67f,.20f),PlanSceneBuilder.ShadowOrder);
                shadow.sharedMaterial=ShadowMaterial(built);item.contactShadow=shadow;
                item.shadowCast=new Vector2(.055f,-.01925f);item.shadowContact=(wa+wb)/2;item.shadowDarkening=.38f;
            }
        }
        void Line(Transform parent,string name,Vector2 a,Vector2 b,float width,Color colour,int order)
        {
            var v=(b-a).normalized;var n=new Vector2(-v.y,v.x)*width/2;
            Poly(parent,name,new[]{a+n,b+n,b-n,a-n},colour,order);
        }
        void Poly(Transform parent,string name,Vector2[] world,Color colour,int order)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);
            var mesh=new Mesh { name="W2 "+name };
            mesh.vertices=world.Select(p=>parent.InverseTransformPoint(new Vector3(p.x,p.y,0))).ToArray();
            // Both windings are explicit. No generated surface depends on camera culling.
            mesh.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};
            mesh.colors=Enumerable.Repeat(colour,4).ToArray();mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            mesh.RecalculateBounds();go.GetComponent<MeshFilter>().sharedMesh=mesh;built.Transient.Add(mesh);
            var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=Surface;
            if(order<0) SceneDepth.Ground(renderer,order);else SceneDepth.World(renderer,0,order-PlanSceneBuilder.DepthOrder(0));
        }
    }
}
