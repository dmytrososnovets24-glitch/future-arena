// Підсвітка половини поля, куди можна ставити військо: світна рамка й сітка шестикутників, якою від бази
// до річки раз у раз пробігає хвиля.
Shader "Arena/Zone"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.2,0.8,1,1)
        _Rect ("Min X, min Y, max X, max Y", Vector) = (-9,-16,9,-1)
        _Alpha ("Visibility", Range(0, 1)) = 1
        _Cell ("Hexagon size", Float) = 1.02
        _Cut ("Corner cut", Float) = 1.5
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-30" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off
        Offset -1, -1

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex ZoneVertex
            #pragma fragment ZoneFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Rect;
                half _Alpha;
                float _Cell;
                float _Cut;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 field : TEXCOORD0; };
            Varyings ZoneVertex(float4 positionOS : POSITION)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.field = positionWS.xy;
                return output;
            }

            // Відстань до найближчого краю шестикутника (0 — на лінії, 1 — у центрі). Сітка збігається з плитами підлоги.
            float Hexagons(float2 p)
            {
                float2 s = float2(3.0, 1.7320508) * _Cell;
                float2 a = p - s * round(p / s);
                float2 q = p - s * 0.5;
                float2 b = q - s * round(q / s);
                float2 c = dot(a, a) < dot(b, b) ? a : b;
                c = abs(c);
                float apothem = 0.8660254 * _Cell;
                return 1 - max(c.y, dot(c, float2(0.8660254, 0.5))) / apothem;
            }

            half4 ZoneFragment(Varyings input) : SV_Target
            {
                float2 toEdge = min(input.field - _Rect.xy, _Rect.zw - input.field);
                float edge = min(toEdge.x, toEdge.y);
                edge = min(edge, (toEdge.x + input.field.y - _Rect.y - _Cut) * 0.7071); // зрізані кути біля своєї бази
                clip(edge);

                float hex = Hexagons(input.field);
                float aa = fwidth(hex);
                half lines = 1 - smoothstep(0.03, 0.03 + aa * 1.5 + 0.02, hex);

                float along = (input.field.y - _Rect.y) / (_Rect.w - _Rect.y);
                float wave = frac(along - _Time.y * 0.35);
                half pulse = pow(wave, 7);

                half border = exp(-edge * 3.2) * 0.75 + smoothstep(0.13, 0.07, edge) * 1.6;
                half light = 0.055 + lines * (0.16 + 0.75 * pulse) + pulse * 0.05 + border * 0.55;
                return half4(_Color.rgb * (light * _Alpha), 0);
            }
            ENDHLSL
        }
    }
}
