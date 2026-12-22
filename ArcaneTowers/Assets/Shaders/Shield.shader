// Силовий щит башти: купол із шестикутних комірок (сітка — одинична півсфера). У спокої видно лише край;
// від влучання комірки спалахують хвилею з того боку, звідки вдарили. Коли щит пробито, _Break росте від 0 до 1
// і комірки гаснуть урозбрід.
Shader "Arena/Shield"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.3,1,1.7,1)
        _Idle ("Steady light", Range(0, 1)) = 0.4
        _Break ("Broken part", Range(0, 1)) = 0
        _Cell ("Cell size", Range(0.05, 0.5)) = 0.17
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Back
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex ShieldVertex
            #pragma fragment ShieldFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Idle, _Break;
                float _Cell;
            CBUFFER_END
            float4 _Hits[4]; // xyz — напрям удару від центра купола, w — скільки світла лишилося (1 — щойно влучили)

            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; };
            Varyings ShieldVertex(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.direction = positionOS.xyz;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            // Шестикутна сітка: x — відстань до краю комірки (0 — край, 1 — центр), yz — центр комірки.
            float3 Cells(float2 p)
            {
                float2 s = float2(3.0, 1.7320508) * _Cell;
                float2 a = s * round(p / s), b = s * (round(p / s - 0.5) + 0.5);
                float2 center = dot(p - a, p - a) < dot(p - b, p - b) ? a : b;
                float2 c = abs(p - center);
                return float3(1 - max(c.y, dot(c, float2(0.8660254, 0.5))) / (0.8660254 * _Cell), center);
            }

            half4 ShieldFragment(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float2 p = normalize(d.xz + 0.0001) * acos(saturate(d.y)); // купол, «розгорнутий» на площину
                float3 cell = Cells(p);
                half random = frac(sin(dot(cell.yz, float2(12.9898, 78.233))) * 43758.5453);
                half lines = 1 - smoothstep(0.04, 0.10 + fwidth(cell.x) * 1.5, cell.x);

                half3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1 - saturate(dot(normalize(input.normalWS), V)), 2.6);
                half foot = smoothstep(0.09, 0.0, d.y);                              // тут купол торкається землі
                half scan = exp(-pow((frac(_Time.y * 0.22 + random * 0.03) * 1.5 - d.y) * 9, 2)); // смуга, що повільно піднімається
                half light = _Idle * (0.018 + rim * 0.95 + foot * 0.55 + lines * (0.05 + rim * 0.55 + scan * 0.30));

                for (int i = 0; i < 4; i++)
                {
                    half left = _Hits[i].w;
                    float angle = acos(clamp(dot(d, _Hits[i].xyz), -1.0, 1.0));
                    half ring = exp(-pow((angle - (1 - left) * 1.9) * 4.2, 2)) * left;
                    half spot = exp(-angle * angle * 6.5) * left * left;
                    light += (ring * 0.85 + spot * 1.5) * (0.14 + lines * 1.3 + random * 0.42);
                }

                // Пробитий щит: кожна комірка спалахує востаннє й зникає у свій момент.
                half margin = random - _Break * 1.05;
                light = (light + (_Break > 0 ? smoothstep(0.22, 0.0, margin) * (0.45 + lines) : 0)) * step(0, margin);
                return half4(_Color.rgb * light + light * light * 0.12, 0);
            }
            ENDHLSL
        }
    }
}
