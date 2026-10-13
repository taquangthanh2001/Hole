Shader "Hole/Master Shader" {
	// Rewritten for the new game: the original source was not recoverable from the APK.
	// Property block and _MS_* keywords match the original materials so existing assets keep working.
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
			#pragma shader_feature_local _MS_IS_TRANSPARENT
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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

			struct A {
				float4 pos : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 normal : NORMAL;
				uint vid : SV_VertexID;
			};
			struct V {
				float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR;
				float3 normalWS : TEXCOORD1; float3 normalVS : TEXCOORD2;
			};

			V vert(A v) {
				V o;
				float3 p = v.pos.xyz;
				#if defined(_MS_USE_VAT)
				if (_VATVertexCount > 0 && _VATFrameCount > 0)
				{
					float width = max(_VATPosTex_TexelSize.z, 1);
					float height = max(_VATAtlasHeight, max(_VATPosTex_TexelSize.w, 1));
					float rowsPerFrame = ceil(_VATVertexCount / width);
					float frame = floor(fmod(_Time.y * _VATSpeed + _VATTimeOffset, _VATFrameCount));
					float id = v.vid;
					float row = (_VATFrameStart + frame) * rowsPerFrame + floor(id / width);
					float col = fmod(id, width);
					float2 uv = float2((col + 0.5) / width, (row + 0.5) / height);
					float3 s = SAMPLE_TEXTURE2D_LOD(_VATPosTex, sampler_VATPosTex, uv, 0).rgb;
					float3 vp = lerp(_VATPosMin.xyz, _VATPosMax.xyz, s);
					p = v.pos.xyz + vp; // atlas stores offsets from the rest pose
				}
				#endif
				o.pos = TransformObjectToHClip(p);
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
				#if defined(_MS_IS_TRANSPARENT)
					c.a = saturate(c.a);
				#else
					c.a = 1;
				#endif
				return c;
			}
			ENDHLSL
		}
	}
	Fallback Off
}
