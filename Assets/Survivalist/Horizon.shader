Shader "Survivalist/Horizon"
{
    Properties
    {
        _Horizon ("Haze", Color) = (0.58, 0.50, 0.40, 1)
        _Zenith ("Sky", Color) = (0.22, 0.28, 0.31, 1)
        _SunColor ("Sun", Color) = (1, 0.81, 0.61, 1)
        _SunDirection ("Sun direction", Vector) = (0.54, 0.32, 0.78, 0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon;
                half4 _Zenith;
                half4 _SunColor;
                float4 _SunDirection;
            CBUFFER_END

            struct SkyVertex
            {
                float4 position : POSITION;
            };

            struct SkyInterpolators
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            SkyInterpolators Vert(SkyVertex input)
            {
                SkyInterpolators output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.direction = input.position.xyz;
                return output;
            }

            half4 Frag(SkyInterpolators input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half height = saturate(direction.y);
                half blend = smoothstep(0.01, 0.74, height);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, blend);

                float2 skyPlane = direction.xz / (0.52 + height);
                half streak = sin(skyPlane.x * 8 + sin(skyPlane.y * 3.2) * 1.8)
                    * sin(skyPlane.y * 12 + skyPlane.x * 4.1);
                half cloud = smoothstep(0.21, 0.79, streak) * smoothstep(0.025, 0.23, height) * (1 - blend);
                sky = lerp(sky, _Horizon.rgb * 0.73, cloud * 0.42);
                half sun = saturate(dot(direction, _SunDirection.xyz));
                half glow = smoothstep(0.79, 1.00, sun) * 0.34;
                half disk = smoothstep(0.9984, 0.9991, sun) * 0.42;
                return half4(sky + _SunColor.rgb * (glow + disk), 1);
            }
            ENDHLSL
        }
    }
}
