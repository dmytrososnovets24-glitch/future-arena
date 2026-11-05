using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Смужка HP над юнітом або баштою (два спрайти: фон і заповнення).
    /// У юнітів показується лише після першої шкоди, у башт — завжди.
    /// </summary>
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private SpriteRenderer fill;
        [SerializeField] private float width = 1f;
        [SerializeField] private bool alwaysVisible;
        [Tooltip("Необов'язково: число HP (для башт)")]
        [SerializeField] private TextMesh label;

        private float fillHeight;

        private void Awake()
        {
            fillHeight = fill.transform.localScale.y;
        }

        private void Start()
        {
            health.Changed += OnHealthChanged;
            fill.color = TeamColors.Get(health.Team);
            Refresh();
        }

        private void OnDestroy()
        {
            if (health != null) health.Changed -= OnHealthChanged;
        }

        private void OnHealthChanged(Health _) => Refresh();

        private void Refresh()
        {
            float fraction = health.Max > 0f ? health.Current / health.Max : 0f;

            // Заповнення стискається до лівого краю.
            fill.transform.localScale = new Vector3(width * fraction, fillHeight, 1f);
            fill.transform.localPosition = new Vector3(-width * (1f - fraction) * 0.5f, 0f, 0f);

            bool visible = fraction > 0f && (alwaysVisible || fraction < 1f);
            fill.enabled = visible;
            background.enabled = visible;

            if (label != null)
            {
                label.text = Mathf.CeilToInt(health.Current).ToString();
                label.gameObject.SetActive(visible);
            }
        }
    }
}
