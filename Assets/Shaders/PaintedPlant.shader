Shader "MojOgrodek/Painted Plant"
{
 Properties { [PerRendererData] _MainTex ("Original Sprite",2D)="white" {} _Color("Tint",Color)=(1,1,1,1) _Wind("Wind",Float)=0.018 }
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
  Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment SpriteFrag
   #pragma target 2.0
   #pragma multi_compile_instancing
   #pragma multi_compile _ PIXELSNAP_ON
   #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
   #include "UnitySprites.cginc"
   float _Wind;
   v2f vert(appdata_t v) {
    float2 worldAnchor=mul(unity_ObjectToWorld,float4(0,0,0,1)).xy;
    float pin=smoothstep(.12,.92,v.texcoord.y);
    v.vertex.x+=sin(_Time.y*1.45+worldAnchor.x*.8+v.texcoord.y*1.4)*_Wind*pin*pin;
    return SpriteVert(v);
   }
   ENDCG
  }
 }
}
