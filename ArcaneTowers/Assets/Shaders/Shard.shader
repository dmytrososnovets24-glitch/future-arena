// Дрібні уламки: непрозорі, колір приходить від частинки, світло — як у моделей гри.
Shader "Arena/Shard"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex ShardVertex
            #pragma fragment ShardFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 _ArenaSky, _ArenaGround;

            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; half4 color : COLOR; };
            Varyings ShardVertex(float4 positionOS : POSITION, float3 normalOS : NORMAL, half4 color : COLOR)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.color = color;
                return output;
            }

            half4 ShardFragment(Varyings input) : SV_Target
            {
                half3 N = normalize(input.normalWS);
                Light sun = GetMainLight();
                half3 light = lerp(_ArenaGround.rgb, _ArenaSky.rgb, saturate(-N.z * 0.5 + 0.5)) + sun.color * smoothstep(0, 0.5, dot(N, sun.direction));
                return half4(input.color.rgb * light, 1);
            }
            ENDHLSL
        }
    }
}
