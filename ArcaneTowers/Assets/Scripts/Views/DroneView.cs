using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// «Оса» — дрон. Висить на пружині: погойдується, нахиляється вперед на розгоні й задирає ніс на гальмуванні,
    /// черевце відстає від корпусу. Над спорудами, Мехами й піхотою підіймається вище. Постріл відкидає її назад.
    /// Збита — втрачає гвинт, закручується і падає.
    /// </summary>
    public class DroneView : UnitView
    {
        private const float RotorSpeed = 1500f; // градусів за секунду

        private Transform body, abdomen, gun, muzzle;
        private readonly Transform[] duct = new Transform[4], rotor = new Transform[4];
        private readonly Quaternion[] ductBase = new Quaternion[4];
        private Vector3 bodyBase;
        private Quaternion abdomenBase;

        private Spring climb, altitude, pitch, roll, yawKick, recoil, gunPitch, gunYaw, abdomenPitch, abdomenYaw;
        private float seed, spin;
        private float charge, windup, windupLeft;
        private float engaged;      // 0..1 — кружляє перед ціллю

        // Падіння
        private Vector3 fallVelocity;
        private float fallSpin, tumble, smokeTimer;
        private bool crashed;

        public override Vector3 ShotOrigin => muzzle.position;
        public override float AimHeight => bodyBase.y * Scale + Lift;
        protected override float Lift => Mathf.Max(0f, climb.Value);
        protected override bool FacesTarget => HasTarget;

        protected override void Setup()
        {
            body = Bone("Body"); abdomen = Bone("Abdomen"); gun = Bone("Gun"); muzzle = Bone("Muzzle");
            for (int i = 0; i < 4; i++)
            {
                duct[i] = Bone("Duct" + i);
                rotor[i] = Bone("Rotor" + i);
                ductBase[i] = duct[i].localRotation;
            }
            bodyBase = body.localPosition;
            abdomenBase = abdomen.localRotation;
            seed = Random.value * 30f;
        }

        protected override void OnLanded(bool hard)
        {
            if (!hard) return;
            // Гальмує біля самої підлоги: просідає і спливає на свою висоту.
            altitude.Value = -0.55f;
            altitude.Velocity = -5.5f;
            pitch.Kick(-260f);
            Fx.Landing(Ground, TeamColor, 0.55f * Scale);
        }

        public override void BeginAttack(Vector3 target, float windupTime)
        {
            windup = windupLeft = Mathf.Max(0.05f, windupTime);
        }

        public override void Strike(Vector3 target)
        {
            windupLeft = 0f;
            // «Жалить»: кидок уперед носом униз, а пружина відносить її назад.
            recoil.Kick(5.5f);
            pitch.Kick(430f);
            yawKick.Kick(Random.value < 0.5f ? 190f : -190f);
            gunPitch.Kick(-800f);
            altitude.Kick(-1.1f);
            Fx.Muzzle(muzzle.position, (target - muzzle.position).normalized, TeamColor, 0.5f * Scale);
            AudioManager.PlayAt(SoundId.DroneShot, muzzle.position);
        }

        protected override void OnHit(Vector2 away, float power)
        {
            Vector3 local = transform.InverseTransformDirection(new Vector3(away.x, away.y, 0f));
            pitch.Kick(local.z * 170f * power);
            roll.Kick(-local.x * 170f * power);
            altitude.Kick(-0.9f * power);
        }

        protected override void Animate(float dt)
        {
            float time = Age + seed;
            Vector3 velocity = transform.InverseTransformDirection(new Vector3(Velocity.x, Velocity.y, 0f)) / Scale;

            windupLeft = Mathf.Max(0f, windupLeft - dt);
            charge = Mathf.MoveTowards(charge, windupLeft > 0f ? 1f : 0f, dt * (windupLeft > 0f ? 1f / Mathf.Max(windup, 0.05f) : 7f));

            climb.Step(HeightOverObstacles(), 1f, 0.85f, dt);
            altitude.Step(0f, 1.1f, 0.42f, dt);
            recoil.Step(0f, 1.9f, 0.55f, dt);
            engaged = Mathf.MoveTowards(engaged, HasTarget && Velocity.sqrMagnitude < 0.05f ? 1f : 0f, dt * 1.6f);
            pitch.Step(velocity.z * 11f - charge * 26f, 1.7f, 0.45f, dt);
            roll.Step(Mathf.Clamp(-velocity.x * 13f - TurnRate * 0.09f, -34f, 34f), 1.7f, 0.45f, dt);
            yawKick.Step(0f, 2.2f, 0.4f, dt);

            float bob = Mathf.Sin(time * 2.3f) * 0.065f + Mathf.Sin(time * 3.9f) * 0.020f;
            var drift = new Vector3(Mathf.Sin(time * 1.3f) * 0.055f, 0f, Mathf.Sin(time * 1.7f + 1f) * 0.045f);
            drift.x += Mathf.Sin(time * 1.5f) * 0.34f * engaged; // у бою не висить на місці, а ходить з боку в бік
            float bank = -Mathf.Cos(time * 1.5f) * 11f * engaged;
            body.localPosition = bodyBase + drift + new Vector3(0f, altitude.Value + bob + charge * 0.12f, recoil.Value - charge * 0.28f);
            body.localRotation = Quaternion.Euler(pitch.Value + Mathf.Sin(time * 2.9f) * 1.3f, yawKick.Value, roll.Value + bank + Mathf.Sin(time * 2.1f) * 2.2f);

            // Черевце відстає від корпусу й похитується.
            abdomenPitch.Step(-pitch.Value * 0.75f + Mathf.Sin(time * 2.3f + 0.8f) * 5f + charge * 32f, 1.5f, 0.35f, dt);
            abdomenYaw.Step(-yawKick.Value * 0.8f - Mathf.Clamp(TurnRate * 0.12f, -30f, 30f), 1.4f, 0.35f, dt);
            abdomen.localRotation = abdomenBase * Quaternion.Euler(abdomenPitch.Value, abdomenYaw.Value, 0f);

            SpinRotors(dt, 1f + altitude.Velocity * 0.05f);
            for (int i = 0; i < 4; i++) // кільця нахиляються сильніше за корпус — вони й тягнуть
                duct[i].localRotation = Quaternion.Euler(Mathf.Clamp(velocity.z * 7f, -16f, 16f), 0f, Mathf.Clamp(-velocity.x * 7f, -16f, 16f)) * ductBase[i];

            float aimPitch = 10f, aimYaw = Mathf.Sin(time * 0.8f) * 18f;
            if (HasTarget)
            {
                Vector3 to = body.InverseTransformPoint(Target) - gun.localPosition;
                aimYaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -60f, 60f);
                aimPitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -25f, 75f);
            }
            gunPitch.Step(aimPitch, 3.6f, 0.5f, dt);
            gunYaw.Step(aimYaw, 3.2f, 0.8f, dt);
            gun.localRotation = Quaternion.Euler(gunPitch.Value, gunYaw.Value, 0f);
        }

        /// <summary>Наскільки піднятися, щоб перелетіти над тими, хто внизу: починаємо здалеку, найвище — просто над ними.</summary>
        private float HeightOverObstacles()
        {
            float highest = 0f;
            float belly = (bodyBase.y - 0.45f) * Scale; // найнижча точка дрона
            foreach (Health other in TargetRegistry.All)
            {
                if (other.Layer == UnitLayer.Air) continue;
                float near = Mathf.InverseLerp(3f, 0.6f, Vector2.Distance(Ground, other.Position) - other.Radius);
                highest = Mathf.Max(highest, (other.Top + 0.15f - belly) * Mathf.SmoothStep(0f, 1f, near));
            }
            return highest;
        }

        private void SpinRotors(float dt, float speed)
        {
            spin = Mathf.Repeat(spin + RotorSpeed * speed * dt, 360f);
            for (int i = 0; i < 4; i++)
                if (rotor[i] != null) rotor[i].localRotation = Quaternion.Euler(0f, (i == 0 || i == 3 ? 1f : -1f) * spin + i * 40f, 0f);
        }

        // ---------- Збита ----------

        protected override void OnDie(Vector2 away)
        {
            fallVelocity = new Vector3(away.x, away.y, 0f) * 1.6f + Field.Up * 1.6f;
            fallSpin = Random.value < 0.5f ? 260f : -260f;
            // Один гвинт відриває вибухом.
            int lost = Random.Range(0, 4);
            Vector3 point = duct[lost].position;
            Fx.Explosion(point, 0.6f * Scale, 0.1f);
            Debris.Throw(duct[lost], (point - body.position).normalized * 2.4f + Field.Up * 4.5f, Random.insideUnitSphere * 700f, 1.8f);
            rotor[lost] = null;
        }

        protected override void AnimateDeath(float dt)
        {
            if (crashed)
            {
                if (DeadTime > 4.5f && Application.isPlaying) Destroy(gameObject);
                return;
            }
            // Штопор: крутиться щодалі швидше, завалюється набік і тягне дим.
            fallVelocity -= Field.Up * (6.5f * dt);
            fallSpin *= 1f + dt * 1.6f;
            tumble = Mathf.MoveTowards(tumble, 62f, dt * 85f);
            Vector3 swirl = Quaternion.AngleAxis(fallSpin * DeadTime, Field.Up) * new Vector3(1.1f, 0f, 0f);
            transform.position += (fallVelocity + swirl) * dt;
            transform.rotation = Quaternion.AngleAxis(fallSpin * dt, Field.Up) * transform.rotation;
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(tumble * 0.6f, 0f, tumble), dt * 5f);
            SpinRotors(dt, 0.5f);

            smokeTimer -= dt;
            if (smokeTimer <= 0f)
            {
                smokeTimer = 0.035f;
                Fx.Trail(body.position, 0.34f * Scale);
            }
            if (Field.Height(body.position) > 0.28f * Scale && DeadTime < 2.5f) return;

            crashed = true;
            Fx.Explosion(body.position, 1.15f * Scale, 0.2f);
            Shatter(body.position - Field.Up * 0.2f, new Vector2(fallVelocity.x, fallVelocity.y).normalized, 5.6f, 2f);
        }
    }
}
