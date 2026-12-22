using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Звуковий фон місця: у бою гомонять трибуни (що азартніше, то гучніше), у меню гуде ангар.
    /// Належить до ефектів, тож слухається їхньої гучності, а не гучності музики.
    /// </summary>
    public class Ambience : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [Tooltip("Гучність трибун: спокій → вибух радості")]
        [SerializeField] private Vector2 crowdVolume = new Vector2(0.10f, 0.42f);
        [SerializeField] private float hangarVolume = 0.22f;

        private AudioSource crowd, hangar;

        private void Awake()
        {
            crowd = Create("Crowd", bank.crowd);
            hangar = Create("Hangar", bank.hangar);
        }

        private AudioSource Create(string sourceName, AudioClip clip)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.Play();
            return source;
        }

        private void Update()
        {
            bool menu = MatchCamera.MenuOnScreen;
            float effects = AudioSettingsStore.EffectsVolume, step = RealTime.Delta * 0.6f;
            float cheering = Mathf.Lerp(crowdVolume.x, crowdVolume.y, ArenaMood.Excitement);
            crowd.volume = Mathf.MoveTowards(crowd.volume, menu ? 0f : cheering * effects, step);
            hangar.volume = Mathf.MoveTowards(hangar.volume, menu ? hangarVolume * effects : 0f, step);
        }
    }
}
