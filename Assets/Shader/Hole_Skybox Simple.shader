Shader "Hole/Skybox Simple" {
	// Reconstructed by apk2unity: original shader code was not recoverable.
	// Property block is original so material values still bind; rendering is approximate.
	Properties {
		_BaseColor ("Base Color", Vector) = (1,1,1,1)
		_CloudsTex ("Clouds Texture", 2D) = "white" {}
		_WaterColor ("Water Color", Vector) = (1,1,1,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
		Tags { "LightMode"="SRPDefaultUnlit" }
		Cull Back
		HLSLPROGRAM
		#pragma vertex vert
		#pragma fragment frag
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
		float4 _BaseColor;
		struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 normal : NORMAL; };
		struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 normal : TEXCOORD1; };
		V vert(A v) {
			V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.uv = v.uv;
			o.color = v.color; o.normal = TransformObjectToWorldNormal(v.normal); return o;
		}
		half4 frag(V i) : SV_Target {
			float4 c = i.color * _BaseColor;
			return c;
		}
		ENDHLSL
		}
	}
	Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
