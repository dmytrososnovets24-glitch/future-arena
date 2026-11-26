using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Програє кадрові анімації юніта залежно від стану:
    /// атакує → «attack» (один раз на кожен удар), отримав шкоду → короткий «hurt»,
    /// рухається → «walk», інакше → «idle». Також розвертає персонажа в бік руху або цілі.
    /// </summary>
    public class UnitSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;

        private const float HurtTime = 0.22f;

        private Unit unit;
        private UnitLook look;

        private SpriteClip current;
        private float clipTime;
        private float attackTimer;
        private float hurtTimer;
        private float lastHp;
        private Vector3 lastPosition;

        public bool HasLook => look != null;

        public void Init(Unit owner, UnitLook unitLook)
        {
            unit = owner;
            look = unitLook;
            if (look == null) return;

            lastPosition = transform.position;
            lastHp = unit.Health.Current;
            unit.Combat.Attacked += OnAttacked;
            unit.Health.Changed += OnHealthChanged;
            Play(look.idle);
            body.sprite = look.idle.FrameAt(0f, true);
        }

        private void OnDestroy()
        {
            if (unit == null || look == null) return;
            unit.Combat.Attacked -= OnAttacked;
            unit.Health.Changed -= OnHealthChanged;
        }

        private void OnAttacked(Unit _, Health target)
        {
            // Анімація удару підлаштовується під інтервал атаки, щоб не «запізнюватися».
            attackTimer = Mathf.Min(look.attack.Duration, unit.Data.attackInterval * 0.95f);
            Play(look.attack, restart: true);
            FaceTowards(target.Position.x - transform.position.x);
        }

        private void OnHealthChanged(Health health)
        {
            if (health.Current < lastHp && attackTimer <= 0f) hurtTimer = HurtTime;
            lastHp = health.Current;
        }

        private void LateUpdate()
        {
            if (look == null) return;

            float dt = Time.deltaTime;
            Vector3 position = transform.position;
            Vector3 delta = position - lastPosition;
            lastPosition = position;
            bool moving = dt > 0f && delta.magnitude / dt > 0.15f;

            if (unit.Health.IsAlive)
            {
                if (attackTimer > 0f) attackTimer -= dt;
                else if (hurtTimer > 0f) { hurtTimer -= dt; Play(look.hurt); }
                else Play(moving ? look.walk : look.idle);

                if (moving && attackTimer <= 0f) FaceTowards(delta.x);
            }
            else
            {
                Play(look.hurt); // загиблий — завмирає в позі «поранений», далі UnitAnimator його «валить»
            }

            clipTime += dt;
            bool loop = current != look.attack && current != look.hurt;
            float speed = current == look.attack && attackTimer > 0f && look.attack.Duration > 0f
                ? look.attack.Duration / Mathf.Max(0.05f, Mathf.Min(look.attack.Duration, unit.Data.attackInterval * 0.95f))
                : 1f;
            Sprite frame = current.FrameAt(clipTime * speed, loop);
            if (frame != null) body.sprite = frame;
        }

        private void Play(SpriteClip clip, bool restart = false)
        {
            if (clip == null || clip.IsEmpty) clip = look.idle;
            if (clip == current && !restart) return;
            current = clip;
            clipTime = 0f;
        }

        /// <summary>Розвернути персонажа: dx &gt; 0 — праворуч, dx &lt; 0 — ліворуч.</summary>
        private void FaceTowards(float dx)
        {
            if (Mathf.Abs(dx) < 0.01f) return;
            bool wantRight = dx > 0f;
            body.flipX = look.facesRight ? !wantRight : wantRight;
        }
    }
}
