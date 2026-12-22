// Світло без поверхні: спалахи, промені, сліди лез, іскри. Колір додається до того, що під ним.
// Яскравість більша за 1 потрапляє в Bloom і починає сяяти. Біля підлоги й стін ефект м'яко згасає (_Soft),
// тому не видно різкої лінії, де площина входить у модель.
Shader "Arena/Glow"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Texture", 2D) = "white" {}
        [HDR] _Color ("Colour", Color) = (1,1,1,1)
        _Intensity ("Intensity", Float) = 2
        _White ("White core", Range(0, 1)) = 0.5
        _Soft ("Soft fade distance", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        ZTest [_ZTest]
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex GlowVertex
            #pragma fragment GlowFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _White;
                float _Soft;
                float _ZTest;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float eyeDepth : TEXCOORD1; };

            Varyings GlowVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.eyeDepth = -TransformWorldToView(positionWS).z;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 GlowFragment(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half shape = tex.a * tex.r;
                half alpha = shape * input.color.a * _Color.a;
                if (_Soft > 0.001)
                {
                    float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                    float scene = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                    alpha *= saturate((scene - input.eyeDepth) / _Soft);
                }
                half3 tint = input.color.rgb * _Color.rgb;
                // Найяскравіша середина біліє — як у справжнього розпеченого світла.
                half3 color = lerp(tint, half3(1, 1, 1), _White * smoothstep(0.55, 1.0, shape * input.color.a));
                return half4(color * (alpha * _Intensity), 0);
            }
            ENDHLSL
        }
    }
}
