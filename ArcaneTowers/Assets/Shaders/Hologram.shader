// Голограма юніта під курсором: світяться краї, моделлю біжать рядки розгортки.
Shader "Arena/Hologram"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.3,1.4,2.2,1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        // Спершу глибина: крізь ближні деталі не видно дальніх.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 DepthVertex(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex HoloVertex
            #pragma fragment HoloFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            float3 _ArenaKey; // звідки світить головна лампа сцени

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : COLOR; };
            Varyings HoloVertex(float4 positionOS : POSITION, float3 normalOS : NORMAL, half4 color : COLOR)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.color = color;
                return output;
            }

            half4 HoloFragment(Varyings input) : SV_Target
            {
                half3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 N = normalize(input.normalWS);
                half rim = pow(1 - saturate(dot(N, V)), 2.2);
                half scan = 0.78 + 0.22 * step(0.45, frac(-input.positionWS.z * 9 - _Time.y * 1.4));
                // Легке затінення лишає форму читабельною: видно, хто саме стане на поле.
                half shade = 0.10 + 0.42 * saturate(dot(N, normalize(_ArenaKey)) * 0.6 + 0.4);
                half light = (shade * lerp(0.35, 1, input.color.r) + rim * 0.75 + input.color.g * 0.40) * scan;
                return half4(_Color.rgb * light, 0.72);
            }
            ENDHLSL
        }
    }
}
