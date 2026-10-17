Shader "Ember/W2/MultiplyShadow"
{
    Properties { [PerRendererData] _MainTex ("Mask", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Lighting Off
        // POMIARY §11: V -38%, slightly reduced saturation, same grass hue.
        // The destination supplies grass/soil colour; there is no black blob.
        Blend DstColor Zero
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                fixed mask=tex2D(_MainTex,i.uv).a*i.color.a;
                return fixed4(lerp(fixed3(1,1,1),fixed3(.63,.62,.69),mask),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
