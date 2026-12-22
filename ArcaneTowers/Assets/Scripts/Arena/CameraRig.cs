using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Камера бою. Широкий екран: дивиться впоперек поля — база гравця ліворуч, ворожа праворуч, юніти видно збоку.
    /// Вертикальний екран: дивиться вздовж поля — гравець унизу, ворог угорі.
    /// Відстань рахується сама: поле має точно вписатися в «вікно», вільне від інтерфейсу (safe).
    /// Тут же — тряска від вибухів, наближення до зруйнованої фортеці й переведення точки екрана на поле.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        [System.Serializable]
        public struct View
        {
            [Tooltip("Куди «вгору екрана»: 0 — до ворожої бази, -90 — упоперек поля")]
            public float heading;
            [Tooltip("Кут нахилу до поля: 90 — просто згори")]
            public float pitch;
            public float fov;
            [Tooltip("Вікно для поля в частках екрана: ліво, низ, право, верх")]
            public Vector4 safe;
        }

        [SerializeField] private View landscape = new View { heading = -90f, pitch = 50f, fov = 22f, safe = new Vector4(0.03f, 0.165f, 0.97f, 0.925f) };
        [SerializeField] private View portrait = new View { heading = 0f, pitch = 56f, fov = 26f, safe = new Vector4(0.015f, 0.222f, 0.985f, 0.872f) };
        [SerializeField] private ArenaLook look;

        [Header("Тряска")]
        [SerializeField] private float shakeDecay = 2.4f;
        [SerializeField] private float shakeOffset = 0.85f;
        [SerializeField] private float shakeAngle = 1.1f;

        private Camera cam;
        private Vector3 basePosition;
        private Quaternion baseRotation = Quaternion.identity;
        private float trauma;
        private float baseFov, baseNear, baseFar;
        private float labelTop = 0.867f;                  // вище починається верхня панель інтерфейсу
        private Vector3 shotPosition;                     // особливий кадр (меню, фінал): звідки камера дивиться
        private Quaternion shotRotation = Quaternion.identity;
        private float shotFov, shotFar;
        private float shot, shotWanted, shotSpeed = 1f;   // 0 — звичайний вид на поле, 1 — особливий кадр

        public static CameraRig Instance { get; private set; }
        public Camera Camera => cam != null ? cam : cam = GetComponent<Camera>();
        public float Heading { get; private set; }

        private void Awake() => Instance = this;

        /// <summary>Поставити камеру під співвідношення сторін екрана.</summary>
        public void Apply(float aspect, bool wide)
        {
            View view = wide ? landscape : portrait;
            Heading = view.heading;
            Camera.orthographic = false;
            baseFov = view.fov;
            labelTop = wide ? 0.867f : 0.9f;

            baseRotation = Rotation(view.heading, view.pitch);
            Fit(view, aspect);
            Place();
        }

        /// <summary>Якщо підпис заліз би під верхню панель інтерфейсу — зсунути його вниз по екрану.</summary>
        public Vector3 KeepBelowPanel(Vector3 point)
        {
            Vector3 view = Camera.WorldToViewportPoint(point);
            if (view.y <= labelTop) return point;
            float screenHeight = 2f * view.z * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad); // у світових одиницях
            return point - transform.up * ((view.y - labelTop) * screenHeight);
        }

        /// <summary>Плавно наблизитися до точки поля (кінець матчу). part — наскільки ближче: 0.5 — удвічі.</summary>
        public void ZoomTo(Vector2 point, float height, float part, float seconds)
        {
            Vector3 center = Field.Point(point, height);
            float distance = Vector3.Dot(center - basePosition, baseRotation * Vector3.forward);
            SetShot(center - baseRotation * Vector3.forward * (distance * part), baseRotation, baseFov, baseFar, seconds);
        }

        /// <summary>
        /// Перевести камеру в заданий кадр за seconds секунд (0 — миттєво). far — як далеко видно: що ближче межа,
        /// то чіткіші тіні.
        /// </summary>
        public void SetShot(Vector3 position, Quaternion rotation, float fov, float far, float seconds)
        {
            shotPosition = position;
            shotRotation = rotation;
            shotFov = fov;
            shotFar = far;
            shotWanted = 1f;
            shotSpeed = seconds > 0f ? 1f / seconds : 1000f;
            if (seconds <= 0f) shot = 1f;
            Place();
        }

        /// <summary>Повернутися до звичайного виду поля.</summary>
        public void ReleaseShot(float seconds)
        {
            shotWanted = 0f;
            shotSpeed = seconds > 0f ? 1f / seconds : 1000f;
            if (seconds <= 0f) shot = 0f;
            Place();
        }

        private static Quaternion Rotation(float heading, float pitch)
        {
            float h = heading * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
            var forward = new Vector3(Mathf.Sin(h) * Mathf.Cos(p), Mathf.Cos(h) * Mathf.Cos(p), Mathf.Sin(p));
            return Quaternion.LookRotation(forward, Field.Up);
        }

        /// <summary>
        /// Підбір відстані: проєктуємо кути поля й верхівки фортець на екран, дивимося, скільки місця вони займають,
        /// і відсуваємо або зсуваємо камеру. За кілька повторів поле точно лягає у вікно.
        /// </summary>
        private void Fit(View view, float aspect)
        {
            float halfW = ArenaLayout.Width * 0.5f + 0.7f, halfH = ArenaLayout.Height * 0.5f + 0.5f;
            Vector3[] points =
            {
                new Vector3(-halfW, -halfH), new Vector3(halfW, -halfH), new Vector3(-halfW, halfH), new Vector3(halfW, halfH),
                Field.Point(new Vector2(0f, ArenaLayout.FortressY), 4.3f), Field.Point(new Vector2(0f, -ArenaLayout.FortressY), 4.3f)
            };
            float tan = Mathf.Tan(view.fov * 0.5f * Mathf.Deg2Rad);
            Vector3 forward = baseRotation * Vector3.forward, right = baseRotation * Vector3.right, up = baseRotation * Vector3.up;
            Quaternion inverse = Quaternion.Inverse(baseRotation);
            Vector3 center = Vector3.zero;
            float distance = 45f;

            for (int step = 0; step < 24; step++)
            {
                Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
                foreach (Vector3 point in points)
                {
                    Vector3 local = inverse * (point - (center - forward * distance));
                    var screen = new Vector2(local.x / (local.z * tan * aspect), local.y / (local.z * tan)) * 0.5f + Vector2.one * 0.5f;
                    min = Vector2.Min(min, screen);
                    max = Vector2.Max(max, screen);
                }
                var size = new Vector2(view.safe.z - view.safe.x, view.safe.w - view.safe.y);
                var middle = new Vector2(view.safe.z + view.safe.x, view.safe.w + view.safe.y) * 0.5f;
                Vector2 shift = (min + max) * 0.5f - middle;
                center += (right * (shift.x * aspect) + up * shift.y) * (2f * distance * tan);
                distance *= Mathf.Max((max.x - min.x) / size.x, (max.y - min.y) / size.y);
            }

            basePosition = center - forward * distance;
            baseNear = Mathf.Max(1f, distance - 26f); // тіні рахуються лише для потрібного шматка простору
            baseFar = distance + 60f;
        }

        /// <summary>Точка поля під точкою екрана: промінь із камери перетинає площину поля.</summary>
        public Vector2 ScreenToField(Vector2 screen)
        {
            Ray ray = Camera.ScreenPointToRay(screen);
            float t = Mathf.Abs(ray.direction.z) > 0.0001f ? -ray.origin.z / ray.direction.z : 0f;
            return ray.origin + ray.direction * t;
        }

        /// <summary>Додати тряску: 0.3 — легка, 1 — сильна.</summary>
        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        private void LateUpdate()
        {
            if (trauma <= 0f && Mathf.Approximately(shot, shotWanted)) return;
            trauma = Mathf.Max(0f, trauma - shakeDecay * RealTime.Delta);
            shot = Mathf.MoveTowards(shot, shotWanted, shotSpeed * RealTime.Delta);
            Place();
        }

        private void Place()
        {
            float blend = Mathf.SmoothStep(0f, 1f, shot);
            Vector3 position = Vector3.Lerp(basePosition, shotPosition, blend);
            Quaternion rotation = Quaternion.Slerp(baseRotation, shotRotation, blend);
            Camera.fieldOfView = Mathf.Lerp(baseFov, shotFov, blend);
            Camera.nearClipPlane = blend > 0f ? 0.5f : baseNear;
            Camera.farClipPlane = blend >= 1f ? shotFar : Mathf.Max(baseFar, blend * shotFar);

            // Сонце йде за камерою: світло завжди падає згори ліворуч.
            Vector3 forward = rotation * Vector3.forward;
            if (look != null) look.SetHeading(Field.Yaw(forward));

            // Квадрат «травми» дає м'який кінець тряски.
            float strength = trauma * trauma, t = Time.unscaledTime * 24f;
            float x = Mathf.PerlinNoise(t, 0.5f) - 0.5f, y = Mathf.PerlinNoise(0.5f, t) - 0.5f, z = Mathf.PerlinNoise(t, t) - 0.5f;
            Vector3 offset = rotation * new Vector3(x, y, 0f) * (2f * strength * shakeOffset);
            transform.SetPositionAndRotation(position + offset, rotation * Quaternion.Euler(0f, 0f, z * 2f * strength * shakeAngle));
        }
    }
}
