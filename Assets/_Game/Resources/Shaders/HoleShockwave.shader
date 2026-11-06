// Size-up shockwave: a soft bright ring on the ground that expands and fades (SizeUpGlow).
Shader "Hole/Shockwave"
{
	Properties
	{
		_Color ("Colour", Color) = (1, 0.92, 0.65, 1)
		_Intensity ("Intensity", Float) = 1
		_Ring ("Ring radius (0..1 of the quad)", Float) = 0.5
		_Width ("Ring width (0..1 of the quad)", Float) = 0.06
	}
	SubShader
	{
		Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass
		{
			Tags { "LightMode"="SRPDefaultUnlit" }
			Blend One One
			ZWrite Off
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			CBUFFER_START(UnityPerMaterial)
				half4 _Color;
				half _Intensity;
				half _Ring;
				half _Width;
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
				half d = abs(length(i.uv) - _Ring) / max(0.001, _Width);
				half glow = saturate(1 - d);
				glow *= glow;
				return half4(_Color.rgb * glow * _Intensity, 0);
			}
			ENDHLSL
		}
	}
}
