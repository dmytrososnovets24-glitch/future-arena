// Тло портретів карт: градієнт, промені від центру, ледь помітна сітка шестикутників і темніші краї.
// Використовується лише в редакторі, коли IconStudio малює картинки.
Shader "Arena/Backdrop"
{
    Properties
    {
        _Top ("Top colour", Color) = (0.2,0.5,1,1)
        _Bottom ("Bottom colour", Color) = (0.05,0.08,0.25,1)
        _Ray ("Ray colour", Color) = (0.6,0.9,1,1)
        _Center ("Ray centre (xy), ray strength (z), aspect (w)", Vector) = (0.5,0.45,0.5,0.78)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex BackdropVertex
            #pragma fragment BackdropFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Bottom, _Ray;
                float4 _Center;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings BackdropVertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                return output;
            }

            float HexEdge(float2 p) // 0 — на межі шестикутника, далі росте до центру
            {
                const float2 s = float2(1, 1.7320508);
                float4 cell = floor(float4(p, p - float2(0.5, 1)) / s.xyxy) + 0.5;
                float4 h = float4(p - cell.xy * s, p - (cell.zw + 0.5) * s);
                float2 q = abs(dot(h.xy, h.xy) < dot(h.zw, h.zw) ? h.xy : h.zw);
                return 0.5 - max(dot(q, s * 0.5), q.x);
            }

            half4 BackdropFragment(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 d = (uv - _Center.xy) * float2(_Center.w, 1);
                float distance = length(d), angle = atan2(d.y, d.x);
                half3 color = lerp(_Bottom.rgb, _Top.rgb, smoothstep(0.0, 1.0, uv.y));

                // Промені різної ширини, що розходяться від героя.
                float rays = sin(angle * 9 + 0.6) * 0.5 + sin(angle * 23 + 2.1) * 0.3 + sin(angle * 41 + 4.0) * 0.2;
                color += _Ray.rgb * (smoothstep(0.05, 0.75, rays) * smoothstep(0.02, 0.5, distance) * _Center.z * 0.5);
                color += _Ray.rgb * (exp(-distance * distance * 9) * _Center.z);

                float edge = HexEdge(float2(uv.x * _Center.w, uv.y) * 9);
                color += _Ray.rgb * ((1 - smoothstep(0.015, 0.05, edge)) * 0.16 * smoothstep(0.1, 0.7, distance));

                float2 v = (uv - 0.5) * 2;
                color *= 1 - 0.42 * smoothstep(0.45, 1.5, dot(v, v));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
