Shader "Shader Graphs/Water_Default" {
	// Reconstructed by apk2unity: original shader code was not recoverable.
	// Property block is original so material values still bind; rendering is approximate.
	Properties {
		_Water_Color ("Water Color", Vector) = (1,1,1,0)
		_Pattern_Opacity ("Pattern Opacity", Range(0, 1)) = 0.5
		_Pattern_Scale ("Pattern Scale", Range(-1, 1)) = 0
		_Pattern_Tiling ("Pattern Tiling", Vector) = (0,0,0,0)
		_Noise ("Noise", Float) = 0
		_Pattern_Color ("Pattern Color", Vector) = (0,0,0,0)
		_Pattern_Animation_Strength ("Pattern Animation Strength", Range(0, 1)) = 0
		_Noise_Animation_Strength ("Noise Animation Strength", Range(0, 0.5)) = 0
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] _XRMotionVectorsPass ("_XRMotionVectorsPass", Float) = 1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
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
