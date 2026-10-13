// Writes stencil = 1 over the hole opening. Ground is drawn later by a RenderObjects
// feature that skips pixels where stencil == 1, which "cuts" the hole into any ground shader.
Shader "HoleGame/HoleMask"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-50" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ColorMask 0
            ZWrite Off
            ZTest LEqual
            Cull Off
            Stencil { Ref 1 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 pos : POSITION; };
            float4 vert(A v) : SV_POSITION { return TransformObjectToHClip(v.pos.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
