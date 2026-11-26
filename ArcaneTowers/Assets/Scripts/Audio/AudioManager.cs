using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Звук гри: фонова музика (з плавною зміною треку в останню хвилину) і звукові ефекти подій.
    /// Слухає GameEvents, тож ігрова логіка про звук нічого не знає.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [SerializeField] private GameManager game;
        [SerializeField] private MatchTimer timer;
        [Tooltip("Скільки звуків може грати одночасно")]
        [SerializeField] private int voices = 10;
        [SerializeField] private float musicFadeSeconds = 1.5f;

        private AudioSource musicA;
        private AudioSource musicB;
        private AudioSource activeMusic;
        private readonly List<AudioSource> sfx = new List<AudioSource>();
        private int nextVoice;

        // Захист від «каші» звуків: один і той самий звук не частіше ніж раз на minInterval.
        private readonly Dictionary<AudioClip[], float> lastPlayed = new Dictionary<AudioClip[], float>();

        // Налаштування гравця (кешуємо, щоб не читати PlayerPrefs на кожен звук).
        private float musicSetting = 1f;
        private float effectsSetting = 1f;

        private bool finalMinuteStarted;
        private int lastCountdownNumber = -1;
        private MatchState lastState;

        private void Awake()
        {
            musicA = CreateSource("MusicA", true);
            musicB = CreateSource("MusicB", true);
            for (int i = 0; i < voices; i++) sfx.Add(CreateSource($"Sfx_{i}", false));
        }

        private void OnEnable()
        {
            GameEvents.CardPlayed += OnCardPlayed;
            GameEvents.CardSelected += OnCardSelected;
            GameEvents.PlayRejected += OnPlayRejected;
            GameEvents.UnitAttacked += OnUnitAttacked;
            GameEvents.ProjectileHit += OnProjectileHit;
            GameEvents.TowerFired += OnTowerFired;
            GameEvents.UnitDied += OnUnitDied;
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            GameEvents.FireballExploded += OnFireballExploded;
            game.MatchEnded += OnMatchEnded;
            AudioSettingsStore.Changed += ReadSettings;
            ReadSettings();
        }

        private void ReadSettings()
        {
            musicSetting = AudioSettingsStore.EffectiveMusicVolume;
            effectsSetting = AudioSettingsStore.EffectsVolume;
        }

        private void OnDisable()
        {
            GameEvents.CardPlayed -= OnCardPlayed;
            GameEvents.CardSelected -= OnCardSelected;
            GameEvents.PlayRejected -= OnPlayRejected;
            GameEvents.UnitAttacked -= OnUnitAttacked;
            GameEvents.ProjectileHit -= OnProjectileHit;
            GameEvents.TowerFired -= OnTowerFired;
            GameEvents.UnitDied -= OnUnitDied;
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            GameEvents.FireballExploded -= OnFireballExploded;
            game.MatchEnded -= OnMatchEnded;
            AudioSettingsStore.Changed -= ReadSettings;
        }

        private void Start()
        {
            PlayMusic(bank.battleMusic);
        }

        private void Update()
        {
            UpdateCountdownSounds();
            UpdateMusic();
        }

        // ---------- Музика ----------

        private void PlayMusic(AudioClip clip)
        {
            if (clip == null) return;

            AudioSource next = activeMusic == musicA ? musicB : musicA;
            next.clip = clip;
            next.volume = 0f;
            next.Play();
            activeMusic = next;
        }

        private void UpdateMusic()
        {
            // Динамічна музика: в останню хвилину — інший, бадьоріший трек.
            if (!finalMinuteStarted && game.State == MatchState.Playing && timer.IsLastMinute)
            {
                finalMinuteStarted = true;
                PlayMusic(bank.finalMinuteMusic != null ? bank.finalMinuteMusic : bank.battleMusic);
            }

            // Плавне перехресне згасання двох джерел (реальний час — працює і під час паузи та «слоу-мо»).
            // Гучність = базова з SoundBank × налаштування гравця (0, якщо музику вимкнено).
            float baseVolume = bank.musicVolume * musicSetting;
            float target = game.State == MatchState.Ended ? baseVolume * 0.3f : baseVolume;
            float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, musicFadeSeconds);
            foreach (AudioSource source in new[] { musicA, musicB })
            {
                float goal = source == activeMusic ? target : 0f;
                source.volume = Mathf.MoveTowards(source.volume, goal, step);
                if (source != activeMusic && source.volume <= 0f && source.isPlaying) source.Stop();
            }
        }

        // ---------- Відлік ----------

        private void UpdateCountdownSounds()
        {
            if (game.State == MatchState.Countdown)
            {
                int number = Mathf.CeilToInt(game.CountdownRemaining);
                if (number != lastCountdownNumber && number > 0)
                {
                    lastCountdownNumber = number;
                    PlayOne(bank.countdownTick, 0.8f);
                }
            }
            else if (lastState == MatchState.Countdown && game.State == MatchState.Playing)
            {
                PlayOne(bank.countdownGo, 0.9f);
            }

            lastState = game.State;
        }

        // ---------- Події ----------

        private void OnCardPlayed(Team team, CardData card, Vector2 position)
        {
            float volume = team == Team.Player ? 1f : 0.6f; // свої дії — гучніше
            Play(card.IsSpell ? bank.spellCast : bank.cardPlaced, volume);
        }

        private void OnCardSelected(int slot)
        {
            if (slot >= 0) Play(bank.cardSelected, 0.6f);
        }

        private void OnPlayRejected(PlayResult result) => Play(bank.playRejected, 0.8f);

        private void OnUnitAttacked(Unit unit, Health target, bool ranged) =>
            Play(ranged ? bank.rangedShot : bank.meleeHit, ranged ? 0.45f : 0.55f, 0.08f);

        private void OnProjectileHit(Vector2 position) => Play(bank.projectileImpact, 0.35f, 0.08f);

        private void OnTowerFired(Tower tower) => Play(bank.towerShot, 0.3f, 0.12f);

        private void OnUnitDied(Unit unit) => Play(bank.unitDeath, 0.6f, 0.06f);

        private void OnTowerDestroyed(Tower tower) => Play(bank.towerDestroyed, 1f);

        private void OnFireballExploded(Vector2 position, float radius) => Play(bank.explosion, 1f);

        private void OnMatchEnded(MatchResult result)
        {
            switch (result.Outcome)
            {
                case MatchOutcome.PlayerWin: PlayOne(bank.victory, 1f); break;
                case MatchOutcome.EnemyWin: PlayOne(bank.defeat, 1f); break;
                default: PlayOne(bank.draw != null ? bank.draw : bank.defeat, 1f); break;
            }
        }

        // ---------- Відтворення ----------

        /// <summary>Грає випадковий кліп із набору (не частіше, ніж раз на minInterval секунд).</summary>
        private void Play(AudioClip[] clips, float volume, float minInterval = 0f)
        {
            if (clips == null || clips.Length == 0) return;

            if (minInterval > 0f)
            {
                if (lastPlayed.TryGetValue(clips, out float last) && Time.unscaledTime - last < minInterval) return;
                lastPlayed[clips] = Time.unscaledTime;
            }

            PlayOne(clips[Random.Range(0, clips.Length)], volume, Random.Range(0.92f, 1.08f));
        }

        private void PlayOne(AudioClip clip, float volume, float pitch = 1f)
        {
            if (clip == null) return;

            AudioSource source = sfx[nextVoice];
            nextVoice = (nextVoice + 1) % sfx.Count;

            if (effectsSetting <= 0f) return;

            source.pitch = pitch;
            source.PlayOneShot(clip, volume * bank.effectsVolume * effectsSetting);
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f; // 2D-звук
            source.ignoreListenerPause = true;
            return source;
        }
    }
}
