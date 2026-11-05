// Full-screen UI wipe for level changes (HoleTransition): dark navy everywhere except a round opening, with a
// glowing cyan rim just outside it. The opening shrinks to nothing (the screen falls into the hole) and grows
// back on the new map. The image must cover the whole screen: its UV times _ScreenSize is the pixel position.
Shader "HoleGame/UI/HoleTransition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Color ("Fill", Color) = (0.043, 0.059, 0.18, 1)
        _RimColor ("Rim", Color) = (0.02, 0.8, 0.95, 1)
        _Center ("Centre (pixels)", Vector) = (540, 1170, 0, 0)
        _Radius ("Radius (pixels)", Float) = 0
        _Rim ("Rim width (pixels)", Float) = 26
        _ScreenSize ("Screen size (pixels)", Vector) = (1080, 2340, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _RimColor;
            float4 _Center;
            float _Radius;
            float _Rim;
            float4 _ScreenSize;

            struct A { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            V vert(A v)
            {
                V o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(V i) : SV_Target
            {
                float2 p = i.uv * _ScreenSize.xy;
                float d = distance(p, _Center.xy);
                // 0 inside the opening, 1 on the dark part (1.5 px soft edge).
                float dark = _Radius > 0.5 ? smoothstep(_Radius - 1.5, _Radius + 1.5, d) : 1.0;
                // Rim: brightest on the opening's edge, fading out over _Rim pixels into the dark.
                float rim = _Radius > 0.5 ? saturate(1.0 - (d - _Radius) / max(_Rim, 1.0)) * dark : 0.0;
                rim *= rim;
                fixed3 c = lerp(_Color.rgb, _RimColor.rgb, rim);
                return fixed4(c, dark * _Color.a);
            }
            ENDCG
        }
    }
}
