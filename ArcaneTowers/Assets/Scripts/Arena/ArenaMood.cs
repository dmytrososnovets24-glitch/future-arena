using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// «Настрій» арени: біжить енергія неоновими лініями, над річкою проскакують блискавки, радіють глядачі.
    /// В останню хвилину (подвоєна енергія) усе прискорюється, а річка стає розпеченою.
    /// Від приземлень і вибухів щілинами підлоги розбігаються хвилі світла.
    /// Значення потрапляють у шейдери арени через глобальні змінні _Arena….
    /// </summary>
    public class ArenaMood : MonoBehaviour
    {
        [Tooltip("Лампи вздовж річки")]
        [SerializeField] private Light[] riverLights;

        private static readonly int TimeId = Shader.PropertyToID("_ArenaTime");
        private static readonly int OverdriveId = Shader.PropertyToID("_ArenaOverdrive");
        private static readonly int CheerId = Shader.PropertyToID("_ArenaCheer");
        private static readonly int WavesId = Shader.PropertyToID("_ArenaWaves");
        private static readonly Color Calm = new Color(0.55f, 0.35f, 1f), Hot = new Color(1f, 0.42f, 0.22f);
        private static readonly Color CalmBolt = new Color(0.78f, 0.62f, 1f), HotBolt = new Color(1f, 0.72f, 0.45f);

        private static ArenaMood instance;

        private readonly Vector4[] waves = new Vector4[6]; // x, y — центр; z — радіус; w — сила
        private int nextWave;
        private float flow;
        private float overdrive;
        private float cheer = 0.25f;
        private float nextBolt = 1f;

        private void Awake() => instance = this;

        private void OnEnable()
        {
            GameEvents.UnitDied += OnUnitDied;
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            GameEvents.FireballExploded += OnStrike;
        }

        private void OnDisable()
        {
            GameEvents.UnitDied -= OnUnitDied;
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            GameEvents.FireballExploded -= OnStrike;
        }

        private void OnUnitDied(Unit _) => Cheer(0.35f);
        private void OnTowerDestroyed(Tower _) => Cheer(1.6f);
        private void OnStrike(Vector2 _, float __) => Cheer(0.6f);

        /// <summary>Хвиля світла в щілинах підлоги від точки поля: 1 — приземлення, 3 — вибух фортеці.</summary>
        public static void Wave(Vector2 center, float strength)
        {
            if (instance == null) return;
            instance.waves[instance.nextWave] = new Vector4(center.x, center.y, 0f, strength);
            instance.nextWave = (instance.nextWave + 1) % instance.waves.Length;
        }

        /// <summary>Наскільки збуджені трибуни: 0 — спокій, 1 — усі на ногах.</summary>
        public static float Excitement => instance == null ? 0f : Mathf.Clamp01(instance.cheer);

        /// <summary>Глядачі підскакують; більше за 1 — радітимуть довше.</summary>
        public void Cheer(float amount) => cheer = Mathf.Min(cheer + amount, 2.2f);

        private void Update()
        {
            float dt = Time.deltaTime;
            MatchTimer timer = MatchTimer.Instance;
            bool last = timer != null && timer.IsRunning && timer.IsLastMinute;
            overdrive = Mathf.MoveTowards(overdrive, last ? 1f : 0f, dt * 0.8f);
            flow += dt * (1f + overdrive * 1.1f);
            cheer = Mathf.MoveTowards(cheer, 0.12f + overdrive * 0.25f, dt * 0.35f);

            Shader.SetGlobalFloat(TimeId, flow);
            Shader.SetGlobalFloat(OverdriveId, overdrive);
            Shader.SetGlobalFloat(CheerId, Mathf.Clamp01(cheer));

            for (int i = 0; i < waves.Length; i++)
            {
                waves[i].z += dt * 11f;
                waves[i].w *= Mathf.Exp(-2.4f * dt);
            }
            Shader.SetGlobalVectorArray(WavesId, waves);

            for (int i = 0; i < riverLights.Length; i++)
            {
                float flicker = 0.85f + 0.3f * (Mathf.PerlinNoise(flow * 2.3f, i * 7.7f) - 0.5f);
                riverLights[i].color = Color.Lerp(Calm, Hot, overdrive);
                riverLights[i].intensity = (3.4f + overdrive * 2.2f) * flicker;
            }

            nextBolt -= dt * (1f + overdrive * 2.2f);
            if (nextBolt > 0f) return;
            nextBolt = Random.Range(0.7f, 2.1f);
            Spark();
        }

        /// <summary>Розряд уздовж річки, між мостами або біля воріт.</summary>
        private void Spark()
        {
            float x = Random.Range(-9f, 9f), length = Random.Range(1.4f, 3f) * (Random.value < 0.5f ? 1f : -1f);
            Color color = Color.Lerp(CalmBolt, HotBolt, overdrive);
            Fx.Lightning(new Vector3(x, Random.Range(-0.7f, 0.7f), 0.15f), new Vector3(x + length, Random.Range(-0.7f, 0.7f), 0.15f), color, 0.10f, Random.Range(0.12f, 0.24f));
        }
    }
}
