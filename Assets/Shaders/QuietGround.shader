Shader "MojOgrodek/Quiet Storybook Ground"
{
 Properties{[PerRendererData] _MainTex("Original Grass",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _GroundColor("Garden Green",Color)=(.64,.78,.43,1) _Detail("Texture Detail",Range(0,1))=.12}
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"} Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
  Pass{CGPROGRAM
   #pragma vertex SpriteVert
   #pragma fragment GroundFrag
   #pragma multi_compile_instancing
   #include "UnitySprites.cginc"
   float4 _GroundColor;float _Detail;
   fixed4 GroundFrag(v2f input):SV_Target{fixed4 original=SampleSpriteTexture(input.texcoord);fixed4 color; color.rgb=saturate(_GroundColor.rgb+(original.rgb-float3(.58,.70,.39))*_Detail)*input.color.rgb;color.a=original.a*input.color.a;color.rgb*=color.a;return color;}
  ENDCG}
 }
}
