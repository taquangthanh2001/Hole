// Inside walls of the hole: colour fades from _TopColor at ground level to _BottomColor in depth,
// with faint spiral bands in the rim colour that scroll downwards (reads as suction / depth).
Shader "HoleGame/HoleInterior"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.05, 0.12, 0.3, 1)
        _BottomColor ("Bottom Color", Color) = (0, 0, 0, 1)
        _SwirlColor ("Swirl Color", Color) = (0.2, 0.55, 1, 1)
        _SwirlStrength ("Swirl Strength", Range(0, 1)) = 0.35
        _GroundY ("Ground Y", Float) = 0
        _FadeDepth ("Fade Depth", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _BottomColor;
                half4 _SwirlColor;
                half _SwirlStrength;
                float _GroundY;
                float _FadeDepth;
            CBUFFER_END
            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float wy : TEXCOORD0; float ang : TEXCOORD1; };
            V vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(w);
                o.wy = w.y;
                o.ang = atan2(v.pos.z, v.pos.x);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float depth = _GroundY - i.wy;
                float t = saturate(depth / max(_FadeDepth, 0.01));
                half4 c = lerp(_TopColor, _BottomColor, t * t * (3 - 2 * t));
                // Three spiral arms; integer multiple of the angle keeps the atan2 seam invisible.
                float spiral = sin(i.ang * 3.0 + depth * 2.2 / max(_FadeDepth * 0.5, 0.2) - _Time.y * 5.0);
                float band = smoothstep(0.55, 1.0, spiral) * (1 - t) * (1 - t);
                c.rgb = lerp(c.rgb, _SwirlColor.rgb * 0.8, band * _SwirlStrength);
                return c;
            }
            ENDHLSL
        }
    }
}
