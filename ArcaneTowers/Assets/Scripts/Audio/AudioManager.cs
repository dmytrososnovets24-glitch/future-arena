using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Музика й звукові ефекти. Музика сама обирає трек за станом гри: меню → бій → остання хвилина → фінал.
    /// Ефекти грають звідусіль одним рядком: AudioManager.Play(SoundId.Click). Якщо AudioManager немає
    /// (тести, портрети карт) — виклик просто нічого не робить.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [SerializeField] private GameManager game;
        [SerializeField] private MatchTimer timer;
        [Tooltip("Скільки звуків може грати одночасно")]
        [SerializeField] private int voices = 24;
        [SerializeField] private float musicFadeSeconds = 1.2f;

        private const float OpenFilter = 22000f, PausedFilter = 620f; // на паузі музика звучить «з-за стіни»
        private const float JingleTime = 5.5f;                         // після фінальної мелодії повертається тиха музика меню

        private static AudioManager instance;

        private readonly AudioSource[] music = new AudioSource[2];
        private readonly AudioLowPassFilter[] filters = new AudioLowPassFilter[2];
        private int activeMusic;
        private AudioSource[] sfx;
        private readonly Dictionary<SoundId, SoundBank.Entry> sounds = new Dictionary<SoundId, SoundBank.Entry>();
        private readonly Dictionary<SoundId, float> lastPlayed = new Dictionary<SoundId, float>();

        // Налаштування гравця (кешуємо, щоб не читати PlayerPrefs на кожен звук).
        private float musicSetting = 1f, effectsSetting = 1f;

        private float cutoff = OpenFilter;
        private float duck;            // 1 — музику повністю приглушено вибухом, далі повертається
        private float sinceJingle = -1f;
        private bool lastMinute;
        private int lastNumber = -1;
        private MatchState lastState;

        private void Awake()
        {
            instance = this;
            foreach (SoundBank.Entry entry in bank.sounds) sounds[entry.id] = entry;
            for (int i = 0; i < 2; i++)
            {
                music[i] = CreateSource($"Music_{i}", true);
                filters[i] = music[i].gameObject.AddComponent<AudioLowPassFilter>();
            }
            sfx = new AudioSource[voices];
            for (int i = 0; i < voices; i++) sfx[i] = CreateSource($"Sfx_{i}", false);
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f; // 2D-звук, напрям задаємо самі
            return source;
        }

        private void OnEnable()
        {
            GameEvents.CardPlayed += OnCardPlayed;
            GameEvents.CardSelected += OnCardSelected;
            GameEvents.PlayRejected += OnPlayRejected;
            GameEvents.ProjectileHit += OnProjectileHit;
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            AudioSettingsStore.Changed += ReadSettings;
            ReadSettings();
        }

        private void OnDisable()
        {
            GameEvents.CardPlayed -= OnCardPlayed;
            GameEvents.CardSelected -= OnCardSelected;
            GameEvents.PlayRejected -= OnPlayRejected;
            GameEvents.ProjectileHit -= OnProjectileHit;
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            AudioSettingsStore.Changed -= ReadSettings;
        }

        private void ReadSettings()
        {
            musicSetting = AudioSettingsStore.EffectiveMusicVolume;
            effectsSetting = AudioSettingsStore.EffectsVolume;
        }

        private void Update()
        {
            UpdateCountdown();
            UpdateMusic(RealTime.Delta); // реальний час: музика живе й на паузі, і в уповільненні
        }

        // ---------- Музика ----------

        /// <summary>Який трек зараз потрібен і наскільки гучно.</summary>
        private AudioClip WantedMusic(out float volume)
        {
            volume = 1f;
            switch (game.State)
            {
                case MatchState.Menu:
                    return bank.menuMusic;
                case MatchState.Ended:
                    // Спершу музика стихає під вибух фортеці, потім грає фінальна мелодія, а після неї — тихо тема меню.
                    if (sinceJingle >= 0f) sinceJingle += RealTime.Delta;
                    volume = sinceJingle > JingleTime ? 0.6f : 0f;
                    return sinceJingle > JingleTime ? bank.menuMusic : music[activeMusic].clip;
                default:
                    return lastMinute ? bank.finalMinuteMusic : bank.battleMusic;
            }
        }

        private void UpdateMusic(float dt)
        {
            if (!lastMinute && game.State == MatchState.Playing && timer.IsLastMinute)
            {
                lastMinute = true;
                PlayOne(SoundId.Alarm);
            }

            AudioClip wanted = WantedMusic(out float volume);
            if (music[activeMusic].clip != wanted)
            {
                activeMusic = 1 - activeMusic;
                music[activeMusic].clip = wanted;
                music[activeMusic].volume = 0f;
                music[activeMusic].Play();
            }

            // Два джерела плавно змінюють одне одного. Гучність = база × налаштування гравця × приглушення від вибуху.
            duck = Mathf.MoveTowards(duck, 0f, dt / 1.4f);
            float target = bank.musicVolume * musicSetting * volume;
            float step = dt * Mathf.Max(bank.musicVolume, 0.01f) / Mathf.Max(0.01f, musicFadeSeconds);
            for (int i = 0; i < 2; i++)
            {
                float goal = i == activeMusic ? target * (1f - duck) : 0f;
                float speed = i == activeMusic && duck > 0f ? step * 6f : step;
                music[i].volume = Mathf.MoveTowards(music[i].volume, goal, speed);
                if (i != activeMusic && music[i].volume <= 0f && music[i].isPlaying) music[i].Stop();
            }

            cutoff = Mathf.Lerp(cutoff, game.IsPaused ? PausedFilter : OpenFilter, 1f - Mathf.Exp(-dt * 7f));
            foreach (AudioLowPassFilter filter in filters) filter.cutoffFrequency = cutoff;
        }

        /// <summary>Фінальна мелодія — її запускає екран результату, коли на нього падає напис.</summary>
        public static void PlayResult(MatchOutcome outcome)
        {
            if (instance == null) return;
            instance.sinceJingle = 0f;
            instance.PlayOne(outcome == MatchOutcome.PlayerWin ? SoundId.Victory : outcome == MatchOutcome.EnemyWin ? SoundId.Defeat : SoundId.Draw);
        }

        // ---------- Відлік ----------

        private void UpdateCountdown()
        {
            if (game.State == MatchState.Countdown)
            {
                int number = Mathf.CeilToInt(game.CountdownRemaining);
                if (number != lastNumber && number > 0)
                {
                    lastNumber = number;
                    PlayOne(SoundId.Tick);
                }
            }
            else if (lastState == MatchState.Countdown && game.State == MatchState.Playing)
            {
                PlayOne(SoundId.Go);
            }
            lastState = game.State;
        }

        // ---------- Події гри ----------

        private void OnCardPlayed(Team team, CardData card, Vector2 position)
        {
            if (team == Team.Player) PlayOne(SoundId.Place);
        }

        private void OnCardSelected(int slot)
        {
            if (slot >= 0) PlayOne(SoundId.Select);
        }

        private void OnPlayRejected(PlayResult result) => PlayOne(SoundId.Reject);
        private void OnProjectileHit(Vector2 position) => PlayAt(SoundId.Hit, position);
        private void OnTowerDestroyed(Tower tower) => PlayOne(tower.Team == Team.Enemy ? SoundId.Cheer : SoundId.Groan);

        // ---------- Відтворення ----------

        /// <summary>Зіграти звук посередині (інтерфейс, оголошення).</summary>
        public static void Play(SoundId id, float volume = 1f, float pitch = 1f)
        {
            if (instance != null) instance.PlayOne(id, volume, pitch);
        }

        /// <summary>Звук із точки поля: що лівіше на екрані, то лівіше в навушниках; за краєм екрана — тихіше.</summary>
        public static void PlayAt(SoundId id, Vector3 position, float volume = 1f)
        {
            if (instance == null) return;
            float side = 0f;
            Camera view = Camera.main;
            if (view != null)
            {
                Vector3 point = view.WorldToViewportPoint(position);
                side = Mathf.Clamp((point.x - 0.5f) * 1.3f, -0.8f, 0.8f);
                float outside = Mathf.Max(Mathf.Abs(point.x - 0.5f), Mathf.Abs(point.y - 0.5f)) - 0.5f;
                volume *= Mathf.Lerp(1f, 0.35f, outside * 2f);
            }
            // В уповільненні й звуки нижчають.
            instance.PlayOne(id, volume, Mathf.Lerp(0.72f, 1f, Time.timeScale), side);
        }

        /// <summary>На мить приглушити музику, щоб великий вибух прозвучав на повну: 0.5 — удвічі.</summary>
        public static void Duck(float amount)
        {
            if (instance != null) instance.duck = Mathf.Max(instance.duck, amount);
        }

        private void PlayOne(SoundId id, float volume = 1f, float pitch = 1f, float side = 0f)
        {
            if (effectsSetting <= 0f || volume <= 0.01f || !sounds.TryGetValue(id, out SoundBank.Entry entry) || entry.clips.Length == 0) return;
            if (entry.pause > 0f)
            {
                if (lastPlayed.TryGetValue(id, out float last) && RealTime.Now - last < entry.pause) return;
                lastPlayed[id] = RealTime.Now;
            }

            AudioSource source = FreeVoice();
            source.clip = entry.clips[Random.Range(0, entry.clips.Length)];
            source.volume = volume * entry.volume * bank.effectsVolume * effectsSetting;
            source.pitch = pitch * Random.Range(1f - entry.spread, 1f + entry.spread);
            source.panStereo = side;
            source.Play();
        }

        /// <summary>Вільне джерело; якщо всі зайняті — те, що вже майже дограло.</summary>
        private AudioSource FreeVoice()
        {
            AudioSource best = sfx[0];
            float least = float.MaxValue;
            foreach (AudioSource source in sfx)
            {
                if (!source.isPlaying) return source;
                float left = source.clip.length - source.time;
                if (left >= least) continue;
                least = left;
                best = source;
            }
            return best;
        }
    }
}
