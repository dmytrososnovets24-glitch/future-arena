using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Усі звуки гри в одному ассеті (Assets/Data/Audio/SoundBank.asset).
    /// Щоб замінити звук — перетягніть інший файл у потрібне поле в Inspector.
    /// Якщо в полі кілька кліпів, щоразу грає випадковий (звук не набридає).
    /// </summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Sound Bank", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        [Header("Музика")]
        public AudioClip battleMusic;
        [Tooltip("Музика останньої хвилини (енергія ×2)")]
        public AudioClip finalMinuteMusic;
        [Range(0f, 1f)] public float musicVolume = 0.35f;

        [Header("Карти")]
        public AudioClip[] cardPlaced;
        public AudioClip[] spellCast;
        public AudioClip[] cardSelected;
        public AudioClip[] playRejected;

        [Header("Бій")]
        public AudioClip[] meleeHit;
        public AudioClip[] rangedShot;
        public AudioClip[] projectileImpact;
        public AudioClip[] towerShot;
        public AudioClip[] unitDeath;
        public AudioClip[] towerDestroyed;
        public AudioClip[] explosion;

        [Header("Матч")]
        public AudioClip countdownTick;
        public AudioClip countdownGo;
        public AudioClip victory;
        public AudioClip defeat;
        public AudioClip draw;

        [Header("Гучність")]
        [Range(0f, 1f)] public float effectsVolume = 0.7f;
    }
}
