Shader "Hole/Ground Tiles" {
	// A ground drawn from surfaces instead of one big picture: each surface (lot concrete, paving, kerb, grass, asphalt,
	// white and yellow marks) has a signed distance map (sharp edges at any zoom, 0.5 = edge) and a small tiling
	// detail picture laid in world space. Lighting, shadows and night match "Hole/Master Shader".
	Properties {
		_SdfA ("SDF: R asphalt, G grass, B paving, A white", 2D) = "black" {}
		_SdfB ("SDF: R yellow, G kerb", 2D) = "black" {}
		_SdfRange ("SDF range (texels each side)", Float) = 8
		_TileRoad ("Asphalt detail", 2D) = "gray" {}
		_TileLot ("Lot concrete detail", 2D) = "gray" {}
		_TilePink ("Paving detail", 2D) = "gray" {}
		_TileGrass ("Grass detail", 2D) = "gray" {}
		_TileSize ("Tile size (m): road, lot, paving, grass", Vector) = (6, 12, 6, 10)
		_ColLot ("Lot concrete", Color) = (0.75, 0.67, 0.71, 1)
		_ColPink ("Paving", Color) = (0.86, 0.75, 0.76, 1)
		_ColKerb ("Kerb / pavement", Color) = (0.95, 0.86, 0.86, 1)
		_ColGrass ("Grass", Color) = (0.6, 0.84, 0.07, 1)
		_ColRoad ("Asphalt", Color) = (0.41, 0.4, 0.47, 1)
		_ColWhite ("White marks", Color) = (0.98, 0.96, 0.97, 1)
		_ColYellow ("Yellow marks", Color) = (0.99, 0.85, 0.17, 1)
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
			TEXTURE2D(_TileRoad); SAMPLER(sampler_TileRoad);
			TEXTURE2D(_TileLot); SAMPLER(sampler_TileLot);
			TEXTURE2D(_TilePink); SAMPLER(sampler_TilePink);
			TEXTURE2D(_TileGrass); SAMPLER(sampler_TileGrass);

			CBUFFER_START(UnityPerMaterial)
				float4 _SdfA_TexelSize;
				float _SdfRange;
				float4 _TileSize;
				half4 _ColLot, _ColPink, _ColKerb, _ColGrass, _ColRoad, _ColWhite, _ColYellow, _Color;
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
			half Cover(half s, float2 uv)
			{
				float d = (s - 0.5) * 2.0 * _SdfRange;                 // texels, positive inside
				float w = max(fwidth(d), 1e-4);
				return saturate(d / w + 0.5);
			}

			half4 frag(V i) : SV_Target
			{
				half4 a = SAMPLE_TEXTURE2D(_SdfA, sampler_SdfA, i.uv);
				half4 b = SAMPLE_TEXTURE2D(_SdfB, sampler_SdfB, i.uv);
				float2 w = i.posWS.xz;
				// Detail pictures are grey around 0.5: x2 keeps the surface colour on average.
				half dRoad = SAMPLE_TEXTURE2D(_TileRoad, sampler_TileRoad, w / _TileSize.x).r * 2;
				half dLot = SAMPLE_TEXTURE2D(_TileLot, sampler_TileLot, w / _TileSize.y).r * 2;
				half dPink = SAMPLE_TEXTURE2D(_TilePink, sampler_TilePink, w / _TileSize.z).r * 2;
				half dGrass = SAMPLE_TEXTURE2D(_TileGrass, sampler_TileGrass, w / _TileSize.w).r * 2;

				half3 c = _ColLot.rgb * dLot;
				c = lerp(c, _ColPink.rgb * dPink, Cover(a.b, i.uv));
				c = lerp(c, _ColKerb.rgb * lerp(1, dPink, 0.5), Cover(b.g, i.uv));
				c = lerp(c, _ColGrass.rgb * dGrass, Cover(a.g, i.uv));
				c = lerp(c, _ColRoad.rgb * dRoad, Cover(a.r, i.uv));
				c = lerp(c, _ColWhite.rgb, Cover(a.a, i.uv));
				c = lerp(c, _ColYellow.rgb, Cover(b.r, i.uv));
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
