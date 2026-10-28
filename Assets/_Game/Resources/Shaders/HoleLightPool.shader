Shader "Hole/Light Pool" {
	// Fake lamp light for night maps: an additive radial glow on a ground quad (no real lights, no texture).
	// Lives in Resources so Shader.Find works in player builds. Stencil like the ground: holes cut through it.
	Properties {
		_Color ("Color", Color) = (1, 0.8, 0.45, 1)
		_Intensity ("Intensity", Float) = 0.85
		_Inner ("Full-bright inner radius (0..1)", Float) = 0
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend One One
			ZWrite Off
			Cull Off
			Stencil { Ref 1 Comp NotEqual }
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
				half4 _Color;
				half _Intensity;
				half _Inner;
			CBUFFER_END

			struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
			struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

			V vert(A v)
			{
				V o;
				o.pos = TransformObjectToHClip(v.pos.xyz);
				o.uv = v.uv * 2 - 1;
				return o;
			}

			half4 frag(V i) : SV_Target
			{
				// Full brightness up to _Inner (size-up glow: the hole rim), then a smooth falloff to the edge.
				half r = saturate(1 - max(0, length(i.uv) - _Inner) / max(0.001, 1 - _Inner));
				half glow = r * r * (3 - 2 * r);        // smooth falloff to the rim
				return half4(_Color.rgb * glow * _Intensity, 0);
			}
			ENDHLSL
		}
	}
}
