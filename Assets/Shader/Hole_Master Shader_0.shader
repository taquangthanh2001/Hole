Shader "Hole/Master Shader" {
	// Rewritten for the new game: the original source was not recoverable from the APK.
	// Property block and _MS_* keywords match the original materials so existing assets keep working.
	// Casts and receives main-light shadows (toon style: shadowed areas are tinted, never black).
	Properties {
		_MainTex ("Main Texture", 2D) = "white" {}
		_Matcap ("Matcap Texture", 2D) = "white" {}
		_Color ("Main Color", Vector) = (1,1,1,1)
		_ColorSource ("", Float) = 0
		_LightingMode ("", Float) = 0
		_BoneTex ("Bone Texture", 2D) = "white" {}
		_TextureWidth ("Bone Texture Width", Float) = 256
		_TextureLength ("Bone Texture Length", Float) = 1114
		_VATPosTex ("VAT Position Texture", 2D) = "black" {}
		_VATVertexCount ("VAT Vertex Count", Float) = 0
		_VATAtlasHeight ("VAT Atlas Height", Float) = 0
		_VATFrameStart ("VAT Frame Start", Float) = 0
		_VATFrameCount ("VAT Frame Count", Float) = 0
		_VATSpeed ("VAT Speed (fps)", Float) = 30
		_VATTimeOffset ("VAT Time Offset", Float) = 0
		_VATPosMin ("VAT Position Min", Vector) = (0,0,0,0)
		_VATPosMax ("VAT Position Max", Vector) = (0,0,0,0)
		[HideInInspector] _SrcBlend ("Src Blend", Float) = 1
		[HideInInspector] _DstBlend ("Dst Blend", Float) = 0
		[HideInInspector] _ZWrite ("ZWrite", Float) = 1
		[HideInInspector] _OverrideTransparency ("Override Transparency", Float) = 0.5
		_MinTransparency ("MinTransparency", Float) = 0
		_MaxTransparency ("MaxTransparency", Float) = 0.5
		_FadeDistanceMin ("FadeDistanceMin", Float) = 10
		_FadeDistanceMax ("FadeDistanceMax", Float) = 19
		[HideInInspector] _GradientParams0 ("Gradient Params 0 (MinY, InvRangeY, Exponent, Enabled)", Vector) = (0,1,1,0)
		[HideInInspector] _GradientParams1 ("Gradient Params 1 (AlphaBottom, AlphaTop)", Vector) = (0,1,0,0)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

		HLSLINCLUDE
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			TEXTURE2D(_Matcap); SAMPLER(sampler_Matcap);
			TEXTURE2D(_VATPosTex); SAMPLER(sampler_VATPosTex);

			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_ST;
				float4 _Color;
				float4 _VATPosTex_TexelSize;
				float _VATVertexCount, _VATAtlasHeight, _VATFrameStart, _VATFrameCount, _VATSpeed, _VATTimeOffset;
				float4 _VATPosMin, _VATPosMax;
				float _MinTransparency, _MaxTransparency;
			CBUFFER_END

			// Night maps (NightMode): 0 = day. Globals, so no extra variants and no per-material state.
			half _NightAmount;
			half4 _NightTint;

			// Everything dims to the night tint except bright saturated colours (neon trims, lit windows, lamp
			// heads), which keep their daytime brightness as if they glowed. Greens (grass, trees) do not glow.
			half3 ApplyNight(half3 c)
			{
				half mx = max(c.r, max(c.g, c.b));
				half mn = min(c.r, min(c.g, c.b));
				half sat = (mx - mn) / max(mx, 0.001);
				half green = saturate((c.g - max(c.r, c.b)) * 12.0);   // lime / yellow-green grass too, not just pure green
				half neon = smoothstep(0.5, 0.8, sat) * smoothstep(0.45, 0.75, mx) * (1.0 - green);
				half3 night = lerp(c * _NightTint.rgb, c * 1.1, neon);
				return lerp(c, night, _NightAmount);
			}

			// Object-space position, animated by the vertex-animation texture when _MS_USE_VAT is on.
			float3 AnimatedPosition(float3 p, uint vid)
			{
				#if defined(_MS_USE_VAT)
				if (_VATVertexCount > 0 && _VATFrameCount > 0)
				{
					float width = max(_VATPosTex_TexelSize.z, 1);
					float height = max(_VATAtlasHeight, max(_VATPosTex_TexelSize.w, 1));
					float rowsPerFrame = ceil(_VATVertexCount / width);
					float frame = floor(fmod(_Time.y * _VATSpeed + _VATTimeOffset, _VATFrameCount));
					float id = vid;
					float row = (_VATFrameStart + frame) * rowsPerFrame + floor(id / width);
					float col = fmod(id, width);
					float2 uv = float2((col + 0.5) / width, (row + 0.5) / height);
					float3 s = SAMPLE_TEXTURE2D_LOD(_VATPosTex, sampler_VATPosTex, uv, 0).rgb;
					float3 vp = lerp(_VATPosMin.xyz, _VATPosMax.xyz, s);
					p = p + vp; // atlas stores offsets from the rest pose
				}
				#endif
				return p;
			}
		ENDHLSL

		Pass {
			Tags { "LightMode"="UniversalForward" }
			Cull Back
			Blend [_SrcBlend] [_DstBlend]
			ZWrite [_ZWrite]
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.5
			#pragma shader_feature_local _MS_USE_TEXTURE
			#pragma shader_feature_local _MS_USE_VERTEX_COLOR
			#pragma shader_feature_local _MS_USE_MATCAP
			#pragma shader_feature_local _MS_USE_GLOW
			#pragma shader_feature_local _MS_FORCE_UNLIT
			#pragma shader_feature_local _MS_USE_VAT
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			struct A {
				float4 pos : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 normal : NORMAL;
				uint vid : SV_VertexID;
			};
			struct V {
				float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR;
				float3 normalWS : TEXCOORD1; float3 normalVS : TEXCOORD2; float3 posWS : TEXCOORD3;
			};

			V vert(A v) {
				V o;
				float3 p = AnimatedPosition(v.pos.xyz, v.vid);
				o.posWS = TransformObjectToWorld(p);
				o.pos = TransformWorldToHClip(o.posWS);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color;
				o.normalWS = TransformObjectToWorldNormal(v.normal);
				o.normalVS = mul((float3x3)UNITY_MATRIX_V, o.normalWS);
				return o;
			}

			half4 frag(V i) : SV_Target {
				half4 c = _Color;
				#if defined(_MS_USE_TEXTURE)
					c *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
				#endif
				#if defined(_MS_USE_VERTEX_COLOR)
					c *= i.color;
				#endif
				#if defined(_MS_USE_MATCAP)
					float2 mc = normalize(i.normalVS).xy * 0.5 + 0.5;
					c.rgb *= SAMPLE_TEXTURE2D(_Matcap, sampler_Matcap, mc).rgb * 1.2;
				#endif
				#if !defined(_MS_FORCE_UNLIT) && !defined(_MS_USE_GLOW) && !defined(_MS_USE_MATCAP)
					// Soft toon-ish lighting: sides darker than tops, never pitch black.
					float3 n = normalize(i.normalWS);
					Light l = GetMainLight();
					float ndl = saturate(dot(n, l.direction));
					float up = saturate(n.y);
					half shade = lerp(0.66, 1.0, saturate(ndl * 0.7 + up * 0.5));
					c.rgb *= shade;
				#endif
				{
					// Cast shadows from the main light, tinted cool instead of black. Applies to every variant:
					// the ground and most props use the unlit "glow" variant.
					// Realtime shadow faded out towards the shadow distance (outside the map it would sample garbage).
					half atten = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.posWS));
					atten = lerp(atten, 1.0, GetMainLightShadowFade(i.posWS));
					c.rgb *= lerp(half3(0.62, 0.64, 0.76), half3(1, 1, 1), atten);
				}
				// Alpha always comes from the colour: opaque materials blend One/Zero so it is ignored there,
				// and the occluder fade (a runtime material) cannot rely on a shader_feature keyword,
				// whose variant is stripped from player builds.
				if (_NightAmount > 0.001) c.rgb = ApplyNight(c.rgb);
				c.a = saturate(c.a);
				return c;
			}
			ENDHLSL
		}

		Pass {
			Name "ShadowCaster"
			Tags { "LightMode"="ShadowCaster" }
			ZWrite On
			ZTest LEqual
			ColorMask 0
			Cull Back
			HLSLPROGRAM
			#pragma vertex shadowVert
			#pragma fragment shadowFrag
			#pragma target 3.5
			#pragma shader_feature_local _MS_USE_VAT
			#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

			float3 _LightDirection;
			float3 _LightPosition;

			struct A { float4 pos : POSITION; float3 normal : NORMAL; uint vid : SV_VertexID; };
			struct V { float4 pos : SV_POSITION; };

			V shadowVert(A v) {
				V o;
				float3 posWS = TransformObjectToWorld(AnimatedPosition(v.pos.xyz, v.vid));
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
