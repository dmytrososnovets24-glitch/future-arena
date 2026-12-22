// Смужка HP одним прямокутником: темна підкладка зі світлим обводом, біла «смужка втрати», заповнення кольором
// команди й поділки. Краї рахуються за відстанню до форми, тому смужка чітка за будь-якого розміру екрана.
// Малюється поверх 3D-моделей.
Shader "Arena/Bar"
{
    Properties
    {
        _Color ("Colour", Color) = (0.2,0.8,1,1)
        _Shape ("Width, height, health, chip", Vector) = (1.2,0.2,1,1)
        _Segments ("Segments", Float) = 5
    }

    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex BarVertex
            #pragma fragment BarFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Shape;
                float _Segments;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings BarVertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                return output;
            }

            // Відстань до паралелограма зі скошеними боками (менше нуля — всередині).
            float Slanted(float2 p, float2 halfSize)
            {
                p.x -= p.y * 0.45;
                float2 d = abs(p) - halfSize;
                return max(d.x, d.y);
            }

            half4 BarFragment(Varyings input) : SV_Target
            {
                float2 size = _Shape.xy;
                float2 p = (input.uv - 0.5) * size;
                float aa = max(fwidth(p.y), 0.0001);
                float2 outer = size * 0.5 - float2(size.y * 0.25, 0);

                float edge = Slanted(p, outer - aa * 0.5);
                half body = saturate(0.5 - edge / aa);

                // Поле заповнення — трохи менше за підкладку.
                float margin = max(size.y * 0.15, aa * 1.2);
                float2 inner = outer - margin;
                float inside = Slanted(p, inner);
                half field = saturate(0.5 - inside / aa);

                float along = ((p.x - p.y * 0.45) / inner.x) * 0.5 + 0.5; // 0 — лівий край, 1 — правий
                float step1 = max(fwidth(along), 0.0001);
                half fill = saturate((_Shape.z - along) / step1 + 0.5);
                half chip = saturate((_Shape.w - along) / step1 + 0.5);

                float across = p.y / inner.y; // −1..1
                half3 paint = _Color.rgb * lerp(0.72, 1.12, saturate(across * 0.5 + 0.5));
                paint += half3(0.35, 0.35, 0.35) * smoothstep(0.25, 0.55, across) * smoothstep(1.0, 0.75, across); // блік
                half3 back = half3(0.035, 0.05, 0.10);
                half3 color = lerp(back * 1.8, half3(1, 1, 1), chip);
                color = lerp(color, paint, fill);

                // Поділки: тонкі темні риски.
                float cell = frac(along * _Segments + 0.0001);
                float line1 = step1 * _Segments;
                half tick = (1 - saturate(min(cell, 1 - cell) / line1 - 0.2)) * step(0.5, along * _Segments) * step(along * _Segments, _Segments - 0.5);
                color = lerp(color, back, tick * 0.75 * fill);

                color = lerp(back, color, field);
                half alpha = body * lerp(0.92, 1, field);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
