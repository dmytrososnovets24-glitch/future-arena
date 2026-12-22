using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Усі короткі звуки гри. Нові додавати в кінець: номери збережено в SoundBank.asset.</summary>
    public enum SoundId
    {
        // Інтерфейс
        Click, Tab, Select, Place, Reject, Claim, Upgrade, ChestShake, ChestOpen, DoorsClose, DoorsOpen,
        // Матч
        Tick, Go, Alarm, Victory, Defeat, Draw,
        // Бій
        Drop, Land, LandHeavy, Step, Slash, Clang, Carbine, DroneShot, Railgun, TowerShot, FortressShot, Hit,
        ShieldHit, ShieldBreak, Pop, Explosion, TowerFall, StrikeCharge, StrikeBlast, Repair,
        // Трибуни й ангар
        Cheer, Groan, Weld
    }

    /// <summary>
    /// Уся музика й звуки в одному ассеті (Assets/Data/Audio/SoundBank.asset). Файли створює AudioStudio;
    /// щоб замінити звук на свій — перетягніть інший кліп у потрібне поле.
    /// </summary>
    [CreateAssetMenu(menuName = "Arcane Towers/Sound Bank", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [HideInInspector] public string name; // підпис у списку Inspector
            public SoundId id;
            [Tooltip("Якщо кліпів кілька, щоразу грає випадковий — звук не набридає")]
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume;
            [Tooltip("Найменша пауза між повторами, секунди")]
            public float pause;
            [Tooltip("Наскільки випадково змінюється висота: 0.05 — на 5 %")]
            public float spread;
        }

        [Header("Музика")]
        public AudioClip menuMusic;
        public AudioClip battleMusic;
        [Tooltip("Музика останньої хвилини (енергія ×2)")]
        public AudioClip finalMinuteMusic;
        [Range(0f, 1f)] public float musicVolume = 0.45f;

        [Header("Фон")]
        [Tooltip("Гомін трибун")]
        public AudioClip crowd;
        [Tooltip("Гул ангара в меню")]
        public AudioClip hangar;

        [Header("Звуки")]
        public Entry[] sounds;
        [Range(0f, 1f)] public float effectsVolume = 0.62f;
    }
}
