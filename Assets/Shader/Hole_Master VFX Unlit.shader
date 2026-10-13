Shader "Hole/Master VFX Unlit" {
	// Reconstructed by apk2unity: original shader code was not recoverable.
	// Property block is original so material values still bind; rendering is approximate.
	Properties {
		_MainTex ("Main Texture", 2D) = "white" {}
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		_Intensity ("Intensity", Float) = 1
		_MainPanning ("Main UV Scroll (XY)", Vector) = (0,0,0,0)
		[Enum(AlphaBlend,10,Additive,1,Premultiplied,0)] _Blendmode ("Blend Mode", Float) = 10
		[Toggle(_CHANNEL_TINT_ON)] _ChannelTintOn ("Channel Tint", Float) = 0
		[HDR] _TintColorR ("  Red Channel Colour", Vector) = (1,1,1,1)
		[HDR] _TintColorG ("  Green Channel Colour", Vector) = (1,1,1,1)
		[HDR] _TintColorB ("  Blue Channel Colour", Vector) = (1,1,1,1)
		[HDR] _TintColorA ("  Alpha Channel Colour", Vector) = (1,1,1,1)
		[Enum(TextureAlpha,0,OutlineMask,1,MasksOnly,2)] _TintAlphaMode ("  Alpha Channel Use", Float) = 0
		[Toggle] _TintNormalize ("  Normalize Overlap", Float) = 0
		[Toggle(_DISSOLVE_ON)] _DissolveOn ("Dissolve", Float) = 0
		_SecondTex ("  Dissolve Texture", 2D) = "white" {}
		_SecondPanning ("  UV Scroll (XY)", Vector) = (0,0,0,0)
		_DissolveAmount ("  Amount", Range(-1, 1)) = 1
		_DissolveSmoothness ("  Softness", Range(0.01, 0.5)) = 0.05
		[Toggle(_DISSOLVE_RED_CHANNEL)] _DissolveRedChannel ("  Use Red Channel", Float) = 0
		[Toggle(_MASK_ON)] _MaskOn ("Mask", Float) = 0
		_MaskTex ("  Mask Texture (R)", 2D) = "white" {}
		[Toggle(_DISTORTION_ON)] _DistortOn ("Distortion", Float) = 0
		_DistortTex ("  Noise Texture", 2D) = "gray" {}
		_NoiseAmount ("  Noise Amount", Range(-0.15, 0.15)) = 0
		_ThirdPanning ("  UV Scroll (XY)", Vector) = (0,0,0,0)
		[Toggle(_USE_CUSTOM)] _UseCustom ("Custom Particle Data", Float) = 0
		[Toggle(_BILLBOARD_ON)] _BillboardOn ("Billboard", Float) = 0
		[Toggle(_BILLBOARD_CYLINDRICAL)] _BillboardCylindrical ("  Cylindrical (Y-axis locked)", Float) = 0
		[Toggle(_FRESNEL_ON)] _FresnelOn ("Fresnel", Float) = 0
		_FresnelPower ("  Rim Power", Range(0.1, 10)) = 2
		[HDR] _FresnelColor ("  Rim Colour (A = edge-fade)", Vector) = (1,1,1,0)
		_EdgeFadePower ("  Edge Fade Power", Range(0.1, 10)) = 2
		_EdgeFadeContrast ("  Edge Fade Contrast", Range(1, 10)) = 1
		[Toggle(_WALL_RING_ON)] _WallRingOn ("Wall Ring", Float) = 0
		_WRFadeHeight ("  Fade Height", Range(0.1, 1)) = 0.85
		_WRWaveSpeed ("  Wave Speed", Float) = 1
		_WRWaveAmplitude ("  Wave Amplitude", Range(0, 0.5)) = 0.05
		_WRWaveFrequency ("  Wave Frequency", Float) = 3
		[Toggle(_BLACK_ALPHA_ON)] _BlackAlphaOn ("Black to Alpha", Float) = 0
		[HideInInspector] _SrcBlend ("__src", Float) = 5
		[HideInInspector] _DstBlend ("__dst", Float) = 10
		[Toggle] _ZWrite ("ZWrite", Float) = 0
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
		[Enum(UnityEngine.Rendering.CullMode)] _CullMode ("Cull Mode", Float) = 0
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
		Tags { "LightMode"="SRPDefaultUnlit" }
		Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull [_CullMode]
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
