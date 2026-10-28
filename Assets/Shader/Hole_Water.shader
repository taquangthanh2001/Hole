Shader "Hole/Water" {
	// Rewritten stylised water (the ripped shader code was lost). The property block keeps the original names
	// so the map materials still bind: Color1 shallow, Color2 deep, Color3 foam, WaterMasks R = cell lines,
	// G = slow noise, B = fine noise. Shore distance comes from WaterShore (global _ShoreTex) since the
	// pipeline has no depth texture.
	Properties {
		_WaterMasks ("WaterMasks", 2D) = "white" {}
		_Color1 ("Color1 (shallow)", Vector) = (0.25,0.81,1,1)
		_Color2 ("Color2 (deep)", Vector) = (0.04,0.48,0.88,1)
		_Color3 ("Color3 (foam)", Vector) = (1,1,1,1)
		_WaveFalloff ("Wave Falloff", Float) = 3
		_WaveThickness ("Wave Thickness", Range(0.01, 1)) = 0.3
		_WaveReach ("Wave Reach", Range(0.01, 1)) = 0.3
		_DepthFalloff ("Depth Falloff", Float) = 1
		_CausticScale ("Cell Lines Scale", Float) = 0.07
		_CausticStrength ("Cell Lines Strength", Range(0, 1)) = 0.45
		_FlowSpeed ("Flow Speed", Float) = 1
		_BoundsMask ("BoundsMask", 2D) = "white" {}
		[Toggle] _BoundsOverlayEnabled ("BoundsOverlayEnabled", Float) = 1
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
		Pass {
			Tags { "LightMode"="UniversalForward" }
			Cull Back
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.0
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			TEXTURE2D(_WaterMasks); SAMPLER(sampler_WaterMasks);
			// Set globally by WaterShore: R = distance to land (0 at the shore, 1 at ShoreRange metres).
			TEXTURE2D(_ShoreTex); SAMPLER(sampler_ShoreTex);
			float4 _ShoreRect;   // minX, minZ, 1/width, 1/height (world metres)
			float _ShoreEnabled;
			half _NightAmount;   // NightMode globals, as in Hole/Master Shader
			half4 _NightTint;

			CBUFFER_START(UnityPerMaterial)
				float4 _WaterMasks_ST;
				half4 _Color1, _Color2, _Color3;
				float _WaveFalloff, _WaveThickness, _WaveReach, _DepthFalloff;
				float _CausticScale, _CausticStrength, _FlowSpeed;
				float _BoundsOverlayEnabled;
			CBUFFER_END

			struct A { float4 pos : POSITION; };
			struct V { float4 pos : SV_POSITION; float3 posWS : TEXCOORD0; };

			V vert(A v)
			{
				V o;
				o.posWS = TransformObjectToWorld(v.pos.xyz);
				o.pos = TransformWorldToHClip(o.posWS);
				return o;
			}

			half Mask(float2 uv, int channel)
			{
				half4 m = SAMPLE_TEXTURE2D(_WaterMasks, sampler_WaterMasks, uv);
				return channel == 0 ? m.r : channel == 1 ? m.g : m.b;
			}

			half4 frag(V i) : SV_Target
			{
				float2 wp = i.posWS.xz;
				float t = _Time.y * _FlowSpeed;

				// Shore distance: 0 at the waterline, 1 in open water.
				half d = 1;
				if (_ShoreEnabled > 0.5)
				{
					float2 suv = (wp - _ShoreRect.xy) * _ShoreRect.zw;
					d = SAMPLE_TEXTURE2D(_ShoreTex, sampler_ShoreTex, suv).r;
				}

				// Two noises drift in different directions and bend the cell lines so they wobble like refracted light.
				half slow = Mask(wp * 0.015 + t * float2(0.006, 0.004), 1);
				half fine = Mask(wp * 0.045 - t * float2(0.012, 0.009), 2);
				float2 bend = (float2(slow, fine) - 0.5) * 0.35;
				half lines = Mask(wp * _CausticScale + bend + t * float2(0.008, 0.005), 0);
				lines = smoothstep(0.35, 0.75, lines);

				// Base colour: shallow near land, deep further out, with a slow brightness swell.
				// Shallow tint only in the first ~4 m: wider, it read as a glow around the coast.
				half depth = saturate(pow(saturate(d * 3.0), max(0.1, _DepthFalloff)));
				half3 shallow = _Color1.rgb, deep = _Color2.rgb, foamCol = _Color3.rgb;
				half3 col = lerp(shallow, deep, depth);
				col *= 0.94 + slow * 0.12;
				col = lerp(col, foamCol, lines * _CausticStrength * lerp(1.0, 0.55, depth));

				// Foam: a solid ragged rim on the shore plus bands rolling in towards it.
				half s = d / max(0.01, _WaveReach);
				// Thin and ragged, lapping in and out a little over time (a thick even band read as a sticker outline).
				half lap = sin(t * 1.3 + slow * 9.0) * 0.025;
				half rim = 1 - smoothstep(0.04, 0.1, s + (fine - 0.5) * 0.22 + lap);
				half phase = frac(s * 1.4 + t * 0.35);
				half band = smoothstep(0.0, 0.06, phase) * (1 - smoothstep(_WaveThickness * 0.5, _WaveThickness * 0.5 + 0.06, phase));
				band *= pow(saturate(1 - s), _WaveFalloff * 0.5) * smoothstep(0.35, 0.55, fine + slow * 0.4);
				half foam = saturate(max(rim, band * 0.6)) * (_ShoreEnabled > 0.5 ? 1 : 0);
				col = lerp(col, foamCol, foam);

				// Small glints in open water.
				half glint = Mask(wp * 0.11 + t * float2(-0.02, 0.025), 2) * Mask(wp * 0.09 - t * float2(0.017, -0.011), 2);
				col += smoothstep(0.42, 0.5, glint) * 0.35 * depth;

				// Shadows from boats, bridges and buildings on the water.
				half atten = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.posWS));
				atten = lerp(atten, 1.0, GetMainLightShadowFade(i.posWS));
				col *= lerp(0.7, 1.0, atten);
				// Night: dark water, the foam keeps a little moonlight.
				col = lerp(col, col * _NightTint.rgb * (1.0 + foam * 0.8), _NightAmount);
				return half4(col, 1);
			}
			ENDHLSL
		}
	}
	Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
