// Неонова смуга, якою біжать імпульси енергії: краї доріг і силові лінії від фортеці до веж.
// uv.x — відстань уздовж смуги (в одиницях поля), uv.y — упоперек (0..1).
Shader "Arena/Flow"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.2,0.8,1,1)
        _Base ("Steady light", Range(0, 4)) = 0.9
        _Pulse ("Pulse light", Range(0, 12)) = 5
        _Spacing ("Distance between pulses", Float) = 5
        _Tail ("Pulse sharpness", Range(1, 24)) = 9
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex FlowVertex
            #pragma fragment FlowFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Base, _Pulse;
                float _Spacing, _Tail;
            CBUFFER_END
            float _ArenaTime; // час потоку: у «подвоєній енергії» біжить швидше

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings FlowVertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                return output;
            }

            half4 FlowFragment(Varyings input) : SV_Target
            {
                float s = frac(input.uv.x / _Spacing - _ArenaTime * 0.55);
                half pulse = pow(s, _Tail) * smoothstep(1.0, 0.97, s);
                half across = 1 - pow(abs(input.uv.y * 2 - 1), 3) * 0.45;
                half3 color = _Color.rgb * ((_Base + pulse * _Pulse) * across);
                color += pulse * _Pulse * 0.25;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
