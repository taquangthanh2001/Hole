Shader "Hole/Ground Surfaces" {
	// Sharp ground for any map (Docs/LevelData/ExcelMaps/tools/ground_tiles_auto.py): surface 0 is the base, surfaces
	// 1-7 each have a signed distance map (0.5 = edge, crisp at any zoom) in _SdfA (RGBA) and _SdfB (RGB), drawn in
	// that order. Every surface gets a world-space detail tile: soft grain, or pavers. Lighting, shadows and night
	// match "Hole/Ground Tiles" (Map 1).
	Properties {
		_SdfA ("SDF surfaces 1-4", 2D) = "black" {}
		_SdfB ("SDF surfaces 5-7", 2D) = "black" {}
		_SdfRange ("SDF range (texels each side)", Float) = 8
		_TileGrain ("Grain detail", 2D) = "gray" {}
		_DetailRatio ("Picture detail (0.5 = none)", 2D) = "gray" {}
		_TilePavers ("Pavers detail", 2D) = "gray" {}
		_TileSize ("Tile size (m): grain, pavers", Vector) = (9, 4, 0, 0)
		_Col0 ("Surface 0", Color) = (1, 1, 1, 1)
		_Det0 ("Surface 0 detail: x pavers 0/1, y strength", Vector) = (0, 0.05, 0, 0)
		_Col1 ("Surface 1", Color) = (1, 1, 1, 1)
		_Det1 ("Surface 1 detail: x pavers 0/1, y strength", Vector) = (0, 0.05, 0, 0)
		_Col2 ("Surface 2", Color) = (1, 1, 1, 1)
		_Det2 ("Surface 2 detail: x pavers 0/1, y strength", Vector) = (0, 0.05, 0, 0)
		_Col3 ("Surface 3", Color) = (1, 1, 1, 1)
		_Det3 ("Surface 3 detail: x pavers 0/1, y strength", Vector) = (0, 0.05, 0, 0)
		_Col4 ("Surface 4", Color) = (1, 1, 1, 1)
		_Det4 ("Surface 4 detail: x pavers 0/1, y strength", Vector) = (0, 0.05, 0, 0)
		_Col5 ("Surface 5", Color) = (1, 1, 1, 1)
		_Det5 ("Surface 5 detail: x pavers 0/1, y strength", Vector) = (0, 0.05, 0, 0)
		_Col6 ("Surface 6", Color) = (1, 1, 1, 1)
		_Det6 ("Surface 6 detail: x pavers 0/1, y strength", Vector) = (0, 0.05, 0, 0)
		_Col7 ("Surface 7", Color) = (1, 1, 1, 1)
		_Det7 ("Surface 7 detail: x pavers 0/1, y strength", Vector) = (0, 0.05, 0, 0)
		_Color ("Tint", Color) = (1, 1, 1, 1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

		Pass {
			Tags { "LightMode"="UniversalForward" }
			Cull Back
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.5
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			TEXTURE2D(_SdfA); SAMPLER(sampler_SdfA);
			TEXTURE2D(_SdfB); SAMPLER(sampler_SdfB);
			TEXTURE2D(_DetailRatio); SAMPLER(sampler_DetailRatio);
			TEXTURE2D(_TileGrain); SAMPLER(sampler_TileGrain);
			TEXTURE2D(_TilePavers); SAMPLER(sampler_TilePavers);

			CBUFFER_START(UnityPerMaterial)
				float4 _SdfA_TexelSize;
				float _SdfRange;
				float4 _TileSize;
				half4 _Col0, _Col1, _Col2, _Col3, _Col4, _Col5, _Col6, _Col7;
				float4 _Det0, _Det1, _Det2, _Det3, _Det4, _Det5, _Det6, _Det7;
				half4 _Color;
			CBUFFER_END

			half _NightAmount;
			half4 _NightTint;

			half3 ApplyNight(half3 c)
			{
				half mx = max(c.r, max(c.g, c.b));
				half mn = min(c.r, min(c.g, c.b));
				half sat = (mx - mn) / max(mx, 0.001);
				half green = saturate((c.g - max(c.r, c.b)) * 12.0);
				half neon = smoothstep(0.5, 0.8, sat) * smoothstep(0.45, 0.75, mx) * (1.0 - green);
				half3 night = lerp(c * _NightTint.rgb, c * 1.1, neon);
				return lerp(c, night, _NightAmount);
			}

			struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float3 normal : NORMAL; };
			struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 posWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

			V vert(A v)
			{
				V o;
				o.posWS = TransformObjectToWorld(v.pos.xyz);
				o.pos = TransformWorldToHClip(o.posWS);
				o.uv = v.uv;
				o.normalWS = TransformObjectToWorldNormal(v.normal);
				return o;
			}

			// Coverage of a surface from its distance value: a one-pixel-wide anti-aliased edge at any zoom.
			half Cover(half s)
			{
				float d = (s - 0.5) * 2.0 * _SdfRange;
				float w = max(fwidth(d), 1e-4);
				return saturate(d / w + 0.5);
			}

			// A surface's colour with its detail: tiles are grey around 0.5, so the colour stays the same on average.
			half3 Surface(half4 col, float4 det, half grain, half pavers)
			{
				half t = det.x > 0.5 ? pavers : grain;
				return col.rgb * (1.0 + (t - 0.5) * 2.0 * det.y * 2.0);
			}

			half4 frag(V i) : SV_Target
			{
				half4 a = SAMPLE_TEXTURE2D(_SdfA, sampler_SdfA, i.uv);
				half4 b = SAMPLE_TEXTURE2D(_SdfB, sampler_SdfB, i.uv);
				float2 w = i.posWS.xz;
				half grain = SAMPLE_TEXTURE2D(_TileGrain, sampler_TileGrain, w / _TileSize.x).r;
				half pavers = SAMPLE_TEXTURE2D(_TilePavers, sampler_TilePavers, w / _TileSize.y).r;

				half3 c = Surface(_Col0, _Det0, grain, pavers);
				c = lerp(c, Surface(_Col1, _Det1, grain, pavers), Cover(a.r));
				c = lerp(c, Surface(_Col2, _Det2, grain, pavers), Cover(a.g));
				c = lerp(c, Surface(_Col3, _Det3, grain, pavers), Cover(a.b));
				c = lerp(c, Surface(_Col4, _Det4, grain, pavers), Cover(a.a));
				c = lerp(c, Surface(_Col5, _Det5, grain, pavers), Cover(b.r));
				c = lerp(c, Surface(_Col6, _Det6, grain, pavers), Cover(b.g));
				c = lerp(c, Surface(_Col7, _Det7, grain, pavers), Cover(b.b));
				// Pavers and soft shades of the ground picture; the edges stay those of the distance maps.
				c *= SAMPLE_TEXTURE2D(_DetailRatio, sampler_DetailRatio, i.uv).rgb * 2.0;
				c *= _Color.rgb;

				// Same soft toon light as the Master Shader (lit variant).
				float3 n = normalize(i.normalWS);
				Light l = GetMainLight();
				float ndl = saturate(dot(n, l.direction));
				float up = saturate(n.y);
				c *= lerp(0.66, 1.0, saturate(ndl * 0.7 + up * 0.5));
				half atten = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.posWS));
				atten = lerp(atten, 1.0, GetMainLightShadowFade(i.posWS));
				c *= lerp(half3(0.62, 0.64, 0.76), half3(1, 1, 1), atten);
				if (_NightAmount > 0.001) c = ApplyNight(c);
				return half4(c, 1);
			}
			ENDHLSL
		}

		Pass {
			Name "ShadowCaster"
			Tags { "LightMode"="ShadowCaster" }
			ZWrite On ZTest LEqual ColorMask 0 Cull Back
			HLSLPROGRAM
			#pragma vertex shadowVert
			#pragma fragment shadowFrag
			#pragma target 3.5
			#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
			float3 _LightDirection;
			float3 _LightPosition;
			struct A { float4 pos : POSITION; float3 normal : NORMAL; };
			struct V { float4 pos : SV_POSITION; };
			V shadowVert(A v)
			{
				V o;
				float3 posWS = TransformObjectToWorld(v.pos.xyz);
				float3 normalWS = TransformObjectToWorldNormal(v.normal);
				#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
					float3 lightDir = normalize(_LightPosition - posWS);
				#else
					float3 lightDir = _LightDirection;
				#endif
				float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, lightDir));
				#if UNITY_REVERSED_Z
					cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
				#else
					cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
				#endif
				o.pos = cs;
				return o;
			}
			half4 shadowFrag(V i) : SV_Target { return 0; }
			ENDHLSL
		}
	}
	Fallback Off
}
