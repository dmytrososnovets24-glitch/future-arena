using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ArcaneTowers
{
    public enum SoldierStyle
    {
        Rifle,   // біжить із гвинтівкою напоготові, стріляє з плеча
        Blade,   // низький стрімкий біг, комбінація з трьох ударів
        Launcher // важкий: гранатомет на плечі
    }

    /// <summary>
    /// Піхотинець. Поза складається з шарів: хода (таз, груди, ступні з фази кроку) → дія (замах, удар, приціл) →
    /// пружини (приземлення, віддача, влучання). Руки не анімуються окремо: рухається зброя, а кисті тягнуться
    /// до її точок хвату. Удари описані кількома ключовими положеннями зброї й тіла (Swing).
    /// </summary>
    public class SoldierView : UnitView
    {
        [SerializeField] private SoldierStyle style;
        [SerializeField] private BladeTrail trail;
        [SerializeField] private Scarf[] scarves;

        [Header("Довжини кісток (з моделі)")]
        [SerializeField] private float thighLength = 0.40f;
        [SerializeField] private float shinLength = 0.38f;
        [SerializeField] private float upperArmLength = 0.30f;
        [SerializeField] private float forearmLength = 0.29f;
        [SerializeField] private float ankleHeight = 0.11f;

        // ---------- Удари ----------

        /// <summary>Ключове положення удару в просторі бійця (Z — до цілі). Time: 0 — початок, 1 — мить удару, 2 — кінець.</summary>
        private struct Key
        {
            public float Time;
            public Vector3 Hand, Blade, Back;  // де руків'я, куди дивиться лезо, куди — його спинка
            public Vector3 Chest;              // поворот грудей
            public Vector3 Hips;               // зсув таза
            public float HipsYaw;

            public Key(float time, Vector3 hand, Vector3 blade, Vector3 back, Vector3 chest, Vector3 hips, float hipsYaw)
            {
                Time = time; Hand = hand; Blade = blade; Back = back; Chest = chest; Hips = hips; HipsYaw = hipsYaw;
            }
        }

        private static readonly Vector3 GuardHand = new Vector3(0.17f, 0.93f, 0.26f), GuardBlade = new Vector3(-0.28f, 0.52f, 1f);
        private static readonly Vector3 ChestCenter = new Vector3(0f, 1.25f, 0f);

        private static readonly Key Guard0 = new Key(0f, GuardHand, GuardBlade, Vector3.up, new Vector3(6f, 20f, 0f), new Vector3(0f, -0.06f, 0f), 12f);
        private static readonly Key Guard2 = new Key(2f, GuardHand, GuardBlade, Vector3.up, new Vector3(6f, 20f, 0f), new Vector3(0f, -0.06f, 0f), 12f);

        private static readonly Key[][] Swings =
        {
            new[] // справа наліво
            {
                Guard0,
                new Key(0.66f, new Vector3(0.44f, 1.30f, -0.12f), new Vector3(0.75f, 0.55f, -0.75f), new Vector3(0.6f, 0.4f, 0.9f), new Vector3(-4f, 62f, -8f), new Vector3(0.03f, -0.13f, -0.09f), 26f),
                new Key(1f, new Vector3(0.10f, 1.10f, 0.52f), new Vector3(0.30f, -0.05f, 1f), Vector3.right, new Vector3(16f, -6f, 6f), new Vector3(0f, -0.20f, 0.26f), 0f),
                new Key(1.16f, new Vector3(-0.40f, 0.98f, 0.24f), new Vector3(-1f, -0.12f, -0.05f), new Vector3(0.1f, 0.3f, 1f), new Vector3(12f, -58f, 10f), new Vector3(-0.02f, -0.20f, 0.28f), -24f),
                new Key(1.42f, new Vector3(-0.42f, 0.98f, 0.18f), new Vector3(-0.9f, 0.02f, -0.35f), new Vector3(0f, 0.5f, 1f), new Vector3(9f, -52f, 8f), new Vector3(-0.02f, -0.15f, 0.20f), -20f),
                Guard2
            },
            new[] // зліва знизу вгору-праворуч
            {
                Guard0,
                new Key(0.66f, new Vector3(-0.34f, 0.86f, 0.02f), new Vector3(-0.80f, -0.45f, -0.60f), new Vector3(-0.4f, 0.7f, 0.5f), new Vector3(12f, -56f, 6f), new Vector3(-0.03f, -0.22f, -0.06f), -24f),
                new Key(1f, new Vector3(-0.02f, 1.12f, 0.52f), new Vector3(-0.18f, 0.10f, 1f), Vector3.left, new Vector3(2f, 6f, -4f), new Vector3(0f, -0.10f, 0.26f), 0f),
                new Key(1.16f, new Vector3(0.44f, 1.56f, 0.12f), new Vector3(0.80f, 0.75f, 0.10f), new Vector3(-0.4f, 0.6f, -0.8f), new Vector3(-10f, 54f, -10f), new Vector3(0.02f, -0.02f, 0.26f), 22f),
                new Key(1.42f, new Vector3(0.44f, 1.54f, 0.06f), new Vector3(0.75f, 0.80f, -0.25f), new Vector3(-0.4f, 0.6f, -0.8f), new Vector3(-8f, 48f, -8f), new Vector3(0.02f, -0.04f, 0.18f), 20f),
                Guard2
            },
            new[] // згори вниз обома руками
            {
                Guard0,
                new Key(0.66f, new Vector3(0.06f, 1.74f, -0.06f), new Vector3(0.10f, 0.40f, -1f), new Vector3(0f, -1f, -0.4f), new Vector3(-20f, 12f, 0f), new Vector3(0f, 0.05f, -0.06f), 8f),
                new Key(1f, new Vector3(0.02f, 1.18f, 0.56f), new Vector3(0f, -0.08f, 1f), Vector3.up, new Vector3(24f, 0f, 0f), new Vector3(0f, -0.22f, 0.28f), 0f),
                new Key(1.16f, new Vector3(0f, 0.72f, 0.46f), new Vector3(-0.06f, -0.62f, 0.8f), new Vector3(0f, 0.8f, 0.6f), new Vector3(36f, -4f, 0f), new Vector3(0f, -0.30f, 0.28f), 0f),
                new Key(1.46f, new Vector3(0f, 0.74f, 0.44f), new Vector3(-0.10f, -0.55f, 0.85f), new Vector3(0f, 0.85f, 0.55f), new Vector3(30f, -2f, 0f), new Vector3(0f, -0.24f, 0.20f), 0f),
                Guard2
            }
        };

        // ---------- Кістки ----------

        private Transform hips, chest, head, weapon, gripR, gripL, muzzle;
        private readonly Transform[] upperArm = new Transform[2], forearm = new Transform[2], hand = new Transform[2], pad = new Transform[2];
        private readonly Quaternion[] padRest = new Quaternion[2];
        private readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        private Vector3 hipsBase, chestBase, headBase;

        private Gait gait;
        private float bounce, lean, stepHeight, stanceDepth;

        // ---------- Стан ----------

        private Spring crouch, chestPitch, chestYaw, chestRoll, recoil, weaponKick, headYaw;
        private float aiming;               // 0..1 — зброя біля плеча
        private float landing;              // 1 одразу після приземлення → 0
        private float idleSeed;
        private float windup = 0.2f;
        private float swingTime = -1f;      // секунди від початку удару; < 0 — не б'є
        private int swing = -1;
        private bool struck;
        private Vector3 shotTarget;

        private Vector3 deathVelocity, deathAxis;
        private float deathSpin;
        private bool shattered;

        public override Vector3 ShotOrigin => muzzle != null ? muzzle.position : base.ShotOrigin;

        protected override bool FacesTarget => HasTarget && (Velocity.sqrMagnitude < 0.05f || swingTime >= 0f);

        protected override void Setup()
        {
            hips = Bone("Hips"); chest = Bone("Chest"); head = Bone("Head"); weapon = Bone("Weapon");
            gripR = Bone("GripR"); gripL = Bone("GripL");
            if (style != SoldierStyle.Blade) muzzle = Bone("Muzzle");
            string[] side = { "L", "R" };
            for (int i = 0; i < 2; i++)
            {
                upperArm[i] = Bone("UpperArm" + side[i]); forearm[i] = Bone("Forearm" + side[i]); hand[i] = Bone("Hand" + side[i]);
                pad[i] = Bone("Pad" + side[i]);
                padRest[i] = pad[i].localRotation;
                thigh[i] = Bone("Thigh" + side[i]); shin[i] = Bone("Shin" + side[i]); foot[i] = Bone("Foot" + side[i]);
            }
            hipsBase = hips.localPosition; chestBase = chest.localPosition; headBase = head.localPosition;

            // Ліва нога трохи попереду — бойова стійка.
            float width = Mathf.Abs(thigh[0].localPosition.x) + (style == SoldierStyle.Blade ? 0.10f : 0.07f);
            float depth = style == SoldierStyle.Blade ? 0.19f : 0.13f;
            stanceDepth = depth;
            gait = new Gait((new Vector3(-width, 0f, depth), 0f), (new Vector3(width, 0f, -depth), 0.5f));
            switch (style)
            {
                case SoldierStyle.Blade:
                    gait.Stride = 1.62f; gait.Duty = 0.36f; bounce = 0.055f; lean = 27f; stepHeight = 0.26f;
                    break;
                case SoldierStyle.Launcher:
                    gait.Stride = 1.10f; gait.Duty = 0.54f; bounce = 0.045f; lean = 7f; stepHeight = 0.19f;
                    break;
                default:
                    gait.Stride = 1.24f; gait.Duty = 0.44f; bounce = 0.055f; lean = 12f; stepHeight = 0.22f;
                    break;
            }
            gait.SettleTime = 0.17f;
            gait.Landed += i =>
            {
                crouch.Kick(style == SoldierStyle.Launcher ? -1.0f : -0.55f);
                Fx.Dust(gait.Legs[i].Position, 0.20f * Scale);
            };
            gait.Reset(transform);
            idleSeed = Random.value * 20f;
            if (trail != null) trail.Color = TeamColor;
        }

        protected override void OnLanded(bool hard)
        {
            gait.Reset(transform);
            if (!hard) return;
            landing = 1f;
            crouch.Kick(-4.5f);
            Fx.Landing(Ground, TeamColor, 0.8f * Scale);
        }

        // ---------- Атака ----------

        public override void BeginAttack(Vector3 target, float windupTime)
        {
            shotTarget = target;
            windup = Mathf.Max(0.05f, windupTime);
            swingTime = 0f;
            struck = false;
            swing = (swing + 1) % Swings.Length;
            if (style == SoldierStyle.Blade) AudioManager.PlayAt(SoundId.Slash, transform.position);
        }

        public override void Strike(Vector3 target)
        {
            struck = true;
            shotTarget = target;
            if (style == SoldierStyle.Blade)
            {
                swingTime = windup; // точно в мить удару
                Vector3 from = Field.Point(Ground, 0.9f * Scale);
                Fx.Impact(target, (from - target).normalized, TeamColor, 0.75f);
                Fx.Sparks(target, transform.right * (swing == 0 ? -1f : 1f) + Field.Up, TeamColor, 9);
                Fx.Shake(0.05f);
                AudioManager.PlayAt(SoundId.Clang, target);
                return;
            }

            bool heavy = style == SoldierStyle.Launcher;
            // Сильна віддача: у бою боєць маленький, тож рух має читатися здалеку.
            recoil.Kick(heavy ? -10f : -8.5f);
            weaponKick.Kick(heavy ? 1400f : 1200f);
            chestPitch.Kick(heavy ? -1050f : -900f);
            chestYaw.Kick(heavy ? 760f : 640f);
            crouch.Kick(heavy ? -2.2f : -1.7f);
            Shove.Kick(-transform.forward * (heavy ? 5.5f : 4.5f));
            Fx.Muzzle(muzzle.position, (target - muzzle.position).normalized, TeamColor, (heavy ? 0.95f : 0.6f) * Scale);
            AudioManager.PlayAt(SoundId.Carbine, muzzle.position);
        }

        protected override void OnHit(Vector2 away, float power)
        {
            Vector3 local = transform.InverseTransformDirection(new Vector3(away.x, away.y, 0f));
            chestPitch.Kick(local.z * 110f * power);
            chestRoll.Kick(-local.x * 110f * power);
            crouch.Kick(-0.8f * power);
        }

        // ---------- Кадр ----------

        protected override void Animate(float dt)
        {
            float time = Age + idleSeed;
            if (Landed) gait.Step(transform, new Vector3(Velocity.x, Velocity.y, 0f), dt);
            else gait.Reset(transform);

            float move = gait.Moving, still = 1f - move;
            landing = Mathf.MoveTowards(landing, 0f, dt * 2.3f);
            float landed = landing * landing * (3f - 2f * landing);
            crouch.Step(0f, 3.1f, 0.5f, dt);
            recoil.Step(0f, 3.4f, 0.65f, dt);
            weaponKick.Step(0f, 3.2f, 0.6f, dt);

            // --- Хода ---
            float phase = Mathf.Repeat(gait.Phase + gait.Legs[0].Offset, 1f);
            float wave = 2f * Mathf.PI * phase;
            float hop = -Mathf.Cos(2f * (wave - Mathf.PI * gait.Duty)) * bounce * move;
            float twist = Mathf.Cos(wave) * move;                 // ліва нога попереду → таз праворуч
            float breathe = Mathf.Sin(time * 2.3f) * still;

            var hipsOffset = new Vector3(Mathf.Sin(wave) * 0.02f * move, hop + breathe * 0.008f - 0.035f * move, 0f);
            float hipsYaw = twist * 9f, hipsRoll = Mathf.Sin(wave) * 4f * move;
            Vector3 chestAngles = new Vector3(lean * move + 3f + breathe * 1.4f, -twist * 17f, -hipsRoll * 0.7f);

            // --- Зброя: стійка, приціл або удар ---
            Vector3 handPosition;
            Quaternion weaponRotation;
            float leftOnWeapon = 1f;
            if (style == SoldierStyle.Blade)
                PoseBlade(dt, time, move, twist, landed, ref hipsOffset, ref hipsYaw, ref chestAngles, out handPosition, out weaponRotation, out leftOnWeapon);
            else
                PoseGun(dt, time, move, twist, landed, ref hipsOffset, ref hipsYaw, ref chestAngles, out handPosition, out weaponRotation);

            if (!Landed)
            {
                // Падіння: групується, ноги підібгані.
                hipsOffset = new Vector3(0f, 0.02f, 0f);
                chestAngles = new Vector3(24f, 0f, 0f);
            }

            chestPitch.Step(chestAngles.x + landed * 30f, 3.6f, 0.62f, dt);
            chestYaw.Step(chestAngles.y, swingTime >= 0f ? 9f : 4f, swingTime >= 0f ? 1f : 0.7f, dt);
            chestRoll.Step(chestAngles.z - Mathf.Clamp(TurnRate * 0.03f, -10f, 10f), 3.4f, 0.6f, dt);

            hips.localPosition = hipsBase + hipsOffset + Vector3.up * (crouch.Value - landed * 0.36f);
            hips.localRotation = Quaternion.Euler(chestPitch.Value * 0.35f, hipsYaw, hipsRoll);
            chest.localPosition = chestBase;
            chest.localRotation = Quaternion.Euler(chestPitch.Value * 0.65f, chestYaw.Value - hipsYaw, chestRoll.Value);

            // --- Голова дивиться на ціль або вперед, хоч би куди нахилився корпус ---
            float look = still * Mathf.Sin(time * 0.7f) * 24f * (1f - aiming);
            if (HasTarget)
            {
                Vector3 to = transform.InverseTransformPoint(Target);
                look = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -75f, 75f);
            }
            headYaw.Step(look, 3.2f, 0.75f, dt);
            head.localPosition = headBase;
            head.rotation = Quaternion.Slerp(chest.rotation, transform.rotation * Quaternion.Euler(6f + landed * 14f, headYaw.Value, 0f), 0.85f);

            // --- Руки тягнуться до зброї ---
            weapon.rotation = transform.rotation * weaponRotation;
            weapon.position = transform.TransformPoint(handPosition) - (gripR.position - weapon.position);
            Vector3 rightHand = gripR.position;
            Vector3 leftHand = gripL.position;
            if (leftOnWeapon < 1f)
            {
                // Вільна ліва: на бігу відведена назад, після стрибка впирається в підлогу.
                Vector3 free = Vector3.Lerp(new Vector3(-0.34f, 0.92f, 0.10f), new Vector3(-0.42f, 0.98f + twist * 0.05f, -0.42f), move);
                free = Vector3.Lerp(free, new Vector3(-0.20f, 0.05f, 0.42f), landed);
                leftHand = Vector3.Lerp(transform.TransformPoint(free), leftHand, leftOnWeapon);
            }
            SolveArm(1, rightHand, chest.TransformDirection(new Vector3(0.75f, -0.8f, -0.55f)));
            SolveArm(0, leftHand, chest.TransformDirection(new Vector3(-0.75f, -0.9f, style == SoldierStyle.Blade ? -0.5f : 0.05f)));

            for (int i = 0; i < 2; i++)
            {
                SolvePad(i);
                SolveLeg(i, gait.Legs[i]);
            }

            if (trail != null) trail.Tick(dt);
            if (scarves != null)
                foreach (Scarf scarf in scarves) scarf.Tick(dt);
        }

        // ---------- Гвинтівка й гранатомет ----------

        private void PoseGun(float dt, float time, float move, float twist, float landed, ref Vector3 hipsOffset, ref float hipsYaw,
            ref Vector3 chestAngles, out Vector3 handPosition, out Quaternion rotation)
        {
            bool heavy = style == SoldierStyle.Launcher;
            if (swingTime >= 0f)
            {
                swingTime += dt;
                if (swingTime > windup + 0.45f) swingTime = -1f;
            }
            bool wantsAim = HasTarget && move < 0.5f;
            aiming = Mathf.MoveTowards(aiming, wantsAim ? 1f : 0f, dt * 6.5f);
            float aim = Mathf.SmoothStep(0f, 1f, aiming);

            // Напоготові: зброя навскіс перед грудьми, гойдається в такт крокам.
            var readyHand = heavy ? new Vector3(0.20f, 1.12f, 0.16f) : new Vector3(0.16f, 0.98f, 0.24f);
            readyHand += new Vector3(-twist * 0.035f, Mathf.Abs(twist) * 0.02f, twist * 0.03f);
            Quaternion ready = heavy
                ? Quaternion.Euler(-18f + twist * 3f, -14f, 0f)
                : Quaternion.Euler(24f + twist * 4f, -52f + twist * 5f, 12f);

            // Приціл: приклад у плече, ствол точно на ціль.
            var aimHand = heavy ? new Vector3(0.24f, 1.26f, 0.14f) : new Vector3(0.15f, 1.20f, 0.24f);
            Quaternion aimed = ready;
            if (aim > 0f)
            {
                Vector3 to = transform.InverseTransformPoint(Target) - aimHand;
                aimed = Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : Vector3.forward, Vector3.up);
                aimed *= Quaternion.Euler(Mathf.Sin(time * 1.9f) * 0.8f, Mathf.Sin(time * 1.3f) * 1.0f, 0f);
            }

            handPosition = Vector3.Lerp(readyHand, aimHand, aim);
            rotation = Quaternion.Slerp(ready, aimed, aim) * Quaternion.Euler(-weaponKick.Value, 0f, 0f);
            handPosition += rotation * new Vector3(0f, 0f, recoil.Value);
            handPosition.y += -landed * 0.30f + hipsOffset.y + crouch.Value;
            if (!Landed)
            {
                handPosition = new Vector3(0.12f, 1.10f, 0.26f);
                rotation = Quaternion.Euler(-30f, -30f, 0f);
            }

            // Стійка стрільця: боком до цілі, ноги ширше, присів, подався вперед.
            chestAngles = Vector3.Lerp(chestAngles, new Vector3(8f, heavy ? 16f : 26f, 0f), aim);
            hipsYaw = Mathf.Lerp(hipsYaw, 14f, aim);
            hipsOffset += new Vector3(0f, -0.08f, 0.03f) * aim;
            gait.Legs[0].Home.z = stanceDepth + 0.13f * aim;
            gait.Legs[1].Home.z = -stanceDepth - 0.13f * aim;

            // Замах: присідає ще нижче, тисне зброю до плеча, у дулі збирається заряд.
            if (swingTime < 0f) return;
            float brace = struck ? Mathf.Clamp01(1f - (swingTime - windup) / 0.2f) : Mathf.Clamp01(swingTime / windup);
            chestAngles.x += 13f * brace;
            hipsOffset.y -= 0.09f * brace;
            handPosition += new Vector3(0f, -0.07f, -0.05f) * brace;
            if (!struck) Fx.Glow(muzzle.position, TeamColor * 0.5f, 0.55f * brace * Scale, 0.05f);
        }

        // ---------- Катана ----------

        private void PoseBlade(float dt, float time, float move, float twist, float landed, ref Vector3 hipsOffset, ref float hipsYaw,
            ref Vector3 chestAngles, out Vector3 handPosition, out Quaternion rotation, out float leftOnWeapon)
        {
            // На бігу катана відведена назад-праворуч, вістря майже торкається підлоги.
            var runHand = new Vector3(0.40f + twist * 0.02f, 0.96f, -0.30f - twist * 0.06f);
            Quaternion run = Quaternion.LookRotation(new Vector3(0.30f, -0.28f + twist * 0.08f, -1f), new Vector3(0.2f, 1f, -0.2f));
            // У стійці лезо повільно «дихає».
            Vector3 guardHand = GuardHand + new Vector3(Mathf.Sin(time * 1.1f) * 0.012f, Mathf.Sin(time * 2.3f) * 0.010f, 0f);
            Quaternion guard = Quaternion.LookRotation(GuardBlade + new Vector3(Mathf.Sin(time * 0.9f) * 0.10f, Mathf.Sin(time * 1.4f) * 0.06f, 0f), Vector3.up);

            handPosition = Vector3.Lerp(guardHand, runHand, move);
            rotation = Quaternion.Slerp(guard, run, move);
            leftOnWeapon = (1f - move) * (1f - landed);
            chestAngles += Vector3.Lerp(new Vector3(6f, 20f, 0f), Vector3.zero, move);
            hipsOffset.y -= 0.06f * (1f - move);
            hipsYaw += 12f * (1f - move);

            if (swingTime >= 0f)
            {
                // Час удару: замах триває windup, далі проводка й повернення.
                swingTime += dt;
                float t = swingTime < windup ? swingTime / windup : 1f + (swingTime - windup) / 0.62f;
                if (!struck) t = Mathf.Min(t, 0.97f);
                if (t >= 2f || (move > 0.6f && struck))
                {
                    swingTime = -1f;
                }
                else
                {
                    Key k = Sample(Swings[swing], t);
                    float blend = Mathf.Clamp01(Mathf.Min(t / 0.25f, (2f - t) / 0.35f));
                    handPosition = Vector3.Lerp(handPosition, k.Hand + new Vector3(0f, k.Hips.y * 0.5f, 0f), blend);
                    rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(k.Blade, k.Back), blend);
                    chestAngles = Vector3.Lerp(chestAngles, k.Chest, blend);
                    hipsOffset = Vector3.Lerp(hipsOffset, k.Hips, blend);
                    hipsYaw = Mathf.Lerp(hipsYaw, k.HipsYaw, blend);
                    leftOnWeapon = Mathf.Lerp(leftOnWeapon, 1f, blend);
                }
                if (trail != null) trail.Emitting = t > 0.62f && t < 1.24f;
            }
            else if (trail != null)
            {
                trail.Emitting = false;
            }

            if (landed > 0f)
            {
                // Приземлення на одне коліно: катана відведена вбік.
                handPosition = Vector3.Lerp(handPosition, new Vector3(0.52f, 0.80f, -0.10f), landed);
                rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(new Vector3(0.9f, 0.45f, -0.5f), Vector3.up), landed);
            }
            if (!Landed)
            {
                handPosition = new Vector3(0.36f, 1.50f, -0.05f);
                rotation = Quaternion.LookRotation(new Vector3(0.25f, 0.9f, -0.6f), Vector3.back);
                leftOnWeapon = 0f;
            }
        }

        /// <summary>Поза між ключами: до замаху — м'яко, сам удар — з прискоренням, повернення — плавно.</summary>
        private static Key Sample(Key[] keys, float t)
        {
            int i = 0;
            while (i < keys.Length - 2 && t > keys[i + 1].Time) i++;
            Key a = keys[i], b = keys[i + 1];
            float u = Mathf.Clamp01((t - a.Time) / (b.Time - a.Time));
            u = i == 0 ? 1f - (1f - u) * (1f - u) : i == 1 ? u * u : i == 2 ? 1f - (1f - u) * (1f - u) : Mathf.SmoothStep(0f, 1f, u);
            Quaternion blade = Quaternion.Slerp(Quaternion.LookRotation(a.Blade, a.Back), Quaternion.LookRotation(b.Blade, b.Back), u);
            // Кисть іде дугою довкола грудей: по прямій вона пройшла б крізь власне плече.
            Vector3 hand = ChestCenter + Vector3.Slerp(a.Hand - ChestCenter, b.Hand - ChestCenter, u);
            return new Key(t, hand, blade * Vector3.forward, blade * Vector3.up,
                Vector3.Lerp(a.Chest, b.Chest, u), Vector3.Lerp(a.Hips, b.Hips, u), Mathf.Lerp(a.HipsYaw, b.HipsYaw, u));
        }

        // ---------- Кінцівки ----------

        private void SolveArm(int i, Vector3 target, Vector3 bend)
        {
            Vector3 shoulder = upperArm[i].position;
            Vector3 wrist = target + (shoulder - target).normalized * (0.055f * Scale);
            Limb.Solve(upperArm[i], forearm[i], upperArmLength, forearmLength, wrist, bend);
        }

        /// <summary>Наплічник повертається за рукою лише на третину, тому завжди прикриває плече зовні.</summary>
        private void SolvePad(int i)
        {
            Quaternion rest = chest.rotation * padRest[i];
            Quaternion swing = Quaternion.FromToRotation(rest * Vector3.down, upperArm[i].rotation * Vector3.down);
            pad[i].rotation = Quaternion.Slerp(Quaternion.identity, swing, 0.34f) * rest;
        }

        private void SolveLeg(int i, Gait.Leg leg)
        {
            const float ball = 0.13f; // від щиколотки до подушечки стопи
            Vector3 ankle;
            float pitch;
            if (!Landed)
            {
                ankle = transform.TransformPoint(new Vector3(i == 0 ? -0.15f : 0.15f, i == 0 ? 0.34f : 0.20f, i == 0 ? 0.16f : -0.20f));
                pitch = 30f;
            }
            else if (leg.Swinging)
            {
                // Перенос: п'ята йде вгору-назад, потім носок піднімається перед дотиком.
                float t = leg.Progress;
                pitch = Mathf.Lerp(62f * gait.Moving, -14f * gait.Moving, Mathf.SmoothStep(0f, 1f, t / 0.75f)) * (1f - Mathf.Pow(t, 6f));
                float kickBack = Mathf.Sin(Mathf.Clamp01(t / 0.55f) * Mathf.PI) * 0.10f * gait.Moving;
                ankle = leg.Position + Field.Up * ((leg.Lift * stepHeight + ankleHeight + kickBack) * Scale) - transform.forward * (kickBack * Scale);
            }
            else
            {
                // Опора: у кінці кроку п'ята відривається, стопа перекочується через носок.
                float roll = Mathf.Clamp01((leg.Stance - 0.55f) / 0.45f);
                pitch = roll * roll * 58f * gait.Moving;
                Quaternion turn = transform.rotation * Quaternion.Euler(pitch, 0f, 0f);
                Vector3 toe = leg.Position + transform.forward * (ball * Scale);
                ankle = toe + turn * new Vector3(0f, ankleHeight, -ball) * Scale;
            }
            Vector3 bend = transform.forward + transform.right * (i == 0 ? -0.22f : 0.22f);
            Limb.Solve(thigh[i], shin[i], thighLength, shinLength, ankle, bend);
            foot[i].rotation = transform.rotation * Quaternion.Euler(pitch, i == 0 ? -9f : 9f, 0f);
        }

        // ---------- Загибель: відкидає назад, падає й розсипається ----------

        protected override void OnDie(Vector2 away)
        {
            deathVelocity = new Vector3(away.x, away.y, 0f) * Random.Range(2.6f, 3.6f) + Field.Up * Random.Range(4.4f, 5.4f);
            deathAxis = Vector3.Cross(Field.Up, new Vector3(away.x, away.y, 0f)).normalized;
            deathSpin = Random.Range(260f, 380f);
            if (trail != null) trail.Emitting = false;
            Fx.Sparks(Field.Point(Ground, 1f * Scale), Field.Up, new Color(1f, 0.8f, 0.4f), 8);
        }

        protected override void AnimateDeath(float dt)
        {
            if (shattered)
            {
                if (trail != null) trail.Tick(dt);
                if (DeadTime > 4.5f && Application.isPlaying) Destroy(gameObject);
                return;
            }

            deathVelocity -= Field.Up * (15f * dt);
            transform.position += deathVelocity * dt;
            transform.rotation = Quaternion.AngleAxis(deathSpin * dt, deathAxis) * transform.rotation;
            // Руки й ноги розкидає.
            float flail = Mathf.Clamp01(DeadTime * 5f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                upperArm[i].localRotation = Quaternion.Slerp(upperArm[i].localRotation, Quaternion.Euler(-70f, 0f, 75f * s), flail * dt * 14f);
                forearm[i].localRotation = Quaternion.Slerp(forearm[i].localRotation, Quaternion.Euler(-35f, 0f, 0f), flail * dt * 14f);
                thigh[i].localRotation = Quaternion.Slerp(thigh[i].localRotation, Quaternion.Euler(-48f + i * 26f, 0f, 16f * s), flail * dt * 12f);
                shin[i].localRotation = Quaternion.Slerp(shin[i].localRotation, Quaternion.Euler(52f, 0f, 0f), flail * dt * 12f);
                SolvePad(i);
            }
            if (trail != null) trail.Tick(dt);
            if (scarves != null)
                foreach (Scarf scarf in scarves) scarf.Tick(dt);

            bool fallen = Vector3.Dot(deathVelocity, Field.Up) < 0f && Field.Height(hips.position) < 0.42f * Scale;
            if (!fallen && DeadTime < 1.6f) return;
            shattered = true;
            Vector3 center = hips.position;
            Fx.Explosion(center, 0.75f * Scale, 0.08f);
            Shatter(center, new Vector2(deathVelocity.x, deathVelocity.y).normalized, 5.2f, 1.9f);
            if (scarves != null)
                foreach (Scarf scarf in scarves) if (Application.isPlaying) Destroy(scarf); else DestroyImmediate(scarf);
        }
    }
}
