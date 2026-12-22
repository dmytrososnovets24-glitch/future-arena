// Енергорічка: плазма, що тече між берегами. Кілька шарів шуму зсувають одне одного — потік ніколи не повторюється.
Shader "Arena/Energy"
{
    Properties
    {
        [HDR] _Deep ("Deep", Color) = (0.05,0.03,0.22,1)
        [HDR] _Mid ("Middle", Color) = (0.20,0.35,1.4,1)
        [HDR] _Light ("Sparks", Color) = (1.5,1.2,2.4,1)
        _HalfWidth ("Half width", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+5" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex EnergyVertex
            #pragma fragment EnergyFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Mid, _Light;
                float _HalfWidth;
            CBUFFER_END
            float _ArenaTime, _ArenaOverdrive;

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }
            float Layers(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 3.7) * 0.29 + Noise(p * 4.3 + 9.1) * 0.16; }

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings EnergyVertex(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 EnergyFragment(Varyings input) : SV_Target
            {
                float t = _ArenaTime;
                float x = input.positionWS.x, y = input.positionWS.y / _HalfWidth; // y: −1..1 між берегами

                float slow = Layers(float2(x * 0.55 - t * 0.9, y * 1.1 + t * 0.08));
                float fast = Layers(float2(x * 0.9 - t * 1.9 + slow * 1.6, y * 2.2 + slow * 1.8));
                half3 color = lerp(_Deep.rgb, _Mid.rgb, smoothstep(0.30, 0.78, fast * 0.7 + slow * 0.4));

                // Тонкі яскраві жилки — «хребти» шуму.
                float vein = 1 - abs(2 * Layers(float2(x * 0.42 - t * 1.25, y * 1.25 + slow * 0.9)) - 1);
                color += _Light.rgb * pow(saturate(vein), 16) * 1.5;
                float thin = 1 - abs(2 * Layers(float2(x * 0.8 + t * 0.7, y * 2.0 - slow)) - 1);
                color += _Light.rgb * pow(saturate(thin), 22) * 0.7;

                // Світла серцевина й спокійніші береги.
                color += _Mid.rgb * exp(-y * y * 5) * 0.55;
                color *= lerp(1, 0.45, smoothstep(0.55, 1.0, abs(y)));
                color = lerp(color, color * half3(1.7, 0.75, 1.15), _ArenaOverdrive * 0.8);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
