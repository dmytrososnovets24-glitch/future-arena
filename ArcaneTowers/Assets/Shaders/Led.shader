// Світлодіодне табло на парапеті трибуни: матриця крапок, якою біжить напис.
// uv.x — відстань уздовж табло (в одиницях поля), uv.y — упоперек (0..1). Текстура — напис, де один тексель = один діод.
Shader "Arena/Led"
{
    Properties
    {
        [NoScaleOffset] _Text ("Text (1 texel = 1 diode)", 2D) = "black" {}
        [HDR] _Color ("Colour", Color) = (0.2,0.8,1,1)
        _Cells ("Diodes per unit", Float) = 22
        _Speed ("Diodes per second", Float) = 10
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex LedVertex
            #pragma fragment LedFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Text); SAMPLER(sampler_Text);
            CBUFFER_START(UnityPerMaterial)
                float4 _Text_TexelSize;
                half4 _Color;
                float _Cells, _Speed;
            CBUFFER_END
            float _ArenaTime;  // у «подвоєній енергії» рядок біжить швидше
            float _ArenaCheer; // коли зал радіє, табло спалахує хвилями

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings LedVertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                return output;
            }

            half4 LedFragment(Varyings input) : SV_Target
            {
                float2 cell = float2(input.uv.x * _Cells, input.uv.y * _Text_TexelSize.w);
                float2 id = floor(cell), inside = frac(cell) - 0.5;
                float2 at = (float2(id.x + floor(_ArenaTime * _Speed), id.y) + 0.5) * _Text_TexelSize.xy;
                half on = SAMPLE_TEXTURE2D_LOD(_Text, sampler_Text, at, 0).r;
                // Радість: діагональні смуги біжать поверх напису.
                half stripes = step(0.55, frac((id.x + id.y) / 14.0 - _Time.y * 2.4));
                on = lerp(on, stripes, step(0.35, _ArenaCheer));
                // Кругла крапка; здалеку, де діоди менші за піксель, — рівне світло.
                half shape = 1 - smoothstep(0.28, 0.46, length(inside));
                shape = lerp(shape, 0.62, saturate(fwidth(cell.x) * 1.6 - 0.35));
                half3 color = _Color.rgb * ((on * 2.6 + 0.055) * shape) + on * shape * 0.35 + half3(0.006, 0.008, 0.016);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
