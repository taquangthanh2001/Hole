Shader "Hole/Water" {
	// Reconstructed by apk2unity: original shader code was not recoverable.
	// Property block is original so material values still bind; rendering is approximate.
	Properties {
		_WaterMasks ("WaterMasks", 2D) = "white" {}
		_Color1 ("Color1", Vector) = (1,1,1,1)
		_Color2 ("Color2", Vector) = (1,1,1,1)
		_WaveFalloff ("Wave Falloff", Float) = 1
		_WaveThickness ("Wave Thickness", Range(0.01, 1)) = 0.3
		_WaveReach ("Wave Reach", Range(0.01, 1)) = 0.3
		_DepthFalloff ("Depth Falloff", Float) = 1
		_BoundsMask ("BoundsMask", 2D) = "white" {}
		[Toggle] _BoundsOverlayEnabled ("BoundsOverlayEnabled", Float) = 1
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
		
		struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 normal : NORMAL; };
		struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 normal : TEXCOORD1; };
		V vert(A v) {
			V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.uv = v.uv;
			o.color = v.color; o.normal = TransformObjectToWorldNormal(v.normal); return o;
		}
		half4 frag(V i) : SV_Target {
			float w = sin(i.uv.x * 40 + _Time.y * 1.5) * sin(i.uv.y * 40 - _Time.y) * 0.04;
			float4 c = float4(0.30 + w, 0.62 + w, 0.95, 1);
			return c;
		}
		ENDHLSL
		}
	}
	Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
