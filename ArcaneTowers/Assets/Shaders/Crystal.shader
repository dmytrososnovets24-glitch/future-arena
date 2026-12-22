// Кристал-реактор: різкі грані, глибина всередині, блиск на краях і повільне «дихання» світла.
Shader "Arena/Crystal"
{
    Properties
    {
        _Deep ("Deep colour", Color) = (0.02,0.16,0.5,1)
        _Main ("Main colour", Color) = (0.16,0.7,1,1)
        _Light ("Edge light", Color) = (0.8,0.97,1,1)
        _Power ("Brightness", Range(0, 6)) = 1.5
        _FlashColor ("Flash colour", Color) = (1,1,1,1)
        _FlashAmount ("Flash amount", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Deep, _Main, _Light, _FlashColor;
            half _Power, _FlashAmount;
        CBUFFER_END
        float3 _ArenaKey;
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex CrystalVertex
            #pragma fragment CrystalFragment

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 positionOS : TEXCOORD1; half3 normalWS : TEXCOORD2; };

            Varyings CrystalVertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.positionOS = input.positionOS.xyz;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 CrystalFragment(Varyings input) : SV_Target
            {
                half3 N = normalize(input.normalWS);
                half3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half ndv = saturate(dot(N, V));
                half key = saturate(dot(N, normalize(_ArenaKey)) * 0.5 + 0.5);
                half back = saturate(dot(N, normalize(half3(-_ArenaKey.xy, -0.2))));

                // Заломлені «внутрішні грані»: смуги, що пливуть, коли кристал обертається.
                float3 inside = input.positionOS * 3.2 + reflect(-V, N) * 0.9;
                half facets = abs(frac(inside.x + inside.y * 0.7 + sin(inside.z * 1.7) * 0.4) - 0.5) * 2;
                half3 color = lerp(_Deep.rgb, _Main.rgb, saturate(key * 0.95 + facets * 0.35));
                color += _Main.rgb * back * 0.35;
                color += _Light.rgb * (pow(1 - ndv, 2.2) * 0.9 + pow(key, 14) * 0.9);
                color *= _Power * (1 + 0.12 * sin(_Time.y * 2.6));
                color += (color * 0.8 + _FlashColor.rgb * 0.35) * _FlashAmount;
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 ShadowVertex(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(positionOS.xyz), TransformObjectToWorldNormal(normalOS), _LightDirection)));
            }
            half4 ShadowFragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            float4 DepthVertex(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half DepthFragment(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };
            Varyings DepthNormalsVertex(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }
            half4 DepthNormalsFragment(Varyings input) : SV_Target { return half4(normalize(input.normalWS), 0); }
            ENDHLSL
        }
    }
}
