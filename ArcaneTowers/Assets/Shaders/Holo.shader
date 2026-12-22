// Голограма: напівпрозорий екран із рядками розгортки, рамкою й емблемою команди (шестикутник із шевронами).
Shader "Arena/Holo"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.3,0.8,1,1)
        _Aspect ("Width / height", Float) = 1.7
        _Opacity ("Opacity", Range(0, 1)) = 0.8
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex HoloVertex
            #pragma fragment HoloFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Aspect;
                half _Opacity;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings HoloVertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                return output;
            }

            float Hexagon(float2 p, float r) // відстань до краю шестикутника
            {
                p = abs(p);
                return max(p.x * 0.866 + p.y * 0.5, p.y) - r;
            }
            float Line(float d, float w) { float a = fwidth(d) * 1.2; return 1 - smoothstep(w - a, w + a, abs(d)); }
            float Fill(float d) { float a = fwidth(d) * 1.2; return 1 - smoothstep(-a, a, d); }

            half4 HoloFragment(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 p = (input.uv - 0.5) * float2(_Aspect, 1);
                // Зрідка картинка на мить «пливе» смугами.
                float glitch = step(0.985, frac(sin(floor(t * 9) * 91.7) * 4375.5)) * step(0.6, frac(input.uv.y * 5 + t));
                p.x += glitch * 0.06;

                half shape = 0;
                shape += Line(Hexagon(p, 0.33), 0.014);
                shape += Line(Hexagon(p, 0.28), 0.005) * 0.6;
                for (int i = 0; i < 3; i++) // шеврони «вперед»
                {
                    float2 q = p - float2(0, -0.13 + i * 0.11);
                    float d = abs(q.y - (0.07 - abs(q.x) * 0.55)) - 0.024;
                    half beat = 0.45 + 0.55 * smoothstep(0.55, 1, sin(t * 3.2 - i * 0.9) * 0.5 + 0.5);
                    shape += Fill(max(d, abs(q.x) - 0.15)) * beat;
                }
                // Бокові «дані»: стовпчики, що дихають.
                float2 bar = float2(abs(p.x) - _Aspect * 0.32, p.y);
                float column = floor(bar.x * 26);
                float level = 0.10 + 0.16 * frac(sin(column * 12.9 + floor(t * 2.5) * 3.1) * 437.5);
                shape += step(abs(bar.x), 0.11) * step(0.25, frac(bar.x * 26)) * step(abs(bar.y + 0.02), level) * 0.55;

                float2 edge = abs(input.uv - 0.5);
                half border = step(0.485, max(edge.x + (0.5 - 0.5 / _Aspect) * 0.03, edge.y * 0.99));
                half scan = 0.72 + 0.28 * sin(input.uv.y * 190 - t * 6);
                half sweep = exp(-pow((frac(t * 0.17) * 1.4 - 0.2 - input.uv.y) * 14, 2)) * 0.35;
                half light = shape * 1.5 + border * 1.1 + 0.13 + sweep;
                half vanish = 0.93 + 0.07 * sin(t * 31);
                half3 color = _Color.rgb * (light * scan * vanish * _Opacity);
                return half4(color, 0.42 * _Opacity);
            }
            ENDHLSL
        }
    }
}
