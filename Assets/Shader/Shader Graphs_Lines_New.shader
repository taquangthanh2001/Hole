Shader "Shader Graphs/Lines_New" {
	// Reconstructed by apk2unity: original shader code was not recoverable.
	// Property block is original so material values still bind; rendering is approximate.
	Properties {
		[NoScaleOffset] _MainTex ("Dot-Sprite", 2D) = "white" {}
		_Speed ("Speed", Float) = 0
		_Tiling ("Tiling", Vector) = (1,1,0,0)
		[HDR] _Color ("Color", Vector) = (0,0,0,0)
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
		TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
float4 _MainTex_ST;
float4 _Color;
		struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 normal : NORMAL; };
		struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 normal : TEXCOORD1; };
		V vert(A v) {
			V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.uv = TRANSFORM_TEX(v.uv, _MainTex);
			o.color = v.color; o.normal = TransformObjectToWorldNormal(v.normal); return o;
		}
		half4 frag(V i) : SV_Target {
			float4 c = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color;
			return c;
		}
		ENDHLSL
		}
	}
	Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
