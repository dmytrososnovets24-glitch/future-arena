// Світло в щілинах між плитами підлоги. У спокої ледь тліє й повільно «дихає»; від приземлень, вибухів і ударів
// щілинами розбігаються хвилі (їх веде компонент ArenaMood).
Shader "Arena/Seams"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.1,0.6,1,1)
        _Base ("Steady light", Range(0, 2)) = 0.3
        _Wave ("Wave light", Range(0, 12)) = 5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex SeamsVertex
            #pragma fragment SeamsFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Base, _Wave;
            CBUFFER_END
            float _ArenaTime, _ArenaOverdrive;
            float4 _ArenaWaves[6]; // x, y — звідки хвиля; z — радіус; w — сила

            struct Varyings { float4 positionCS : SV_POSITION; float2 field : TEXCOORD0; };
            Varyings SeamsVertex(float4 positionOS : POSITION)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.field = positionWS.xy;
                return output;
            }

            half4 SeamsFragment(Varyings input) : SV_Target
            {
                float2 p = input.field;
                // Великі плями яскравості, що повільно пливуть полем.
                half breath = sin(p.x * 0.55 + _ArenaTime * 0.5) * sin(p.y * 0.42 - _ArenaTime * 0.37) * 0.5 + 0.5;
                half light = _Base * (0.45 + breath) * (1 + _ArenaOverdrive * 1.2);

                half wave = 0;
                for (int i = 0; i < 6; i++)
                {
                    float behind = _ArenaWaves[i].z - distance(p, _ArenaWaves[i].xy); // > 0 — хвиля вже пройшла
                    wave += _ArenaWaves[i].w * (exp(-behind * behind * 1.6) + (behind > 0 ? exp(-behind * 0.75) * 0.35 : 0));
                }
                half3 color = _Color.rgb * (light + wave * _Wave) + wave * wave * 0.35;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
