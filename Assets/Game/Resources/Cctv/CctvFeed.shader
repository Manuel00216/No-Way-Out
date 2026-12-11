// The look of a security-camera feed: grey-green, grain, scan lines, a little flicker and a rolling glitch.
// Used only by the CCTV monitor's picture tiles. Free: written for this game, no outside asset.
Shader "HollowHalls/CctvFeed"
{
    Properties
    {
        _MainTex ("Feed", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Gain ("Gain", Float) = 1.9
        _Dark ("Dark", Range(0,1)) = 0
        _Burst ("Static burst", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _Grain ("Grain", Float) = 0.07
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Gain, _Dark, _Burst, _Seed, _Grain;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash (float2 p)
            {
                float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = floor(_Time.y * 12.0);
                float2 uv = i.uv;

                // Now and then a band of lines slips sideways; a static burst tears the whole picture.
                float band = floor(uv.y * 36.0);
                float glitch = step(0.94, hash(float2(band, t + _Seed)));
                uv.x += (hash(float2(band + 7.0, t)) - 0.5) * (0.0025 + glitch * 0.03 + _Burst * 0.08);

                float3 c = tex2D(_MainTex, uv).rgb;
                float l = dot(c, float3(0.299, 0.587, 0.114));
                float3 col = lerp(c, float3(l, l, l), 0.7) * float3(0.82, 1.0, 0.9);
                col *= _Gain * (1.0 - _Dark);

                // A faint flicker of the whole picture.
                col *= 1.0 + (hash(float2(t, 3.7 + _Seed)) - 0.5) * 0.08;

                // Scan lines, one dark and one bright for every pixel row of the feed.
                col *= 0.86 + 0.14 * sin(i.uv.y * 144.0 * 6.2831853);

                // Darker corners, like an old lens.
                float2 d = i.uv - 0.5;
                col *= saturate(1.0 - dot(d, d) * 1.25);

                // Grain, heavier when the building is dark.
                float n = hash(i.uv * float2(256.0, 144.0) + frac(_Time.y * 5.0) * 91.0 + _Seed * 17.0) - 0.5;
                col += n * (_Grain + _Dark * 0.14);

                // Static, for when the feed is switched or has no signal.
                float sn = hash(i.uv * float2(320.0, 180.0) + t * 7.0 + _Seed);
                col = lerp(col, float3(sn, sn, sn) * 0.8, _Burst);

                return fixed4(saturate(col) * i.color.rgb, i.color.a);
            }
            ENDCG
        }
    }
}
