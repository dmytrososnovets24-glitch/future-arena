using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Спільне освітлення 3D-сцени для шейдерів гри: колір неба (світло згори), землі (відбите знизу),
    /// контрового світла по краях моделей і відтінок тіней. Одне місце, де змінюється настрій усієї гри.
    /// Сонце повертається разом із камерою: хоч би звідки ми дивилися, світло завжди йде згори ліворуч.
    /// </summary>
    [ExecuteAlways]
    public class ArenaLook : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [Tooltip("Куди дивиться камера: 0 — уздовж поля, -90 — упоперек")]
        [SerializeField] private float heading;
        [SerializeField] private Color sky = new Color(0.62f, 0.74f, 1.00f);
        [SerializeField] private Color ground = new Color(0.30f, 0.27f, 0.36f);
        [SerializeField] private Color rim = new Color(0.75f, 0.90f, 1.00f);
        [Tooltip("На що множиться навколишнє світло в тіні: холодний відтінок замість сірого")]
        [SerializeField] private Color shade = new Color(0.74f, 0.76f, 0.92f);
        [SerializeField, Range(0f, 2f)] private float ambient = 0.72f;
        [SerializeField, Range(0f, 3f)] private float rimStrength = 1f;

        private void OnEnable() => Apply();
        private void OnValidate() => Apply();

        public void SetHeading(float degrees)
        {
            heading = degrees;
            Apply();
        }

        public void Apply()
        {
            Shader.SetGlobalColor("_ArenaSky", sky.linear * ambient);
            Shader.SetGlobalColor("_ArenaGround", ground.linear * ambient);
            Shader.SetGlobalColor("_ArenaRim", rim.linear * rimStrength);
            Shader.SetGlobalColor("_ArenaShade", shade.linear);

            // «Праворуч» і «вгору екрана» на полі для цього повороту камери.
            float h = heading * Mathf.Deg2Rad;
            var right = new Vector3(Mathf.Cos(h), -Mathf.Sin(h), 0f);
            var up = new Vector3(Mathf.Sin(h), Mathf.Cos(h), 0f);
            Shader.SetGlobalVector("_ArenaKey", (right * -0.45f + up * 0.35f + Field.Up * 0.82f).normalized);
            if (sun != null) sun.transform.rotation = Quaternion.LookRotation(right * 0.52f - up * 0.42f - Field.Up * 0.95f, up);
        }
    }
}
