// Inside walls of the hole: colour fades from _TopColor at ground level to _BottomColor in depth.
Shader "HoleGame/HoleInterior"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.05, 0.12, 0.3, 1)
        _BottomColor ("Bottom Color", Color) = (0, 0, 0, 1)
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
                float _GroundY;
                float _FadeDepth;
            CBUFFER_END
            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float wy : TEXCOORD0; };
            V vert(A v)
            {
                V o;
                float3 w = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(w);
                o.wy = w.y;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = saturate((_GroundY - i.wy) / max(_FadeDepth, 0.01));
                return lerp(_TopColor, _BottomColor, t * t * (3 - 2 * t));
            }
            ENDHLSL
        }
    }
}
