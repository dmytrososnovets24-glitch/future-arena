using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Налаштування 3D-рендера: ассет URP з тінями, згладжуванням, затіненням у кутках (SSAO), сяйвом яскравих
    /// деталей (Bloom) і корекцією кольору. Створюється кодом, щоб проєкт можна було зібрати «з нуля» однією командою.
    /// </summary>
    public static class RenderSetup
    {
        private const string Folder = "Assets/Settings";
        private const string ProfilePath = Folder + "/Arena3D_Post.asset";

        /// <summary>Рівні якості від найшвидшого. Гра сама обирає рівень (GraphicsQuality) або його задає гравець.</summary>
        private static readonly (string name, MsaaQuality smoothing, int shadows, SoftShadowQuality soft, float scale, bool occlusion)[] Levels =
        {
            ("Low", MsaaQuality.Disabled, 1024, SoftShadowQuality.Low, 0.8f, false),
            ("Medium", MsaaQuality._2x, 2048, SoftShadowQuality.Medium, 1f, false),
            ("High", MsaaQuality._4x, 4096, SoftShadowQuality.High, 1f, true)
        };

        public static void Apply()
        {
            var pipelines = new UniversalRenderPipelineAsset[Levels.Length];
            for (int i = 0; i < Levels.Length; i++) pipelines[i] = GetPipeline(i);
            GraphicsSettings.defaultRenderPipeline = pipelines[Levels.Length - 1];

            // Рівні проєкту (Project Settings → Quality) — рівно ці три.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            SerializedProperty list = settings.FindProperty("m_QualitySettings");
            list.arraySize = Levels.Length;
            for (int i = 0; i < Levels.Length; i++)
            {
                SerializedProperty level = list.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = Levels[i].name;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipelines[i];
                level.FindPropertyRelative("vSyncCount").intValue = 1;
                level.FindPropertyRelative("anisotropicTextures").intValue = 1;
                level.FindPropertyRelative("globalTextureMipmapLimit").intValue = 0;
                level.FindPropertyRelative("skinWeights").intValue = 4;
                level.FindPropertyRelative("lodBias").floatValue = 1f;
            }
            SerializedProperty platforms = settings.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < platforms.arraySize; i++) platforms.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = Levels.Length - 1;
            settings.FindProperty("m_CurrentQuality").intValue = Levels.Length - 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.SetQualityLevel(Levels.Length - 1, true);
            AssetDatabase.SaveAssets();
        }

        private static UniversalRenderPipelineAsset GetPipeline(int index)
        {
            var level = Levels[index];
            UniversalRendererData renderer = GetRenderer(level.occlusion ? "Arena3D_Renderer" : "Arena3D_RendererFast", level.occlusion);
            string path = index == Levels.Length - 1 ? Folder + "/Arena3D_URP.asset" : $"{Folder}/Arena3D_URP_{level.name}.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, path);
            }

            var s = new SerializedObject(pipeline);
            s.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            s.FindProperty("m_RequireDepthTexture").boolValue = true;
            s.FindProperty("m_SupportsHDR").boolValue = true;
            s.FindProperty("m_MSAA").intValue = (int)level.smoothing;
            s.FindProperty("m_RenderScale").floatValue = level.scale;
            s.FindProperty("m_UpscalingFilter").intValue = (int)(level.scale < 1f ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto);
            s.FindProperty("m_MainLightShadowmapResolution").intValue = level.shadows;
            s.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8;
            s.FindProperty("m_ShadowDistance").floatValue = 75f;
            s.FindProperty("m_ShadowCascadeCount").intValue = 1;
            s.FindProperty("m_ShadowDepthBias").floatValue = 0.6f;
            s.FindProperty("m_ShadowNormalBias").floatValue = 0.5f;
            s.FindProperty("m_SoftShadowsSupported").boolValue = true;
            s.FindProperty("m_SoftShadowQuality").intValue = (int)level.soft;
            s.FindProperty("m_ColorGradingMode").intValue = (int)ColorGradingMode.HighDynamicRange;
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            return pipeline;
        }

        private static UniversalRendererData GetRenderer(string name, bool occlusion)
        {
            string path = $"{Folder}/{name}.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, path);
            }
            renderer.renderingMode = RenderingMode.ForwardPlus;
            if (!occlusion)
            {
                EditorUtility.SetDirty(renderer);
                return renderer;
            }

            // SSAO: темніші стики й кути, моделі «стоять» на підлозі.
            ScreenSpaceAmbientOcclusion ssao = null;
            foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
                if (feature is ScreenSpaceAmbientOcclusion found) ssao = found;
            if (ssao == null)
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "SSAO";
                AssetDatabase.AddObjectToAsset(ssao, renderer);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long id);
                var r = new SerializedObject(renderer);
                SerializedProperty list = r.FindProperty("m_RendererFeatures"), map = r.FindProperty("m_RendererFeatureMap");
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = ssao;
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                r.ApplyModifiedPropertiesWithoutUndo();
            }
            var a = new SerializedObject(ssao);
            a.FindProperty("m_Settings.Intensity").floatValue = 1.6f;
            a.FindProperty("m_Settings.Radius").floatValue = 0.28f;
            a.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.2f;
            a.FindProperty("m_Settings.Samples").intValue = 0; // найбільше проб
            a.FindProperty("m_Settings.Falloff").floatValue = 150f;
            a.ApplyModifiedPropertiesWithoutUndo();
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
            return renderer;
        }

        /// <summary>Обробка зображення: сяйво, корекція кольору, легке затемнення країв.</summary>
        public static VolumeProfile GetPostProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            Bloom bloom = GetEffect<Bloom>(profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(2.6f);
            bloom.scatter.Override(0.66f);
            bloom.highQualityFiltering.Override(true);

            Tonemapping tone = GetEffect<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);

            ColorAdjustments color = GetEffect<ColorAdjustments>(profile);
            color.postExposure.Override(0.12f);
            color.contrast.Override(12f);
            color.saturation.Override(10f);

            Vignette vignette = GetEffect<Vignette>(profile);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return profile;
        }

        private static T GetEffect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T effect)) return effect;
            effect = profile.Add<T>(false);
            effect.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }

        /// <summary>Сонце, навколишнє світло й обробка зображення — однакові для бою, меню та портретів карт.</summary>
        public static Light CreateLighting(Transform parent)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(parent, false);
            sun.type = LightType.Directional;
            // Світло йде згори ліворуч-ззаду («угору» — це −Z).
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.52f, -0.42f, 0.95f), Vector3.up);
            sun.color = new Color(1f, 0.945f, 0.86f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;

            var look = new GameObject("Look").AddComponent<ArenaLook>();
            look.transform.SetParent(parent, false);
            EditorAssetUtils.SetField(look, "sun", sun);
            look.Apply();

            var volume = new GameObject("PostProcessing").AddComponent<Volume>();
            volume.transform.SetParent(parent, false);
            volume.isGlobal = true;
            volume.sharedProfile = GetPostProfile();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.gray;
            RenderSettings.skybox = null;
            return sun;
        }
    }
}
