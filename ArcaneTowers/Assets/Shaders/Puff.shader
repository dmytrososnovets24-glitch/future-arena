// Клуби диму, пилу й вогню: плаский квадрат завжди лицем до камери, а на ньому — намальована кодом хмаринка
// (FxAssets.Clouds). Канали картинки: R — світло згори ліворуч, G — товщина (в центрі клубу 1), B — шум,
// яким клуб роз'їдається наприкінці, A — м'який обрис. Alpha частинки — скільки клубу ще лишилося.
Shader "Arena/Puff"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Clouds", 2D) = "white" {}
        _Emission ("Own light (0 - smoke)", Range(0, 8)) = 0
        _Density ("Density", Range(0, 1)) = 0.9
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-8" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex PuffVertex
            #pragma fragment PuffFragment
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half _Emission;
                half _Density;
            CBUFFER_END
            half4 _ArenaSky, _ArenaGround;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half4 color : COLOR; float eyeDepth : TEXCOORD2; };

            Varyings PuffVertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.eyeDepth = -TransformWorldToView(output.positionWS).z;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 PuffFragment(Varyings input) : SV_Target
            {
                half4 cloud = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half left = input.color.a;

                // Розчинення: спершу зникають тонкі краї, потім середина; межа лишається чіткою, «намальованою».
                half eaten = smoothstep(0.0, 0.22, left * 1.35 - cloud.b * 0.75 - (1 - cloud.g) * 0.35);
                float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                half contact = saturate((scene - input.eyeDepth) * 2.5 + 0.35); // без різкої лінії на стику з підлогою
                half alpha = cloud.a * eaten * contact * _Density;

                if (_Emission > 0.01)
                {
                    // Вогонь: температура падає від центру до країв і з часом (зелений канал частинки).
                    half heat = saturate(cloud.g * 0.75 + cloud.r * 0.25 + input.color.g * 0.85 - 0.72 - cloud.b * 0.22);
                    // Найхолодніше — вже не полум'я, а темна кіптява, крізь яку ще просвічує жар.
                    half3 fire = lerp(half3(0.060, 0.046, 0.052), half3(1.0, 0.22, 0.025), smoothstep(0.10, 0.42, heat));
                    fire = lerp(fire, half3(1.0, 0.62, 0.12), smoothstep(0.28, 0.60, heat));
                    fire = lerp(fire, half3(1.0, 0.95, 0.72), smoothstep(0.58, 0.92, heat));
                    return half4(fire * (_Emission * (0.35 + 0.95 * heat) * alpha), alpha);
                }

                // Дим: світлий бік і холодна тінь, плюс відблиски спалахів поруч.
                Light sun = GetMainLight();
                half3 lit = input.color.rgb * (lerp(_ArenaGround.rgb, _ArenaSky.rgb, 0.35 + cloud.r * 0.65) * 0.85 + sun.color * (0.10 + 0.52 * cloud.r));
                #if defined(_CLUSTER_LIGHT_LOOP) || defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light extra = GetAdditionalLight(lightIndex, input.positionWS);
                    lit += input.color.rgb * extra.color * (extra.distanceAttenuation * (0.10 + 0.22 * cloud.r));
                LIGHT_LOOP_END
                #endif
                return half4(lit * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
