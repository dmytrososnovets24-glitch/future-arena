using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Що відомо анімації про юніта в цьому кадрі: куди рухається і в кого цілиться.</summary>
    public struct ViewInput
    {
        public Vector2 Velocity;
        public bool HasTarget;
        public Vector3 Target;
    }

    /// <summary>
    /// 3D-вигляд юніта. Правила гри (здоров'я, рух, бій) живуть у Unit і про модель нічого не знають; вигляд лише
    /// дивиться, що відбувається, і рухає кістки моделі.
    /// Тут спільне для всіх: десантування з неба, плавний поворот, спалах і поштовх від влучання, загибель.
    /// Рухи конкретного юніта — у класі-нащадку, метод Animate.
    /// </summary>
    public abstract class UnitView : MonoBehaviour
    {
        [Tooltip("Висота моделі: над нею висить смужка HP і пролітають дрони")]
        [SerializeField] private float height = 2.5f;
        [Tooltip("Швидкість повороту, градусів за секунду")]
        [SerializeField] protected float turnSpeed = 420f;

        private const float DropTime = 0.34f;    // падіння з неба
        private const float DropHeight = 11f;
        private const float FlashTime = 0.16f;
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private float flash;
        private float flashPower;    // яскравість цього спалаху
        private float rested = 1f;   // 1 — давно не влучали; під градом куль спалахи слабшають, щоб колір команди читався
        private float yaw;
        private float yawVelocity;

        protected Team Team { get; private set; }
        protected Color TeamColor { get; private set; }
        protected float Scale { get; private set; } = 1f;
        protected Vector2 Velocity { get; private set; }
        protected bool HasTarget { get; private set; }
        protected Vector3 Target { get; private set; }
        protected Vector2 Ground { get; private set; }        // точка поля під юнітом
        protected float Airborne { get; private set; }        // висота над полем під час десантування
        protected float Age { get; private set; }
        protected bool Landed { get; private set; }
        protected float TurnRate { get; private set; }        // градусів за секунду — для нахилу в повороті
        protected bool Dead { get; private set; }
        protected float DeadTime { get; private set; }
        protected Spring3 Shove;                              // поштовх від влучання (зсув тіла у світі)

        public float Yaw => yaw;
        public Vector2 Position => Ground;
        public float Height => height * Scale + Lift;

        /// <summary>Висота тулуба: сюди цілять вороги.</summary>
        public virtual float AimHeight => Height * 0.55f;

        /// <summary>Звідки вилітає снаряд.</summary>
        public virtual Vector3 ShotOrigin => Field.Point(Ground, Height * 0.55f);

        /// <summary>Наскільки модель зараз вище, ніж зазвичай (дрон перелітає перешкоди).</summary>
        protected virtual float Lift => 0f;

        /// <summary>Чи дивитися на ціль, а не в бік руху.</summary>
        protected virtual bool FacesTarget => HasTarget && Velocity.sqrMagnitude < 0.05f;

        /// <summary>drop — десантувати з неба; інакше модель одразу стоїть на місці (меню, портрети, привид під курсором).</summary>
        public void Init(Team team, Vector2 position, float scale, bool drop = true)
        {
            Team = team;
            TeamColor = TeamColors.Get(team);
            Scale = scale;
            Ground = position;
            transform.localScale = Vector3.one * scale;
            yaw = team == Team.Player ? 0f : 180f;
            renderers = GetComponentsInChildren<MeshRenderer>();
            block = new MaterialPropertyBlock();
            Airborne = DropHeight;
            Place();
            Setup();
            if (drop) Fx.DropIn(position, TeamColor, scale);
            else SkipDrop();
        }

        private void SkipDrop()
        {
            Age = DropTime + 5f;
            Airborne = 0f;
            Landed = true;
            Place();
            OnLanded(false);
        }

        public void SetYaw(float value)
        {
            yaw = value;
            Place();
        }

        /// <summary>Один кадр анімації. У бою викликає Unit, у меню й студії — їхні скрипти.</summary>
        public void Tick(Vector2 position, ViewInput input, float dt)
        {
            Ground = position;
            Velocity = input.Velocity;
            HasTarget = input.HasTarget;
            if (input.HasTarget) Target = input.Target;
            Age += dt;

            if (!Landed)
            {
                float t = Mathf.Clamp01(Age / DropTime);
                Airborne = DropHeight * (1f - t * t); // вільне падіння: щодалі швидше
                if (t >= 1f)
                {
                    Landed = true;
                    Airborne = 0f;
                    OnLanded(true);
                }
            }

            Turn(dt);
            Shove.Step(Vector3.zero, 3.2f, 0.55f, dt);
            Place();
            Animate(dt);
            UpdateFlash(dt);
        }

        private void Turn(float dt)
        {
            float wanted = yaw;
            if (FacesTarget)
            {
                Vector2 to = (Vector2)Target - Ground;
                if (to.sqrMagnitude > 0.04f) wanted = Field.Yaw(to);
            }
            else if (Velocity.sqrMagnitude > 0.02f)
            {
                wanted = Field.Yaw(Velocity);
            }
            float before = yaw;
            yaw = Mathf.SmoothDampAngle(yaw, wanted, ref yawVelocity, 0.10f, turnSpeed, dt);
            TurnRate = dt > 0f ? Mathf.DeltaAngle(before, yaw) / dt : 0f;
        }

        private void Place()
        {
            transform.SetPositionAndRotation(Field.Point(Ground, Airborne + Lift) + Shove.Value, Field.Facing(Field.Direction(yaw)));
        }

        /// <summary>Влучання: спалах і поштовх у бік від нападника. strength 0..1 — частка втраченого здоров'я.</summary>
        public void Hit(Vector2 from, float strength)
        {
            flash = 1f;
            float bright = Mathf.Lerp(0.3f, 0.85f, strength * 8f); // Мех від дрібного влучання майже не блимає
            flashPower = Mathf.Lerp(0.16f, bright, rested);
            rested = 0f;
            Vector2 away = (Ground - from).sqrMagnitude > 0.001f ? (Ground - from).normalized : -Field.Direction(yaw);
            float power = Mathf.Lerp(0.5f, 2.6f, Mathf.Clamp01(strength * 3f)) * Lightness;
            Shove.Kick(new Vector3(away.x, away.y, 0f) * power);
            OnHit(away, power);
        }

        /// <summary>Наскільки легко юніта відштовхнути: 1 — піхота, 0.3 — важкий Мех.</summary>
        protected virtual float Lightness => 1f;

        public void Die(Vector2 from)
        {
            Dead = true;
            Vector2 away = (Ground - from).sqrMagnitude > 0.001f ? (Ground - from).normalized : -Field.Direction(yaw);
            OnDie(away);
        }

        private void Update()
        {
            if (!Dead) return;
            DeadTime += Time.deltaTime;
            AnimateDeath(Time.deltaTime);
            UpdateFlash(Time.deltaTime);
        }

        private void UpdateFlash(float dt)
        {
            rested = Mathf.Min(1f, rested + dt / 0.7f);
            if (flash <= 0f) return;
            flash = Mathf.Max(0f, flash - dt / FlashTime);
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                if (flash <= 0f)
                {
                    r.SetPropertyBlock(null); // без блока властивостей рендер швидший
                    continue;
                }
                block.SetFloat(FlashAmountId, flash * flash * flashPower);
                block.SetColor(FlashColorId, Color.white * 1.3f);
                r.SetPropertyBlock(block);
            }
        }

        // ---------- Для нащадків ----------

        /// <summary>Знайти кістки, запам'ятати стійку.</summary>
        protected abstract void Setup();

        /// <summary>Поза на цей кадр.</summary>
        protected abstract void Animate(float dt);

        /// <summary>Торкнувся землі. hard — справжнє приземлення (з ефектами), а не миттєва поява.</summary>
        protected virtual void OnLanded(bool hard) { }

        /// <summary>Почав атаку: удар чи постріл станеться через windup секунд — час на замах.</summary>
        public virtual void BeginAttack(Vector3 target, float windup) { }

        /// <summary>Мить удару чи пострілу.</summary>
        public virtual void Strike(Vector3 target) { }

        protected virtual void OnHit(Vector2 away, float power) { }
        protected virtual void OnDie(Vector2 away) { }
        protected virtual void AnimateDeath(float dt) { }

        /// <summary>Кістка моделі за назвою.</summary>
        protected Transform Bone(string boneName)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == boneName) return t;
            Debug.LogError($"У моделі {name} немає кістки {boneName}");
            return transform;
        }

        /// <summary>Модель розлітається уламками.</summary>
        protected void Shatter(Vector3 center, Vector2 push, float force, float life = 2.4f) =>
            Debris.Shatter(renderers, center, push, force, life);
    }
}
