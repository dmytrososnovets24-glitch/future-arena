using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Записує всю музику й звуки у файли Assets/Audio і складає їх у SoundBank.
    /// Меню: Tools → Arcane Towers → Render Sounds. Файли — результат, а «ноти» й формули — у Music і SoundDesign.
    /// </summary>
    public static class AudioStudio
    {
        private const string Folder = "Assets/Audio";

        private sealed class Recipe
        {
            public SoundId Id;
            public float Volume, Pause, Spread;
            public Func<Wave>[] Variants;
        }

        /// <summary>Довгі доріжки: назва файлу → хто її рахує.</summary>
        private static readonly (string name, Func<Wave> make)[] Tracks =
        {
            ("Menu", Music.Menu), ("Battle", Music.Battle), ("FinalMinute", Music.FinalMinute), ("Crowd", SoundDesign.Crowd), ("Hangar", SoundDesign.Hangar)
        };

        /// <summary>
        /// Ефекти: гучність; найменша пауза між повторами (щоб десяток пострілів не злився в гул);
        /// spread — наскільки випадково змінюється висота.
        /// </summary>
        private static readonly Recipe[] Recipes =
        {
            One(SoundId.Click, 0.45f, 0.03f, 0.03f, SoundDesign.Click), One(SoundId.Tab, 0.50f, 0.03f, 0.02f, SoundDesign.Tab),
            One(SoundId.Select, 0.42f, 0f, 0.03f, SoundDesign.Select), One(SoundId.Place, 0.55f, 0f, 0.03f, SoundDesign.Place),
            One(SoundId.Reject, 0.45f, 0.1f, 0f, SoundDesign.Reject), One(SoundId.Claim, 0.60f, 0f, 0f, SoundDesign.Claim),
            One(SoundId.Upgrade, 0.70f, 0f, 0f, SoundDesign.Upgrade), One(SoundId.ChestShake, 0.65f, 0f, 0f, SoundDesign.ChestShake),
            One(SoundId.ChestOpen, 0.80f, 0f, 0f, SoundDesign.ChestOpen), One(SoundId.DoorsClose, 0.75f, 0.2f, 0f, SoundDesign.DoorsClose),
            One(SoundId.DoorsOpen, 0.60f, 0.2f, 0f, SoundDesign.DoorsOpen),

            One(SoundId.Tick, 0.75f, 0f, 0f, SoundDesign.Tick), One(SoundId.Go, 0.85f, 0f, 0f, SoundDesign.Go), One(SoundId.Alarm, 0.55f, 0f, 0f, SoundDesign.Alarm),
            One(SoundId.Victory, 0.95f, 0f, 0f, Music.Victory), One(SoundId.Defeat, 0.95f, 0f, 0f, Music.Defeat), One(SoundId.Draw, 0.95f, 0f, 0f, Music.Draw),

            One(SoundId.Drop, 0.50f, 0.05f, 0.05f, SoundDesign.Drop), Many(SoundId.Land, 0.60f, 0.05f, 0.06f, 2, SoundDesign.Land),
            Many(SoundId.LandHeavy, 0.85f, 0.05f, 0.04f, 2, SoundDesign.LandHeavy), Many(SoundId.Step, 0.34f, 0.09f, 0.07f, 4, SoundDesign.Step),
            Many(SoundId.Slash, 0.50f, 0.06f, 0.06f, 4, SoundDesign.Slash), Many(SoundId.Clang, 0.34f, 0.06f, 0.07f, 4, SoundDesign.Clang),
            Many(SoundId.Carbine, 0.36f, 0.06f, 0.06f, 4, SoundDesign.Carbine), Many(SoundId.DroneShot, 0.34f, 0.06f, 0.06f, 4, SoundDesign.DroneShot),
            Many(SoundId.Railgun, 0.58f, 0.05f, 0.05f, 3, SoundDesign.Railgun), Many(SoundId.TowerShot, 0.34f, 0.07f, 0.06f, 4, SoundDesign.TowerShot),
            Many(SoundId.FortressShot, 0.42f, 0.07f, 0.05f, 3, SoundDesign.FortressShot), Many(SoundId.Hit, 0.28f, 0.05f, 0.08f, 4, SoundDesign.Hit),
            Many(SoundId.ShieldHit, 0.32f, 0.08f, 0.07f, 3, SoundDesign.ShieldHit), One(SoundId.ShieldBreak, 0.85f, 0.1f, 0.03f, SoundDesign.ShieldBreak),
            Many(SoundId.Pop, 0.60f, 0.05f, 0.07f, 4, SoundDesign.Pop), Many(SoundId.Explosion, 0.85f, 0.05f, 0.05f, 3, SoundDesign.Explosion),
            Many(SoundId.TowerFall, 1.00f, 0.1f, 0.03f, 2, SoundDesign.TowerFall), One(SoundId.StrikeCharge, 0.60f, 0f, 0.02f, SoundDesign.StrikeCharge),
            One(SoundId.StrikeBlast, 1.00f, 0f, 0.03f, SoundDesign.StrikeBlast), One(SoundId.Repair, 0.60f, 0f, 0f, SoundDesign.Repair),
            Many(SoundId.Cheer, 0.60f, 0.5f, 0.03f, 2, SoundDesign.Cheer), Many(SoundId.Groan, 0.55f, 0.5f, 0.03f, 1, SoundDesign.Groan),
            Many(SoundId.Weld, 0.16f, 0.30f, 0.08f, 3, SoundDesign.Weld)
        };

        private static Recipe One(SoundId id, float volume, float pause, float spread, Func<Wave> make) =>
            new Recipe { Id = id, Volume = volume, Pause = pause, Spread = spread, Variants = new[] { make } };

        private static Recipe Many(SoundId id, float volume, float pause, float spread, int count, Func<int, Wave> make) =>
            new Recipe { Id = id, Volume = volume, Pause = pause, Spread = spread, Variants = Enumerable.Range(1, count).Select(i => (Func<Wave>)(() => make(i))).ToArray() };

        private static string TrackPath(string name) => $"{Folder}/Music/{name}.wav";
        private static string SoundPath(Recipe recipe, int variant) => $"{Folder}/Sounds/{recipe.Id}{(recipe.Variants.Length > 1 ? "_" + (variant + 1) : "")}.wav";

        [MenuItem("Tools/Arcane Towers/Render Sounds")]
        public static void RenderAll()
        {
            RenderSounds();
            RenderMusic();
        }

        public static void RenderMusic()
        {
            foreach ((string name, Func<Wave> make) in Tracks) make().Save(TrackPath(name), false);
            Import(Tracks.Select(t => TrackPath(t.name)), true);
        }

        public static void RenderSounds()
        {
            var jobs = new List<Action>();
            var files = new List<string>();
            foreach (Recipe recipe in Recipes)
                for (int i = 0; i < recipe.Variants.Length; i++)
                {
                    Func<Wave> make = recipe.Variants[i];
                    string path = SoundPath(recipe, i);
                    files.Add(path);
                    jobs.Add(() => make().Save(path, false));
                }
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 8 }, job => job());
            Import(files, false);
        }

        /// <summary>
        /// Музика читається з диска потоком. Короткі звуки завантажуються разом зі сценою (preload), інакше кожен новий
        /// звук читався б посеред бою й гра смикалася б.
        /// </summary>
        private static void Import(IEnumerable<string> paths, bool music)
        {
            AssetDatabase.Refresh();
            foreach (string path in paths)
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                AudioClipLoadType load = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                if (settings.loadType == load && settings.preloadAudioData == !music && settings.compressionFormat == AudioCompressionFormat.Vorbis && Mathf.Approximately(settings.quality, 0.7f)) continue;
                settings.loadType = load;
                settings.preloadAudioData = !music;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.7f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        /// <summary>Скласти всі файли в SoundBank; якщо їх ще немає — спершу створити.</summary>
        public static void Fill(SoundBank bank)
        {
            if (!File.Exists(TrackPath("Battle")) || !File.Exists(SoundPath(Recipes[0], 0))) RenderAll();
            AudioClip Track(string name) => Load(TrackPath(name));
            // Зведення: музика приблизно на 8 дБ тихіша за бій, щоб постріли й вибухи читалися поверх неї.
            bank.musicVolume = 0.45f;
            bank.effectsVolume = 0.62f;
            bank.menuMusic = Track("Menu");
            bank.battleMusic = Track("Battle");
            bank.finalMinuteMusic = Track("FinalMinute");
            bank.crowd = Track("Crowd");
            bank.hangar = Track("Hangar");
            bank.sounds = Recipes.Select(recipe => new SoundBank.Entry
            {
                name = recipe.Id.ToString(), id = recipe.Id, volume = recipe.Volume, pause = recipe.Pause, spread = recipe.Spread,
                clips = Enumerable.Range(0, recipe.Variants.Length).Select(i => Load(SoundPath(recipe, i))).ToArray()
            }).ToArray();
            EditorUtility.SetDirty(bank);
        }

        private static AudioClip Load(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogError("[Future Arena] Не знайдено звук: " + path);
            return clip;
        }
    }
}
