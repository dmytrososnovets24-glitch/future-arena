// Головний шейдер 3D-моделей (юніти, вежі, арена).
// Колір береться з палітри: у кожної вершини записано лише номер «фарби» (uv.x), тому синя й червона команди —
// це одна модель із двома палітрами. Другий рядок даних (_Mask) каже, наскільки фарба металева, гладенька й чи світиться.
// Освітлення: м'яка межа світла й тіні, холодна тінь замість чорної, контрове світло по краях, світліші ребра фасок.
// Дрібні деталі броні теж малює шейдер: гравіровані лінії вздовж країв плит, подряпини до металу на ребрах, свій
// відтінок у кожної плити (uv.y — відстань до краю грані, дробова частина uv.x*16 — номер відтінку).
// Додатково: спалах від влучання (_FlashAmount), поява знизу вгору (_Reveal), обгоряння (_Burn), контур.
// «Угору» у світі гри — це −Z (поле лежить у площині XY, камера дивиться на нього під кутом).
Shader "Arena/Toon"
{
    Properties
    {
        [NoScaleOffset] _Palette ("Palette (16 colours)", 2D) = "white" {}
        [NoScaleOffset] _Mask ("Mask: metal, gloss, glow, edge", 2D) = "black" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _EdgeLight ("Edge highlight", Range(0, 1)) = 0.24
        _Groove ("Engraved lines", Range(0, 1)) = 0.6
        _Wear ("Scratched edges", Range(0, 1)) = 0.7
        _RimPower ("Rim strength", Range(0, 2)) = 0.8
        _Glow ("Glow strength", Range(0, 12)) = 5
        [HDR] _FlashColor ("Flash colour", Color) = (1,1,1,1)
        _FlashAmount ("Flash amount", Range(0, 1)) = 0
        _Reveal ("Visible below height", Float) = 1000
        [HDR] _RevealColor ("Reveal line colour", Color) = (0.4,1.6,2.4,1)
        _Burn ("Burnt", Range(0, 1)) = 0
        _OutlineColor ("Outline colour", Color) = (0.03,0.04,0.08,1)
        _OutlineWidth ("Outline width, px", Range(0, 6)) = 1.6
        _OutlineLimit ("Outline limit, world units", Range(0, 0.1)) = 0.013
        _Crowd ("Crowd jump height", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        #define ARENA_UP float3(0, 0, -1)

        TEXTURE2D(_Palette); SAMPLER(sampler_Palette);
        TEXTURE2D(_Mask);    SAMPLER(sampler_Mask);

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half4 _FlashColor;
            half4 _RevealColor;
            half4 _OutlineColor;
            half _EdgeLight;
            half _Groove;
            half _Wear;
            half _RimPower;
            half _Glow;
            half _FlashAmount;
            float _Reveal;
            half _Burn;
            half _OutlineWidth;
            half _OutlineLimit;
            half _Crowd;
        CBUFFER_END

        float _ArenaCheer;     // 0..1 — наскільки радіють глядачі
        float3 _ArenaKey;      // звідки (відносно камери) світить головна «студійна» лампа

        // Плавний шум для обгоряння і краю появи.
        float Hash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }
        float Noise(float3 p)
        {
            float3 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
        }

        // Глядачі: кожен підстрибує у своєму ритмі (phase — колір вершини b), а коли зал радіє — стрибають усі.
        float3 Cheer(float3 positionWS, half phase)
        {
            if (_Crowd < 0.01 || phase < 0.004) return positionWS;
            float eager = saturate(_ArenaCheer * 1.5 + 0.42 - frac(phase * 7.31));
            float hop = abs(sin(_Time.y * (3.2 + 2.6 * frac(phase * 3.7)) + phase * 40.0));
            return positionWS + ARENA_UP * (hop * eager * _Crowd);
        }

        // Поява: усе, що вище за _Reveal, ще не «надруковано».
        void ClipReveal(float3 positionWS)
        {
            if (_Reveal < 900) clip(_Reveal - dot(positionWS, ARENA_UP) + (Noise(positionWS * 9) - 0.5) * 0.12);
        }
        ENDHLSL

        // ---------- Контур: та сама модель, трохи «надута» й вивернута, темним кольором ----------
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex OutlineVertex
            #pragma fragment OutlineFragment
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float4 smoothNormal : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings OutlineVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = Cheer(TransformObjectToWorld(input.positionOS.xyz), input.color.b);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                // Товщина стала в пікселях (для екрана 1080 рядків), хоч би як далеко була модель.
                float3 normalWS = TransformObjectToWorldNormal(input.smoothNormal.xyz);
                float2 direction = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
                direction = direction / max(length(direction), 0.0001);
                float2 pixel = 2.0 / _ScreenParams.xy * (_ScreenParams.y / 1080.0);
                // Але не товща за _OutlineLimit у розмірах світу: здалеку контур тоншає й не з'їдає дрібні деталі.
                float limit = _OutlineLimit * abs(UNITY_MATRIX_P._m11) / output.positionCS.w * 540.0;
                // У дрібних деталей контуру немає зовсім (color.a = 0).
                output.positionCS.xy += direction * pixel * (min(_OutlineWidth, limit) * input.color.a) * output.positionCS.w;
                return output;
            }

            half4 OutlineFragment(Varyings input) : SV_Target
            {
                clip(_OutlineWidth - 0.01);
                ClipReveal(input.positionWS);
                half3 paint = SAMPLE_TEXTURE2D(_Palette, sampler_Palette, float2(input.uv.x, 0.5)).rgb * _Tint.rgb;
                half3 color = lerp(paint * 0.16, _OutlineColor.rgb, 0.65);
                color = lerp(color, _FlashColor.rgb, _FlashAmount * 0.45);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // ---------- Основне освітлення ----------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitVertex
            #pragma fragment LitFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Кольори неба, землі й контрового світла задає компонент ArenaLook — однакові для всієї сцени.
            half4 _ArenaSky, _ArenaGround, _ArenaRim, _ArenaShade;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 color : COLOR;
                half fog : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings LitVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = Cheer(TransformObjectToWorld(input.positionOS.xyz), input.color.b);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionOS = input.positionOS.xyz;
                output.uv = input.uv;
                output.color = input.color;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // «Студія», яку відбивають метал і скло: темна земля, світле небо, яскрава смуга горизонту й софтбокс.
            half3 Studio(half3 direction, half gloss)
            {
                half up = dot(direction, ARENA_UP);
                half3 color = lerp(_ArenaGround.rgb * 0.5, _ArenaSky.rgb, smoothstep(-0.25, 0.55, up));
                half horizon = exp(-pow((up - 0.10) / lerp(0.5, 0.13, gloss), 2));
                color += _ArenaRim.rgb * horizon * 0.55;
                half box = saturate(dot(direction, normalize(_ArenaKey)));
                color += pow(box, lerp(6, 70, gloss)) * lerp(0.5, 2.2, gloss);
                return color;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipReveal(input.positionWS);

                float2 slot = float2(input.uv.x, 0.5);
                half3 albedo = SAMPLE_TEXTURE2D(_Palette, sampler_Palette, slot).rgb * _Tint.rgb;
                half4 mask = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, slot); // метал, гладкість, світіння, ребра
                half metal = mask.r, gloss = mask.g, glow = mask.b;
                half bakedAO = input.color.r, edge = input.color.g * mask.a;

                // «Ручна» фарба: ледь помітні мазки світлішого й темнішого відтінку.
                float3 brush = input.positionOS * 7.0;
                half grain = Noise(brush * float3(1, 2.6, 1)) * 0.6 + Noise(brush * 3.7) * 0.4;
                albedo *= lerp(1, 0.93 + grain * 0.14, 1 - mask.b);

                // Кожна плита трохи світліша чи темніша за сусідню.
                half paint = (1 - metal) * (1 - glow) * mask.a;
                albedo *= 1 + (frac(input.uv.x * 16.0) - 0.5) * 0.16 * (1 - glow);

                // Гравірована лінія вздовж краю: темна борозна зі світлою кромкою. Далеко стоншується до нічого, а не мерехтить.
                float toEdge = input.uv.y, foot = max(fwidth(toEdge), 1e-5);
                half thin = min(1, 0.0072 / foot) * _Groove * (1 - glow) * step(gloss, 0.9);
                half groove = saturate((0.0036 - abs(toEdge - 0.022)) / foot + 0.5) * thin;
                half lip = saturate((0.0026 - abs(toEdge - 0.0285)) / foot + 0.5) * thin;
                albedo *= 1 - groove * 0.62;

                // Потертості: на ребрах фарба місцями збита до металу, біля самого краю — рідкісні подряпини.
                float3 speck = input.positionOS;
                half worn = max(input.color.g * step(0.5, toEdge), saturate(1 - toEdge / 0.007) * 0.75);
                half chip = 0;
                if (worn > 0.01)
                {
                    half scratch = Noise(speck * 34) * 0.5 + Noise(speck * float3(97, 61, 97)) * 0.5;
                    chip = smoothstep(0.60, 0.66, scratch) * worn;
                    chip *= saturate(1.8 - length(fwidth(speck)) * 90) * _Wear * paint;
                }
                albedo = lerp(albedo, lerp(albedo, half3(0.55, 0.60, 0.68), 0.62), chip);
                metal = lerp(metal, 0.5, chip);

                half3 N = normalize(input.normalWS);
                half3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Обгоряння: темні плями з рудим краєм.
                if (_Burn > 0.001)
                {
                    half soot = smoothstep(0.75 - _Burn * 0.75, 0.95 - _Burn * 0.55, Noise(input.positionWS * 3.1) * 0.65 + Noise(input.positionWS * 8.7) * 0.35);
                    albedo = lerp(albedo, half3(0.045, 0.04, 0.045), soot * 0.92);
                    gloss *= 1 - soot; metal *= 1 - soot; glow *= 1 - soot;
                }

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half ssao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV).indirectAmbientOcclusion;
                half ao = bakedAO * ssao;

                // Головне світло: м'яка сходинка між світлом і тінню.
                Light main = GetMainLight(inputData.shadowCoord, inputData.positionWS, half4(1,1,1,1));
                half ndl = dot(N, main.direction);
                half lit = smoothstep(-0.08, 0.42, ndl) * lerp(0.35, 1, smoothstep(0.1, 0.9, ndl) * 0.5 + 0.5);
                lit *= main.shadowAttenuation * lerp(0.6, 1, ao);

                half up = dot(N, ARENA_UP) * 0.5 + 0.5;
                half3 ambient = lerp(_ArenaGround.rgb, _ArenaSky.rgb, up) * ao;
                half3 light = ambient * lerp(_ArenaShade.rgb, half3(1,1,1), lit) + main.color * lit;

                // Точкові лампи: спалахи пострілів, вибухи, світильники арени.
                half3 extra = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1,1,1,1));
                    half wrap = saturate(dot(N, lamp.direction) * 0.7 + 0.3);
                    extra += lamp.color * (lamp.distanceAttenuation * wrap);
                LIGHT_LOOP_END
                #endif
                light += extra;

                half3 color = albedo * light * (1 - metal * 0.55);

                // Відбиття: метал — кольором фарби, фарба — тонким блиском по краях.
                half ndv = saturate(dot(N, V));
                half fresnel = pow(1 - ndv, 4);
                half3 studio = Studio(reflect(-V, N), gloss) * lerp(0.55, 1, lit) * lerp(0.4, 1, ao);
                color += studio * lerp(albedo * metal * 1.15, half3(1,1,1), fresnel * gloss * 0.5) * lerp(gloss * 0.35, 1, metal);

                // Відблиск головного світла.
                half3 H = normalize(main.direction + V);
                half spec = pow(saturate(dot(N, H)), exp2(gloss * 8 + 2));
                color += main.color * (spec * gloss * lit * lerp(0.55, 1.4, metal)) * lerp(half3(1,1,1), albedo, metal * 0.6);

                // Контрове світло: тонкий світлий край згори-ззаду — відділяє юніта від підлоги.
                half3 viewNormal = TransformWorldToViewNormal(N);
                half rim = smoothstep(0.45, 0.95, 1 - ndv) * saturate(viewNormal.y * 0.9 - viewNormal.x * 0.35 + 0.15);
                color += _ArenaRim.rgb * (rim * _RimPower * lerp(0.35, 1, ao));

                // Світліші ребра фасок — наче художник пройшовся світлим пензлем по краях.
                color += (albedo * 0.7 + 0.12) * ((edge * _EdgeLight + lip * 0.22) * (0.35 + 0.65 * lit));

                // Скло кабіни чи візора: підсвічене зсередини, знизу яскравіше, з косими смугами відблиску.
                half glass = step(0.9, gloss) * (1 - glow);
                if (glass > 0.5)
                {
                    half inner = pow(ndv, 1.4);
                    half3 view = reflect(-V, N);
                    half streak = smoothstep(0.02, 0.05, sin(dot(view, half3(3.1, 2.3, 1.7)) * 2.6) - 0.86);
                    color = albedo * (0.35 + 1.5 * inner * (1.15 - up * 0.6)) * lerp(0.75, 1, ao) + studio * (0.10 + 0.55 * fresnel);
                    color += (albedo * 0.8 + 0.25) * (streak * 0.45);
                    color += main.color * (spec * lit * 1.2);
                }

                // Світіння (лампи, приціли, реактори).
                color = lerp(color, albedo * _Glow * lerp(0.6, 1.08, saturate(toEdge / 0.011)), glow);

                // Лінія «друку» при появі.
                float cut = _Reveal - dot(input.positionWS, ARENA_UP);
                if (_Reveal < 900) color = lerp(_RevealColor.rgb, color, smoothstep(0.0, 0.35, cut));
                // Спалах від влучання: усе яскравішає, а край силуету спалахує. Деталі моделі при цьому не зникають.
                color += (color * (1.1 * (1 - glow)) + _FlashColor.rgb * (0.06 + 0.9 * pow(1 - ndv, 2.4))) * _FlashAmount;

                color = MixFog(color, input.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // ---------- Тінь ----------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings ShadowVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = Cheer(TransformObjectToWorld(input.positionOS.xyz), input.color.b);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - output.positionWS);
                #else
                float3 lightDirection = _LightDirection;
                #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, normalWS, lightDirection)));
                return output;
            }

            half4 ShadowFragment(Varyings input) : SV_Target
            {
                ClipReveal(input.positionWS);
                return 0;
            }
            ENDHLSL
        }

        // ---------- Глибина (для затінення в кутках, SSAO) ----------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = Cheer(TransformObjectToWorld(input.positionOS.xyz), input.color.b);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half DepthFragment(Varyings input) : SV_Target
            {
                ClipReveal(input.positionWS);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = Cheer(TransformObjectToWorld(input.positionOS.xyz), input.color.b);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                ClipReveal(input.positionWS);
                return half4(normalize(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
