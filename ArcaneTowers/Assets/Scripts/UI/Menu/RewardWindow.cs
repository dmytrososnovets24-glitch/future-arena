using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>Відкриття скрині: вона трясеться, спалахує, і одна за одною з'являються нагороди.</summary>
    public class RewardWindow : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image chest;
        [SerializeField] private Graphic flash;
        [SerializeField] private RectTransform rays;
        [SerializeField] private Text title;
        [Tooltip("Плашки нагород: комірки, досвід, кристали")]
        [SerializeField] private RectTransform[] rewards;
        [SerializeField] private Text[] amounts;
        [SerializeField] private Button closeButton;

        private const float ShakeTime = 0.75f;
        private float time = -1f;
        private int heard; // скільки нагород уже «вистрибнуло» зі звуком
        private Sprite opened;

        private void Start()
        {
            closeButton.onClick.AddListener(Hide);
            Hide();
        }

        public void Show(Sprite closedChest, Sprite openedChest, string chestName, int credits, int xp, int crystals)
        {
            time = 0f;
            heard = 0;
            AudioManager.Play(SoundId.ChestShake);
            opened = openedChest;
            SetChest(closedChest);
            title.text = chestName;
            amounts[0].text = "+" + credits;
            amounts[1].text = "+" + xp;
            amounts[2].text = "+" + crystals;
            rewards[2].gameObject.SetActive(crystals > 0);
            group.gameObject.SetActive(true);
            Pose();
        }

        /// <summary>Відкрита скриня вища за закриту (кришка), а ширина й дно на картинках однакові.</summary>
        private void SetChest(Sprite sprite)
        {
            if (chest.sprite == sprite) return;
            chest.sprite = sprite;
            float width = chest.rectTransform.sizeDelta.x;
            chest.rectTransform.sizeDelta = new Vector2(width, width * sprite.rect.height / sprite.rect.width);
        }

        private void Hide()
        {
            time = -1f;
            group.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (time < 0f) return;
            time += RealTime.Delta;
            Pose();
        }

        private void Pose()
        {
            group.alpha = Mathf.Clamp01(time * 6f);
            float after = time - ShakeTime;
            if (after < 0f)
            {
                // Трясеться дедалі сильніше й роздувається.
                float k = time / ShakeTime;
                chest.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 55f) * 9f * k);
                chest.transform.localScale = Vector3.one * (0.9f + 0.18f * k * k);
            }
            else
            {
                if (chest.sprite != opened) AudioManager.Play(SoundId.ChestOpen);
                SetChest(opened);
                float settle = Mathf.Exp(-after * 7f);
                chest.transform.localRotation = Quaternion.identity;
                chest.transform.localScale = Vector3.one * (1f + 0.35f * settle * Mathf.Cos(after * 16f));
            }

            Color c = flash.color;
            flash.color = new Color(c.r, c.g, c.b, after < 0f ? 0f : Mathf.Exp(-after * 5f) * 0.9f);
            rays.localRotation = Quaternion.Euler(0f, 0f, time * 18f);
            rays.localScale = Vector3.one * Mathf.Clamp01(after * 4f);

            for (int i = 0; i < rewards.Length; i++)
            {
                float t = Mathf.Clamp01((after - 0.12f - i * 0.16f) / 0.25f);
                float pop = 1f - Mathf.Pow(1f - t, 3f) + Mathf.Sin(t * Mathf.PI) * 0.18f; // «вистрибує»
                rewards[i].localScale = Vector3.one * pop;
                if (t <= 0f || i < heard || !rewards[i].gameObject.activeSelf) continue;
                heard = i + 1;
                AudioManager.Play(SoundId.Claim, 0.6f, 1f + 0.12f * i); // кожна наступна — вище
            }
        }
    }
}
