// Textured hole rim for the shop skins (Assets/_Game/Resources/HoleSkins): a top-down ring texture on a flat quad
// around the hole, open centre (the hole itself stays the shared mask / interior). Cosmetic only: a soft shine that
// runs around the ring, a gentle glow pulse, and the white size-up flash.
Shader "HoleGame/HoleSkinRim"
{
    Properties
    {
        _MainTex ("Ring (RGBA, top-down)", 2D) = "white" {}
        _Flash ("Flash", Range(0, 1)) = 0
        _ShineStrength ("Shine Strength", Range(0, 1)) = 0.35
        _Pulse ("Pulse", Range(0, 0.3)) = 0.06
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Flash;
                half _ShineStrength;
                half _Pulse;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // Angle around the ring 0..1, for a glint that sweeps round every few seconds.
                float2 d = i.uv - 0.5;
                float a = atan2(d.y, d.x) / 6.28318 + 0.5;
                float sweep = pow(saturate(cos((a - _Time.y * 0.25) * 6.28318)), 30.0);
                c.rgb += (c.rgb * 0.5 + 0.5) * sweep * _ShineStrength;
                c.rgb *= 1.0 + _Pulse * sin(_Time.y * 3.0);
                c.rgb = lerp(c.rgb, 1.0, _Flash * 0.45);
                return half4(saturate(c.rgb), c.a);
            }
            ENDHLSL
        }
    }
}
