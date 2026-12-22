using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Мех-01. Головне в анімації — вага: ступні закріплені на підлозі, таз переноситься над опорну ногу й осідає
    /// після кожного кроку, корпус і гармати трохи запізнюються за ногами. Корпус повертається до цілі окремо від
    /// ніг. Залп: присів і навівся (замах) → ліва й права гармати по черзі → стволи від'їжджають, корпус відкидає.
    /// </summary>
    public class MechView : UnitView
    {
        [Header("Розміри ніг (з моделі)")]
        [SerializeField] private float thighLength = 0.74f;
        [SerializeField] private float shinLength = 0.76f;
        [SerializeField] private float ankleHeight = 0.2f;

        private const float SecondShot = 0.13f; // пауза між лівою і правою гарматою

        private Transform hips, torso;
        private readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        private readonly Transform[] arm = new Transform[2], barrels = new Transform[2], pod = new Transform[2];
        private readonly Transform[] podMuzzle = new Transform[2];
        private readonly Transform[,] muzzle = new Transform[2, 2];
        private Vector3 hipsBase, torsoBase;
        private readonly Vector3[] barrelsBase = new Vector3[2];

        private Gait gait;
        private Spring crouch, sway, lean, torsoYaw, torsoPitch, torsoRoll, pushBack;
        private readonly Spring[] armPitch = new Spring[2], podKick = new Spring[2];
        private readonly float[] recoil = new float[2];
        private float charge;       // 0..1 — замах перед залпом
        private float windupLeft, windup;
        private float secondShotIn = -1f;
        private Vector3 shotTarget;
        private float idleSeed;
        private float lastYaw;
        private float exhaustTimer;

        // Загибель
        private float nextBlast;
        private bool exploded;
        private Vector2 deathPush;

        protected override float Lightness => 0.35f;
        protected override bool FacesTarget => HasTarget && Velocity.sqrMagnitude < 0.05f;
        public override Vector3 ShotOrigin => muzzle[0, 0].position;

        protected override void Setup()
        {
            hips = Bone("Hips");
            torso = Bone("Torso");
            string[] side = { "L", "R" };
            for (int i = 0; i < 2; i++)
            {
                thigh[i] = Bone("Thigh" + side[i]);
                shin[i] = Bone("Shin" + side[i]);
                foot[i] = Bone("Foot" + side[i]);
                arm[i] = Bone("Arm" + side[i]);
                barrels[i] = Bone("Barrels" + side[i]);
                pod[i] = Bone("Pod" + side[i]);
                podMuzzle[i] = Bone("PodMuzzle" + side[i]);
                muzzle[i, 0] = Bone("Muzzle" + side[i] + "1");
                muzzle[i, 1] = Bone("Muzzle" + side[i] + "2");
                barrelsBase[i] = barrels[i].localPosition;
            }
            hipsBase = hips.localPosition;
            torsoBase = torso.localPosition;

            float width = Mathf.Abs(thigh[0].localPosition.x) + 0.12f;
            gait = new Gait((new Vector3(-width, 0f, 0.05f), 0f), (new Vector3(width, 0f, 0.05f), 0.5f))
            {
                Stride = 1.7f, Duty = 0.62f, SettleTime = 0.32f
            };
            gait.Landed += OnFootLanded;
            gait.Reset(transform);
            idleSeed = Random.value * 20f;
            lastYaw = Yaw;
        }

        private void OnFootLanded(int index)
        {
            crouch.Kick(-1.5f);                                    // таз осідає
            torsoPitch.Kick(70f);                                  // корпус киває вперед
            foreach (int i in new[] { 0, 1 }) armPitch[i].Kick(i == index ? 95f : 50f); // гармати хитаються за інерцією
            Fx.Stomp(gait.Legs[index].Position, 0.7f * Scale);
        }

        protected override void OnLanded(bool hard)
        {
            gait.Reset(transform);
            if (!hard) return;
            crouch.Kick(-9.5f);
            torsoPitch.Kick(430f);
            armPitch[0].Kick(620f);
            armPitch[1].Kick(620f);
            Fx.Landing(Ground, TeamColor, 1.5f * Scale);
        }

        // ---------- Залп ----------

        public override void BeginAttack(Vector3 target, float windupTime)
        {
            shotTarget = target;
            windup = windupLeft = Mathf.Max(0.05f, windupTime);
        }

        public override void Strike(Vector3 target)
        {
            shotTarget = target;
            windupLeft = 0f;
            Fire(0);
            secondShotIn = SecondShot;
        }

        private void Fire(int side)
        {
            recoil[side] = 1f;
            AudioManager.PlayAt(SoundId.Railgun, transform.position);
            float sign = side == 0 ? 1f : -1f;
            armPitch[side].Kick(-880f);
            torsoPitch.Kick(-430f);
            torsoYaw.Kick(-300f * sign);
            pushBack.Kick(-3.9f);
            crouch.Kick(-1.6f);
            for (int b = 0; b < 2; b++)
            {
                Vector3 from = muzzle[side, b].position;
                Vector3 hit = shotTarget + (Vector3)(Random.insideUnitCircle * 0.25f) + Field.Up * Random.Range(-0.25f, 0.35f);
                Fx.Muzzle(from, (hit - from).normalized, TeamColor, 0.9f * Scale);
                Fx.Bolt(from, hit, TeamColor, 0.16f * Scale);
                Fx.Impact(hit, (from - hit).normalized, TeamColor, 0.8f);
            }
            // Плечова гармата того самого боку додає товстий промінь.
            podKick[side].Kick(-520f);
            Vector3 top = podMuzzle[side].position, center = shotTarget + Field.Up * 0.3f;
            Fx.Glow(top, TeamColor, 1.1f * Scale, 0.12f);
            Fx.Bolt(top, center, TeamColor, 0.24f * Scale, 0.18f);
            Fx.Shake(0.16f);
        }

        protected override void OnHit(Vector2 away, float power)
        {
            Vector3 local = transform.InverseTransformDirection(new Vector3(away.x, away.y, 0f));
            torsoPitch.Kick(local.z * 60f);
            torsoRoll.Kick(-local.x * 60f);
        }

        // ---------- Кадр ----------

        protected override void Animate(float dt)
        {
            float time = Age + idleSeed;
            var velocity = new Vector3(Velocity.x, Velocity.y, 0f);

            if (!Landed)
            {
                AnimateFall();
                return;
            }

            gait.Step(transform, velocity, dt);

            if (secondShotIn >= 0f)
            {
                secondShotIn -= dt;
                if (secondShotIn < 0f) Fire(1);
            }
            windupLeft = Mathf.Max(0f, windupLeft - dt);
            bool charging = windupLeft > 0f;
            charge = Mathf.MoveTowards(charge, charging ? 1f : 0f, dt * (charging ? 1f / windup : 6f));

            // --- Таз: над опорною ногою, нижче при широкому кроці, осідає від кроків і залпів ---
            Gait.Leg l = gait.Legs[0], r = gait.Legs[1];
            sway.Step(((l.Swinging ? 1f : 0f) - (r.Swinging ? 1f : 0f)) * gait.Moving, 1.5f, 0.85f, dt);
            crouch.Step(0f, 2.3f, 0.42f, dt);
            pushBack.Step(0f, 2.1f, 0.6f, dt);
            float forward = Vector3.Dot(velocity, transform.forward) / Scale;
            lean.Step(forward * 4.5f, 1.8f, 0.6f, dt);
            float spread = (l.Position - r.Position).magnitude / Scale - 0.9f;
            float breathe = Mathf.Sin(time * 1.7f) * 0.012f * (1f - gait.Moving);
            float drop = Mathf.Max(0f, spread) * 0.16f + charge * 0.22f;

            hips.localPosition = hipsBase + new Vector3(sway.Value * 0.10f, crouch.Value - drop + breathe, pushBack.Value);
            float hipsYaw = Mathf.Clamp(transform.InverseTransformVector(r.Position - l.Position).z * 9f, -9f, 9f);
            hips.localRotation = Quaternion.Euler(lean.Value * 0.6f, -hipsYaw, sway.Value * -3.6f);

            // --- Корпус: повертається до цілі, запізнюється за ногами, киває від кроків ---
            float turned = Mathf.DeltaAngle(lastYaw, Yaw);
            lastYaw = Yaw;
            float wantedYaw = Mathf.Sin(time * 0.55f) * 9f * (1f - gait.Moving); // у спокої оглядається
            if (HasTarget)
            {
                Vector3 to = transform.InverseTransformPoint(Target);
                wantedYaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -95f, 95f);
            }
            torsoYaw.Value -= turned; // ноги повернулися, а корпус ще ні
            torsoYaw.Step(wantedYaw, 1.9f, 0.62f, dt);
            torsoPitch.Step(charge * 9f + lean.Value * 0.5f, 2.4f, 0.38f, dt);
            torsoRoll.Step(sway.Value * 2.4f, 1.9f, 0.45f, dt);
            torso.localPosition = torsoBase;
            torso.localRotation = Quaternion.Euler(torsoPitch.Value, torsoYaw.Value + hipsYaw, torsoRoll.Value);

            // --- Гармати: наводяться по висоті, гойдаються, стволи від'їжджають від пострілу ---
            for (int i = 0; i < 2; i++)
            {
                float aim = 7f + Mathf.Sin(time * 1.1f + i * 2f) * 1.6f; // у спокої трохи опущені
                if (HasTarget)
                {
                    Vector3 to = torso.InverseTransformPoint(Target) - arm[i].localPosition;
                    aim = Mathf.Clamp(-Mathf.Atan2(to.y + 0.4f, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -35f, 40f);
                }
                armPitch[i].Step(aim, 2.6f, 0.4f, dt);
                arm[i].localRotation = Quaternion.Euler(armPitch[i].Value, 0f, 0f);
                recoil[i] = Mathf.MoveTowards(recoil[i], 0f, dt * 2.6f);
                float kick = recoil[i] * recoil[i];
                barrels[i].localPosition = barrelsBase[i] + Vector3.back * (kick * 0.44f + charge * 0.16f);
                if (charging) Fx.Glow(muzzle[i, 0].position, TeamColor * 0.5f, 0.75f * charge * Scale, 0.05f);
                podKick[i].Step(0f, 3.4f, 0.45f, dt);
                float podAim = HasTarget ? Mathf.Clamp(armPitch[i].Value * 0.6f + 6f, -12f, 24f) : 0f; // ціль нижче — гармата нахиляється
                pod[i].localRotation = Quaternion.Euler(podAim - 6f * charge + podKick[i].Value + Mathf.Sin(time * 0.9f + i) * 1.2f, 0f, 0f);
                if (charging) Fx.Glow(podMuzzle[i].position, TeamColor * 0.5f, 0.6f * charge * Scale, 0.05f);
            }

            for (int i = 0; i < 2; i++) SolveLeg(i, gait.Legs[i]);

            // Вихлоп: частіше, коли йде.
            exhaustTimer -= dt;
            if (exhaustTimer <= 0f)
            {
                exhaustTimer = Mathf.Lerp(0.9f, 0.28f, gait.Moving);
                Fx.Trail(torso.TransformPoint(new Vector3(0.21f, 1.05f, -0.72f)), 0.16f * Scale);
                Fx.Trail(torso.TransformPoint(new Vector3(-0.21f, 1.05f, -0.72f)), 0.16f * Scale);
            }
        }

        private void SolveLeg(int i, Gait.Leg leg)
        {
            const float stepHeight = 0.34f;
            float lift = leg.Lift * stepHeight * Scale;
            // Носок опускається, коли нога відривається, і піднімається перед дотиком.
            float pitch = leg.Swinging ? Mathf.Sin(leg.Progress * Mathf.PI * 2f) * 20f : 0f;
            Quaternion flat = transform.rotation * Quaternion.Euler(pitch, 0f, 0f);
            Vector3 ankle = leg.Position + Field.Up * (lift + ankleHeight * Scale);
            Vector3 bend = transform.forward + transform.right * (i == 0 ? -0.16f : 0.16f);
            Limb.Solve(thigh[i], shin[i], thighLength, shinLength, ankle, bend);
            foot[i].rotation = flat;
        }

        /// <summary>Десантування: ноги підібгані й тягнуться до землі, гармати вгору.</summary>
        private void AnimateFall()
        {
            gait.Reset(transform);
            hips.localPosition = hipsBase + Vector3.up * 0.05f;
            hips.localRotation = Quaternion.Euler(8f, 0f, 0f);
            torso.localRotation = Quaternion.Euler(10f, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                arm[i].localRotation = Quaternion.Euler(-38f, 0f, 0f);
                armPitch[i].Value = -38f;
                Vector3 ankle = transform.TransformPoint(new Vector3(i == 0 ? -0.5f : 0.5f, 0.28f, i == 0 ? 0.16f : -0.08f));
                Limb.Solve(thigh[i], shin[i], thighLength, shinLength, ankle, transform.forward);
                foot[i].rotation = transform.rotation * Quaternion.Euler(16f, 0f, 0f);
            }
        }

        // ---------- Загибель: коліна підгинаються, вибухи по корпусу, потім розлітається ----------

        protected override void OnDie(Vector2 away)
        {
            deathPush = away;
            nextBlast = 0f;
            Vector3 local = transform.InverseTransformDirection(new Vector3(away.x, away.y, 0f));
            torsoPitch.Kick(local.z * 160f);
            torsoRoll.Kick(-local.x * 160f);
        }

        protected override void AnimateDeath(float dt)
        {
            const float collapse = 0.75f;
            if (exploded)
            {
                if (DeadTime > 4.5f) Remove();
                return;
            }

            float t = Mathf.Clamp01(DeadTime / collapse);
            float buckle = t * t;
            crouch.Step(0f, 2.3f, 0.42f, dt);
            torsoPitch.Step(26f * buckle, 1.8f, 0.4f, dt);
            torsoRoll.Step(Mathf.Sin(DeadTime * 21f) * 5f * (1f - t) + 14f * buckle, 2.4f, 0.4f, dt);
            hips.localPosition = hipsBase + new Vector3(Mathf.Sin(DeadTime * 34f) * 0.02f, crouch.Value - buckle * 0.62f, 0f);
            hips.localRotation = Quaternion.Euler(10f * buckle, 0f, 9f * buckle);
            torso.localRotation = Quaternion.Euler(torsoPitch.Value, torsoYaw.Value, torsoRoll.Value);
            for (int i = 0; i < 2; i++)
            {
                armPitch[i].Step(48f * buckle, 1.6f, 0.4f, dt);
                arm[i].localRotation = Quaternion.Euler(armPitch[i].Value, 0f, 0f);
                SolveLeg(i, gait.Legs[i]);
            }

            nextBlast -= dt;
            if (nextBlast <= 0f && t < 0.9f)
            {
                nextBlast = 0.16f;
                Vector3 point = torso.TransformPoint(Random.insideUnitSphere * 0.55f + Vector3.up * 0.45f);
                Fx.Explosion(point, 0.55f * Scale, 0.06f);
                Fx.Sparks(point, Field.Up, new Color(1f, 0.75f, 0.35f), 6);
                torsoRoll.Kick(Random.Range(-90f, 90f));
            }

            if (t < 1f) return;
            exploded = true;
            Vector3 center = Field.Point(Ground, Height * 0.35f);
            Fx.Explosion(center, 2.1f * Scale, 0.55f);
            Shatter(center, deathPush, 6.2f, 2.8f);
        }

        private void Remove()
        {
            if (Application.isPlaying) Destroy(gameObject);
        }
    }
}
