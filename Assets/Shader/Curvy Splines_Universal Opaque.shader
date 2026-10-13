Shader "Curvy Splines/Universal Opaque" {
	// Reconstructed by apk2unity: original shader code was not recoverable.
	// Property block is original so material values still bind; rendering is approximate.
	Properties {
		[NoScaleOffset] _Diffuse ("Diffuse", 2D) = "white" {}
		_BaseColor ("BaseColor", Vector) = (1,1,1,1)
		[NoScaleOffset] _Emission ("Emission", 2D) = "white" {}
		_EmissionColor ("EmissionColor", Vector) = (1,1,1,0)
		[NoScaleOffset] _Mask ("Mask", 2D) = "white" {}
		_Ambient_Occlusion_R ("Ambient Occlusion R", Range(0, 1)) = 1
		_Smoothness_G ("Smoothness G", Range(0, 1)) = 0.5
		_Metallic_B ("Metallic B", Range(0, 1)) = 0
		[NoScaleOffset] [Normal] _Normal ("Normal", 2D) = "bump" {}
		_Normal_Strength ("Normal Strength", Float) = 1
		_UV_Tiling ("UV Tiling", Vector) = (1,1,0,0)
		_UV_Offset ("UV Offset", Vector) = (0,0,0,0)
		[Toggle(_USE_TRIPLANAR)] _USE_TRIPLANAR ("Use Triplanar", Float) = 0
		_Triplanar_Scale ("Triplanar Scale", Float) = 1
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] _XRMotionVectorsPass ("_XRMotionVectorsPass", Float) = 1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
		[HideInInspector] _BUILTIN_QueueOffset ("Float", Float) = 0
		[HideInInspector] _BUILTIN_QueueControl ("Float", Float) = -1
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
