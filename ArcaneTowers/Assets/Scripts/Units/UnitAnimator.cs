using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Процедурна анімація юніта без окремих кадрів: поява, хода (погойдування), ривок при атаці,
    /// білий спалах при отриманні шкоди, падіння при смерті. Повітряні юніти «висять» над тінню.
    /// Працює з будь-яким спрайтом, тому не залежить від графічного пакета.
    /// </summary>
    public class UnitAnimator : MonoBehaviour
    {
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer shadow;

        private const float SpawnTime = 0.3f;
        private const float LungeTime = 0.18f;
        private const float FlashTime = 0.12f;
        private const float DeathTime = 0.4f;

        private Unit unit;
        private Color baseColor;
        private Color shadowColor;
        private float baseScale;
        private bool isAir;
        private bool hasFrameAnimation;
        private float phaseOffset;

        private Vector3 lastPosition;
        private float walkPhase;
        private float spawnTimer;
        private float lungeTimer;
        private Vector2 lungeDirection;
        private float flashTimer;
        private float lastHp;

        private bool dying;
        private float deathTimer;
        private Action onDeathFinished;

        public void Init(Unit owner)
        {
            unit = owner;
            baseColor = body.color;
            shadowColor = shadow != null ? shadow.color : Color.clear;
            baseScale = unit.Data.visualScale;
            isAir = unit.Data.layer == UnitLayer.Air;
            phaseOffset = UnityEngine.Random.value * 10f;
            // Якщо в юніта є кадрові анімації — вони самі показують ходу й удари.
            hasFrameAnimation = unit.SpriteAnimator != null && unit.SpriteAnimator.HasLook;

            lastPosition = transform.position;
            spawnTimer = SpawnTime;
            lastHp = unit.Health.Current;

            unit.Combat.Attacked += OnAttacked;
            unit.Health.Changed += OnHealthChanged;

            if (shadow != null)
                shadow.transform.localScale = new Vector3(0.9f, 0.4f, 1f) * baseScale * (isAir ? 0.7f : 1f);

            Apply();
        }

        /// <summary>Анімація смерті; після її завершення викликається onFinished.</summary>
        public void PlayDeath(Action onFinished)
        {
            dying = true;
            deathTimer = 0f;
            onDeathFinished = onFinished;
        }

        private void OnDestroy()
        {
            if (unit == null) return;
            unit.Combat.Attacked -= OnAttacked;
            unit.Health.Changed -= OnHealthChanged;
        }

        private void OnAttacked(Unit _, Health target)
        {
            if (hasFrameAnimation) return; // удар показують кадри анімації
            lungeTimer = LungeTime;
            Vector2 delta = target.Position - (Vector2)transform.position;
            lungeDirection = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.up;
        }

        private void OnHealthChanged(Health health)
        {
            if (health.Current < lastHp) flashTimer = FlashTime;
            lastHp = health.Current;
        }

        private void LateUpdate()
        {
            if (unit == null) return;
            Apply();
        }

        private void Apply()
        {
            float dt = Time.deltaTime;

            // Чи рухається юніт (за зміною позиції).
            Vector3 position = transform.position;
            float speed = dt > 0f ? (position - lastPosition).magnitude / dt : 0f;
            lastPosition = position;
            bool moving = speed > 0.1f && !dying;

            // Хода: підстрибування й похитування.
            float lift;
            float tilt = 0f;
            if (isAir)
            {
                lift = Unit.HoverHeight + Mathf.Sin((Time.time + phaseOffset) * 4f) * 0.08f;
            }
            else if (hasFrameAnimation)
            {
                lift = 0f; // ходу показують кадри анімації
            }
            else
            {
                if (moving) walkPhase += dt * 11f;
                lift = moving ? Mathf.Abs(Mathf.Sin(walkPhase)) * 0.12f : 0f;
                tilt = moving ? Mathf.Sin(walkPhase) * 7f : 0f;
            }

            // Ривок у бік цілі під час атаки + легке сплющування.
            Vector2 lunge = Vector2.zero;
            float squash = 0f;
            if (lungeTimer > 0f)
            {
                lungeTimer -= dt;
                float k = Mathf.Sin((1f - Mathf.Clamp01(lungeTimer / LungeTime)) * Mathf.PI);
                lunge = lungeDirection * 0.25f * k;
                squash = 0.15f * k;
            }

            // Поява: «вистрибує» з нуля з легким перескоком.
            float scale = baseScale;
            if (spawnTimer > 0f)
            {
                spawnTimer -= dt;
                scale *= EaseOutBack(1f - Mathf.Clamp01(spawnTimer / SpawnTime));
            }

            // Смерть: зменшується, падає набік і зникає.
            float alpha = 1f;
            if (dying)
            {
                deathTimer += dt;
                float t = Mathf.Clamp01(deathTimer / DeathTime);
                scale *= 1f - t * 0.7f;
                alpha = 1f - t;
                tilt = t * 80f;
                if (t >= 1f)
                {
                    Action finished = onDeathFinished;
                    onDeathFinished = null;
                    finished?.Invoke();
                    return;
                }
            }

            bodyPivot.localPosition = new Vector3(lunge.x, lift + lunge.y, 0f);
            bodyPivot.localRotation = Quaternion.Euler(0f, 0f, tilt);
            bodyPivot.localScale = new Vector3(scale * (1f + squash), scale * (1f - squash * 0.6f), 1f);

            // Спалах при отриманні шкоди.
            Color color = baseColor;
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                color = Color.Lerp(baseColor, Color.white, 0.75f);
            }
            body.color = new Color(color.r, color.g, color.b, baseColor.a * alpha);

            if (shadow != null)
                shadow.color = new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowColor.a * alpha);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
