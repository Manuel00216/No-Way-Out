// Soft studio shading for what the player holds. It ignores scene lights, so the flashlight
// beam cannot burn the hands white at arm's length.
Shader "NoWayOut/Hands"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _BaseMap ("Picture", 2D) = "white" {}
        _Cutoff ("Leave out below", Float) = 0
        _Shine ("Shine", Range(0, 1)) = 0.15
        _Soft ("Warmth under the skin", Range(0, 1)) = 0
        _Glow ("Glow", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _Cutoff;
                float4 _Glow;
                float _Shine;
                float _Soft;
            CBUFFER_END
            // How brightly the hands are lit, set by the game from the flashlight.
            float _HandLight;

            struct Input { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 colour : COLOR; };
            struct Varying { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float3 view : TEXCOORD1; float2 uv : TEXCOORD2; float4 colour : COLOR; };

            Varying Vert(Input input)
            {
                Varying o;
                float3 world = TransformObjectToWorld(input.position.xyz);
                o.position = TransformWorldToHClip(world);
                // Light is fixed to the camera, as in a film close-up.
                o.normal = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(input.normal));
                o.view = -TransformWorldToView(world);
                o.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.colour = input.colour;
                return o;
            }

            half4 Frag(Varying i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(i.view);
                float3 key = normalize(float3(-0.45, 0.65, 0.6));
                float4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(picture.a - _Cutoff);
                float3 albedo = picture.rgb * _BaseColor.rgb * i.colour.rgb;

                float wrap = saturate((dot(n, key) + 0.45) / 1.45);
                float3 ambient = lerp(float3(0.10, 0.11, 0.14), float3(0.24, 0.26, 0.30), n.y * 0.5 + 0.5);
                float3 light = ambient + float3(0.82, 0.78, 0.72) * wrap * wrap;
                // Skin lets a little red through where the light turns away.
                light += float3(0.16, 0.035, 0.015) * _Soft * saturate(1 - abs(dot(n, key) - 0.05) * 1.8);

                float rim = pow(saturate(1 - dot(n, v)), 3);
                float spark = pow(saturate(dot(n, normalize(key + v))), lerp(12, 90, _Shine)) * _Shine;
                float strength = max(_HandLight, 0.3);
                float3 colour = albedo * light * strength
                              + (float3(0.20, 0.27, 0.38) * rim * 0.35 + spark) * strength
                              + _Glow.rgb;
                return half4(colour, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Unlit/DEPTHONLY"
    }
}
