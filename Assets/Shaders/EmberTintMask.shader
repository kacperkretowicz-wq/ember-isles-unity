Shader "Ember/Built-in/Tint Mask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite sRGB", 2D) = "white" {}
        _MaskTex ("Mask linear RGBA weights", 2D) = "black" {}
        _WoodTex ("Wood sRGB 256x1", 2D) = "white" {}
        _Mode ("0 copy / 1 flower R / 2 house RGBA", Float) = 0
        _UseWood ("Use wood ramp", Float) = 0
        _WoodChannel ("Wood channel", Float) = 0
        _Zone0 ("R wood / flower (linear)", Vector) = (1,1,1,1)
        _Zone1 ("G walls (linear)", Vector) = (1,1,1,1)
        _Zone2 ("B trim (linear)", Vector) = (1,1,1,1)
        _Zone3 ("A roof weight (linear)", Vector) = (1,1,1,1)
        _SpriteRect ("Base texture UV rect", Vector) = (0,0,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Lighting Off
        Blend [_SrcBlend] [_DstBlend]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _MaskTex, _WoodTex;
            float _Mode, _UseWood, _WoodChannel;
            float4 _Zone0, _Zone1, _Zone2, _Zone3, _SpriteRect;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            float3 toLinear(float3 v) { return float3(v.r<=0.04045?v.r/12.92:pow((v.r+0.055)/1.055,2.4),v.g<=0.04045?v.g/12.92:pow((v.g+0.055)/1.055,2.4),v.b<=0.04045?v.b/12.92:pow((v.b+0.055)/1.055,2.4)); }
            float3 toSrgb(float3 v) { v=saturate(v); return float3(v.r<=0.0031308?v.r*12.92:1.055*pow(v.r,1.0/2.4)-0.055,v.g<=0.0031308?v.g*12.92:1.055*pow(v.g,1.0/2.4)-0.055,v.b<=0.0031308?v.b*12.92:1.055*pow(v.b,1.0/2.4)-0.055); }
            float4 frag(v2f i):SV_Target
            {
                float4 base=tex2D(_MainTex,i.uv);
                float3 rgb=base.rgb;
                if (_Mode>0.5)
                {
                    #ifdef UNITY_COLORSPACE_GAMMA
                    rgb=toLinear(rgb);
                    #endif
                    float4 weights=saturate(tex2D(_MaskTex,(i.uv-_SpriteRect.xy)/_SpriteRect.zw));
                    float shade=dot(rgb,float3(0.2126,0.7152,0.0722));
                    if (_Mode<1.5) rgb=lerp(rgb,shade*_Zone0.rgb,weights.r);
                    else
                    {
                        float total=dot(weights,float4(1,1,1,1));
                        weights/=max(1.0,total);
                        float3 painted[4]; painted[0]=shade*_Zone0.rgb; painted[1]=shade*_Zone1.rgb; painted[2]=shade*_Zone2.rgb; painted[3]=shade*_Zone3.rgb;
                        if (_UseWood>0.5)
                        {
                            float brightness=toSrgb(shade.xxx).r;
                            float3 wood=tex2D(_WoodTex,float2((brightness*255.0+0.5)/256.0,0.5)).rgb;
                            #ifdef UNITY_COLORSPACE_GAMMA
                            wood=toLinear(wood);
                            #endif
                            painted[(int)_WoodChannel]=wood;
                        }
                        rgb=rgb*(1.0-min(1.0,total))+weights.r*painted[0]+weights.g*painted[1]+weights.b*painted[2]+weights.a*painted[3];
                    }
                    #ifdef UNITY_COLORSPACE_GAMMA
                    rgb=toSrgb(rgb);
                    #endif
                }
                // Mask A never controls opacity. No extra frame-light or season effect in this logic adapter.
                return float4(rgb,base.a)*i.color;
            }
            ENDCG
        }
    }
    Fallback Off
}
