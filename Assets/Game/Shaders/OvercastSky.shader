Shader "HollowHalls/OvercastSky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.07,0.1,0.15,1)
        _Zenith ("Zenith", Color) = (0.012,0.02,0.04,1)
        _CloudColor ("Cloud", Color) = (0.11,0.14,0.19,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 direction : TEXCOORD0; };
            float4 _Horizon, _Zenith, _CloudColor;
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.direction = v.vertex.xyz;
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float2 uv = d.xz / (abs(d.y) + .25) * 2.3 + _Time.y * .003;
                float cloud = noise(uv)*.55 + noise(uv*2.1)*.3 + noise(uv*4.2)*.15;
                float3 sky = lerp(_Horizon.rgb,_Zenith.rgb,saturate(d.y));
                sky = lerp(sky,_CloudColor.rgb,smoothstep(.25,.85,cloud)*.7);
                float moon = pow(saturate(dot(d,normalize(float3(-.4,.5,.6)))),600);
                sky += moon * .32 * (1-cloud);
                return float4(sky,1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
