// Thick glossy rim around the hole (reference video: solid blue torus, dark outline both edges,
// bright highlight on the upper half). uv.x runs 0 (inner edge) -> 1 (outer edge of the glow),
// uv.y runs 0..1 around the ring.
Shader "HoleGame/HoleRim"
{
    Properties
    {
        _Color ("Color", Color) = (0.2, 0.55, 1, 1)
        _SolidWidth ("Solid Width (0-1)", Range(0, 1)) = 0.55
        _GlowStrength ("Glow Strength", Range(0, 2)) = 0.7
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
                half3 base = _Color.rgb;
                half3 dark = base * 0.30;                  // outline
                if (x < _SolidWidth)
                {
                    float b = x / _SolidWidth;             // 0 inner -> 1 outer across the band
                    // Round cross-section: bright crest in the middle, shading to the edges.
                    float dome = sin(saturate(b) * 3.14159);
                    half3 c = lerp(base * 0.62, base * 1.12, dome);
                    // Specular streak slightly towards the inner side.
                    c += (base * 0.5 + 0.35) * pow(saturate(1 - abs(b - 0.34) * 4.0), 2.0) * 0.9;
                    // Light from the top of the screen: uv.y 0.25 is the far side of the ring.
                    float lit = 0.5 + 0.5 * cos((i.uv.y - 0.25) * 6.28318);
                    c *= lerp(0.84, 1.1, lit);
                    // A glint that runs around the ring every few seconds.
                    float sweep = pow(saturate(cos((i.uv.y - _Time.y * 0.3) * 6.28318)), 40.0);
                    c += (base * 0.4 + 0.6) * sweep * dome * 0.55;
                    // Dark outline on both edges.
                    float edge = min(smoothstep(0.0, 0.10, b), smoothstep(1.0, 0.90, b));
                    c = lerp(dark, c, edge);
                    return half4(saturate(c), 1);
                }
                float g = 1 - (x - _SolidWidth) / (1 - _SolidWidth);
                float breathe = 0.85 + 0.15 * sin(_Time.y * 3.0);
                return half4(base * 1.25, g * g * 0.45 * _GlowStrength * breathe);
            }
            ENDHLSL
        }
    }
}
