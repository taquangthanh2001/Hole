Shader "Custom/Hints/UnlitTransparentBorder" {
	// Reconstructed by apk2unity: original shader code was not recoverable.
	// Property block is original so material values still bind; rendering is approximate.
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		[HDR] _Color ("Main Color", Vector) = (1,1,1,1)
		[Space(10)] [Header(Tiling Options)] [Toggle] _TileX ("Tile X (Repeat Horizontally)", Float) = 1
		[Toggle] _TileY ("Tile Y (Repeat Vertically)", Float) = 1
		[Space(10)] [Header(Movement UV Scrolling)] _SpeedX ("Speed X (U)", Float) = 0
		_SpeedY ("Speed Y (V)", Float) = 0
		_Rotation ("Base Texture Rotation (Degrees)", Range(0, 360)) = 0
		_RotationSpeed ("Rotation Speed", Float) = 0
		[Space(10)] [Header(Distortion (UV Displacement))] _DistortionTex ("Distortion Texture (B&W)", 2D) = "grey" {}
		_DistortionStrengthX ("Distortion Strength X", Range(0, 0.5)) = 0.05
		_DistortionSpeedX ("Distortion Scroll X", Float) = 0
		[Space(5)] _DistortionStrengthY ("Distortion Strength Y", Range(0, 0.5)) = 0.05
		_DistortionSpeedY ("Distortion Scroll Y", Float) = 0
		[Space(10)] [Header(Fade Along Width U Axis)] _SideAFade ("Side A Fade Width (0 = No Fade)", Range(0, 0.5)) = 0
		_SideAPower ("Side A Smoothness", Range(0.1, 5)) = 1
		[Space(5)] _SideBFade ("Side B Fade Width (0 = No Fade)", Range(0, 0.5)) = 0
		_SideBPower ("Side B Smoothness", Range(0.1, 5)) = 1
		_MaxUVX ("Side B UV Limit (adjust if Side B does nothing)", Float) = 1
		[Space(10)] [Header(Fade Along Length V Axis)] _YFadeStart ("Start and End Fade (0 = No Fade)", Range(0, 0.5)) = 0.2
		_PowerY ("Smoothness", Range(0.1, 5)) = 1
		_MaxUVY ("End UV Limit (adjust if end fade does nothing)", Float) = 1
		[Space(10)] _CoreOpacity ("Overall Opacity", Range(0, 1)) = 1
		[Space(10)] [Header(Opacity Pulse)] _PulseSpeed ("Pulse Speed (0 = Off)", Float) = 0
		_PulseMin ("Pulse Min Opacity", Range(0, 1)) = 0.2
		_PulseMax ("Pulse Max Opacity", Range(0, 1)) = 1
		[Space(10)] [Header(Color Pulse)] [Toggle] _UseColorPulse ("Enable Color Pulse?", Float) = 0
		_ColorPulseSpeed ("Color Pulse Speed (0 = Off)", Float) = 0
		[HDR] _PulseColor2 ("Alternate Color", Vector) = (1,0,0,1)
		_ColorBoost ("Global Color Boost (Glow)", Range(1, 10)) = 1
		[Space(10)] [Header(Rendering Options)] [Enum(Normal Alpha,10,Additive,1)] _BlendMode ("Blend Mode", Float) = 10
		[Space(10)] [Header(Debug)] [Toggle] _DebugUV ("Show Raw UVs (Red=U Width Green=V Length)", Float) = 0
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
		Tags { "LightMode"="SRPDefaultUnlit" }
		Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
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
