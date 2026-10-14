using UnityEngine;
using UnityEngine.UI;
public class RoundedGardenPanel : Image
{
    public float radius=16, border=3;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        if(sprite!=null){base.OnPopulateMesh(vh);return;}
        vh.Clear();if(color.a<=0)return;Rect r=GetPixelAdjustedRect();
        Fan(vh,r,radius,new Color(.64f,.45f,.27f,color.a));
        r.xMin+=border;r.xMax-=border;r.yMin+=border;r.yMax-=border;
        Fan(vh,r,Mathf.Max(1,radius-border),color);
    }
    static void Fan(VertexHelper vh,Rect rect,float rad,Color tint)
    {
        rad=Mathf.Min(rad,rect.width/2,rect.height/2);int start=vh.currentVertCount;
        vh.AddVert(rect.center,tint,new Vector2(.5f,.5f));
        Vector2[] centers={new(rect.xMax-rad,rect.yMax-rad),new(rect.xMin+rad,rect.yMax-rad),new(rect.xMin+rad,rect.yMin+rad),new(rect.xMax-rad,rect.yMin+rad)};
        for(int q=0;q<4;q++)for(int i=0;i<=8;i++){float a=(q*90+i*90f/8)*Mathf.Deg2Rad;Vector2 pos=centers[q]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*rad;vh.AddVert(pos,tint,new Vector2(.5f,.5f));}
        for(int i=0;i<36;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%36);
    }
}
