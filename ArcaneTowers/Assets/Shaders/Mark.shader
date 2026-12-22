// Позначки на підлозі: ударна хвиля (кільце), підпалина після вибуху, приціл, ремонтне поле. Геометрія — плоский
// квадрат, форму малює шейдер. Прозорість кольору — час життя: 1 — щойно з'явилося, 0 — зникло.
Shader "Arena/Mark"
{
    Properties
    {
        [KeywordEnum(Ring, Scorch, Target, Field)] _Shape ("Shape", Float) = 0
        _Color ("Colour", Color) = (1,1,1,1)
        _Intensity ("Intensity", Float) = 2
        [HideInInspector] _Source ("Source blend", Float) = 1
        [HideInInspector] _Destination ("Destination blend", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-20" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend [_Source] [_Destination]
        ZWrite Off
        Cull Off
        Offset -1, -1
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex MarkVertex
            #pragma fragment MarkFragment
            #pragma multi_compile_local _SHAPE_RING _SHAPE_SCORCH _SHAPE_TARGET _SHAPE_FIELD
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Shape, _Source, _Destination;
                half _Intensity;
                half4 _Color;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float2 seed : TEXCOORD1; };

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            Varyings MarkVertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv * 2 - 1;
                output.color = input.color * _Color;
                output.seed = positionWS.xy;
                return output;
            }

            half4 MarkFragment(Varyings input) : SV_Target
            {
                float r = length(input.uv);
                half life = input.color.a;
            #if defined(_SHAPE_RING)
                // Кільце: різкий передній край, м'який хвіст усередину; з часом тоншає.
                float width = 0.08 + 0.34 * life;
                float inside = saturate((r - (0.97 - width)) / width);
                half ring = pow(inside, 2.5) * smoothstep(1.0, 0.965, r);
                half3 color = lerp(input.color.rgb, half3(1, 1, 1), ring * life * 0.6) * (ring * life * _Intensity);
                return half4(color, 0);
            #elif defined(_SHAPE_TARGET)
                // Приціл: обід, що крутиться пунктиром, хрестовина й тонке внутрішнє коло.
                float a = atan2(input.uv.y, input.uv.x);
                float aa = fwidth(r) * 1.5;
                half rim = smoothstep(0.90 - aa, 0.90, r) * smoothstep(0.97 + aa, 0.97, r);
                half dash = step(0.25, frac(a * 1.9098593 + _Time.y * 0.6));
                half inner = smoothstep(0.62 - aa, 0.62, r) * smoothstep(0.645 + aa, 0.645, r);
                float2 cross = abs(input.uv);
                half lines = step(min(cross.x, cross.y), 0.012) * step(0.70, r) * step(r, 0.90);
                half fill = smoothstep(0.97, 0.3, r) * 0.0 + step(r, 0.9) * (0.10 + 0.10 * pow(saturate(r / 0.9), 3));
                half3 color = input.color.rgb * ((rim * (0.45 + dash) + inner * 0.7 + lines + fill) * life * _Intensity);
                return half4(color, 0);
            #elif defined(_SHAPE_FIELD)
                // Ремонтне поле: подвійний обід, шестикутна сітка й кола, що розходяться від центра.
                float a = atan2(input.uv.y, input.uv.x);
                float aa = fwidth(r) * 1.5;
                half rim = smoothstep(0.93 - aa, 0.93, r) * smoothstep(0.97 + aa, 0.97, r);
                half dash = step(0.38, frac(a * 2.5464791 - _Time.y * 0.35));
                half second = smoothstep(0.855 - aa, 0.855, r) * smoothstep(0.885 + aa, 0.885, r) * dash;
                float2 q = input.uv * 4.6, cell = float2(3.0, 1.7320508) * 0.62;
                float2 c1 = q - cell * round(q / cell), c2 = (q - cell * 0.5) - cell * round((q - cell * 0.5) / cell);
                float2 c = abs(dot(c1, c1) < dot(c2, c2) ? c1 : c2);
                float hex = 0.537 - max(c.y, dot(c, float2(0.8660254, 0.5)));
                half grid = 1 - smoothstep(0.02, 0.02 + fwidth(hex) * 1.5 + 0.02, hex);
                half wave = pow(frac(r * 1.4 - _Time.y * 0.8), 5);
                half inside = smoothstep(0.93, 0.90, r);
                half light = rim * 1.3 + second * 0.9 + inside * (0.10 + grid * (0.18 + wave * 0.8) + wave * 0.16);
                return half4(input.color.rgb * (light * life * _Intensity), 0);
            #else
                // Підпалина: рваний темний круг, у якому догорають жаринки.
                float n = Noise(input.uv * 3.1 + input.seed) * 0.6 + Noise(input.uv * 7.3 + input.seed * 1.7) * 0.4;
                float shape = saturate((1 - r + (n - 0.55) * 0.75) * 2.2);
                half dark = smoothstep(0.05, 0.75, shape) * 0.78 * saturate(life * 3);
                half heat = pow(saturate(1 - abs(n - 0.52) * 10), 3) * smoothstep(0.35, 0.9, shape) * smoothstep(0.80, 1.0, life);
                half3 color = half3(0.015, 0.014, 0.022) * dark + half3(1.0, 0.32, 0.06) * (heat * _Intensity);
                return half4(color, dark);
            #endif
            }
            ENDHLSL
        }
    }
}
