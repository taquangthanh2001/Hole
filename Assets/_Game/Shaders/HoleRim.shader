// Glowing rim around the hole. uv.x runs 0 (inner edge) -> 1 (outer edge of the glow).
// The solid band sits at the inner edge; the rest is a soft additive-looking halo.
Shader "HoleGame/HoleRim"
{
    Properties
    {
        _Color ("Color", Color) = (0.2, 0.55, 1, 1)
        _SolidWidth ("Solid Width (0-1)", Range(0, 1)) = 0.35
        _GlowStrength ("Glow Strength", Range(0, 2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _SolidWidth;
                half _GlowStrength;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float x = i.uv.x;
                // Solid band with a bright inner line.
                if (x < _SolidWidth)
                {
                    float b = x / _SolidWidth;
                    half3 c = lerp(_Color.rgb * 1.35 + 0.25, _Color.rgb, smoothstep(0.0, 0.6, b));
                    return half4(c, 1);
                }
                float g = 1 - (x - _SolidWidth) / (1 - _SolidWidth);
                return half4(_Color.rgb * 1.2, g * g * 0.55 * _GlowStrength);
            }
            ENDHLSL
        }
    }
}
