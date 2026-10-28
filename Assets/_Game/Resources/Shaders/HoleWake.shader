Shader "Hole/Wake" {
	// Foam ribbons a hole leaves on the sea (TrailRenderer): vertex colour fades along the trail, soft edges across it.
	// Lives in Resources so Shader.Find works in player builds. Stencil like the ground: never drawn over a hole.
	Properties {
		_Color ("Color", Color) = (0.85, 0.95, 1, 0.6)
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull Off
			Stencil { Ref 1 Comp NotEqual }
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
				half4 _Color;
			CBUFFER_END

			struct A { float4 pos : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
			struct V { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

			V vert(A v)
			{
				V o;
				o.pos = TransformObjectToHClip(v.pos.xyz);
				o.color = v.color;
				o.uv = v.uv;
				return o;
			}

			half4 frag(V i) : SV_Target
			{
				// uv.y runs across the ribbon: soft on both sides.
				half edge = smoothstep(0.0, 0.4, i.uv.y) * smoothstep(1.0, 0.6, i.uv.y);
				half4 c = _Color * i.color;
				c.a *= edge;
				return c;
			}
			ENDHLSL
		}
	}
}
