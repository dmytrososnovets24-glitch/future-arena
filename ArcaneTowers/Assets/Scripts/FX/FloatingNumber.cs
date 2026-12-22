using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Число над головою: шкода (−95), велика шкода (помаранчеве, більше) або лікування (+75).
    /// Кілька влучань поспіль додаються до того самого числа — воно росте й щоразу підстрибує.
    /// </summary>
    public class FloatingNumber : MonoBehaviour
    {
        private const float Duration = 0.8f;
        private const float MergeTime = 1.1f; // довше одне число не збирає: гравець має бачити, що удари тривають
        private const float FullRise = 0.95f; // на скільки злітає вгору екрана
        private const string Signs = "+−0123456789";
        private static readonly Color OutlineColor = new Color(0.03f, 0.05f, 0.10f, 1f);
        private static readonly List<FloatingNumber> shown = new List<FloatingNumber>(); // усі, що зараз на екрані
        // Де шукати вільне місце: сітка 9 × 9 навколо цілі (крок — пів ширини числа й один рядок), від найближчих до дальших.
        private static readonly Vector2[] Places = Enumerable.Range(0, 81).Select(i => new Vector2((i % 9 - 4) * 0.5f, i / 9 - 4))
            .OrderBy(place => place.x * place.x + place.y * place.y * 1.5f).ToArray();

        [SerializeField] private TextMesh text;
        [SerializeField] private TextMesh[] outline;
        private Vector3 start;
        private float size;       // висота цифр
        private float rise;       // на скільки злетить: під верхньою панеллю — менше, бо там немає місця
        private float sum;
        private float age;        // від появи
        private float sinceHit;   // від останнього додавання

        /// <summary>
        /// Зразок, з якого копіюються всі числа. Його роблять на початку, поки зачинені двері: перше звертання до шрифту
        /// триває 70 мс, і посеред бою це був би помітний ривок.
        /// </summary>
        public static FloatingNumber CreateSample(Transform parent)
        {
            var go = new GameObject("FloatingNumber");
            go.transform.SetParent(parent, false);
            var number = go.AddComponent<FloatingNumber>();
            number.text = WorldText.Create(go.transform, "Text", Vector3.zero, 1f, Color.white, 650, true);
            number.outline = WorldText.AddOutline(number.text, OutlineColor, 0.06f);
            number.text.font.RequestCharactersInTexture(Signs, number.text.fontSize, number.text.fontStyle);
            go.SetActive(false);
            return number;
        }

        /// <summary>Нове число за цим зразком.</summary>
        public FloatingNumber Spawn(float delta, Vector3 position, Color color, float height)
        {
            FloatingNumber number = Instantiate(this);
            number.sum = delta;
            number.size = height;
            number.text.color = color;
            WorldText.SetText(number.text, number.outline, number.Value);
            number.start = position;
            number.FindFreePlace();
            number.Place();
            number.gameObject.SetActive(true);
            return number;
        }

        private void OnEnable() => shown.Add(this);
        private void OnDisable() => shown.Remove(this);

        private string Value => (sum > 0f ? "+" : "−") + Mathf.RoundToInt(Mathf.Abs(sum));
        private float Width => size * 0.72f * Mathf.Max(4, text.text.Length); // із запасом: «−75» може вирости до «−285»

        /// <summary>
        /// Орбітальний удар влучає одразу в кількох поруч, і числа з'явилися б одне на одному. Тому пробуємо місця
        /// від найближчого — над самою ціллю, збоку, рядком вище чи нижче — і стаємо в перше вільне.
        /// </summary>
        private void FindFreePlace()
        {
            Transform view = CameraRig.Instance.transform;
            Vector3 wanted = CameraRig.Instance.KeepBelowPanel(start);
            rise = Vector3.Dot(CameraRig.Instance.KeepBelowPanel(wanted + view.up * FullRise) - wanted, view.up);
            foreach (Vector2 place in Places)
            {
                start = wanted + view.right * (place.x * Width) + view.up * (place.y * size * 1.1f);
                if (!shown.Exists(Meets)) return;
            }
            start = wanted; // усе зайнято
        }

        /// <summary>Чи зустрінеться це число з іншим, поки обидва злітають.</summary>
        private bool Meets(FloatingNumber other)
        {
            Vector2 now = OnScreen(At(0f)) - OnScreen(other.transform.position), then = OnScreen(At(1f)) - OnScreen(other.At(1f));
            float tall = (size + other.size) * 0.5f;
            bool above = now.y >= tall && then.y >= tall, below = now.y <= -tall && then.y <= -tall;
            return !above && !below && Mathf.Abs(now.x) < (Width + other.Width) * 0.5f;
        }

        /// <summary>Де число буде, пролетівши частку шляху part: вгору екрана, але не під верхню панель.</summary>
        private Vector3 At(float part) => CameraRig.Instance.KeepBelowPanel(start + CameraRig.Instance.transform.up * (rise * part));

        /// <summary>Де точку видно на екрані — у світових одиницях на тій самій відстані від камери, що й це число.</summary>
        private Vector2 OnScreen(Vector3 point)
        {
            Transform view = CameraRig.Instance.transform;
            Vector3 local = view.InverseTransformPoint(point);
            return local * (view.InverseTransformPoint(start).z / local.z);
        }

        /// <summary>Додати ще одне влучання. false — число вже старе або іншого знака, потрібне нове.</summary>
        public bool TryAdd(float delta)
        {
            if (age > MergeTime || sum > 0f != delta > 0f) return false;
            sum += delta;
            sinceHit = 0f;
            WorldText.SetText(text, outline, Value);
            return true;
        }

        private void LateUpdate()
        {
            // Справжній час: число згасає й тоді, коли гра на паузі або матч уже скінчився.
            age += RealTime.Delta;
            sinceHit += RealTime.Delta;
            float t = sinceHit / Duration;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            Place();
            WorldText.SetAlpha(text, outline, t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f); // згасає в останній третині
        }

        /// <summary>Число завжди лицем до камери й злітає вгору екрана: швидко, потім повільніше.</summary>
        private void Place()
        {
            float t = Mathf.Clamp01(age / Duration), eased = 1f - (1f - t) * (1f - t);
            transform.SetPositionAndRotation(At(eased), CameraRig.Instance.transform.rotation);
            // «Вистрибує»: з'являється більшим і швидко стискається; від кожного додавання — менший поштовх.
            float pop = age > sinceHit ? 1.35f : 1.7f;
            transform.localScale = Vector3.one * (size * Mathf.Lerp(pop, 1f, sinceHit / (Duration * 0.18f)));
        }
    }
}
