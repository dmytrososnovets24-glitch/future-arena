using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// 3D-вигляд башти або фортеці. Гармати стежать за ціллю й відкочуються після пострілу. Башту прикриває щит:
    /// від влучань ним біжать хвилі. На 66 % HP щит гасне, на 66 % і 33 % відлітають бронеплити й починається
    /// пожежа; на нулі — ланцюжок вибухів, після якого лишається руїна.
    /// Правила (здоров'я, вибір цілі, шкода) — у класі Tower.
    /// </summary>
    public class TowerView : MonoBehaviour
    {
        /// <summary>Одна гармата: поворотна частина, стволи (стріляють по черзі) і їхні дула.</summary>
        private class Cannon
        {
            public Transform turret, pitch;
            public Transform[] barrels, muzzles;
            public Vector3[] rest;
            public Spring[] recoil;
            public Spring kick;
            public float yaw, yawVelocity, tilt, tiltVelocity, sweep;
            public int next;
        }

        [Tooltip("Висота: над нею висить смужка HP")]
        [SerializeField] private float height = 3f;
        [Tooltip("Розмір вибухів і диму")]
        [SerializeField] private float size = 1f;
        [Tooltip("Сила гармати: спалах і віддача")]
        [SerializeField] private float power = 0.75f;

        private const float FlashTime = 0.12f;
        private const float CollapseTime = 0.95f;     // від смерті до великого вибуху
        private const float SmolderTime = 16f;        // скільки ще димить руїна
        private const float ShieldLimit = 0.66f;      // доки HP більше, щит тримається
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int BurnId = Shader.PropertyToID("_Burn");
        private static readonly int BreakId = Shader.PropertyToID("_Break");
        private static readonly int HitsId = Shader.PropertyToID("_Hits");

        private readonly List<Cannon> cannons = new List<Cannon>();
        private readonly List<Transform> plates = new List<Transform>();
        private readonly List<Transform> smokePoints = new List<Transform>();
        private Transform crystal, ringA, ringB, ruin, foundation;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private MaterialPropertyBlock block, shieldBlock;
        private Renderer shield;
        private readonly Vector4[] hits = new Vector4[4]; // напрям удару й скільки світла від нього лишилося
        private int nextHit;
        private float shieldBreak;
        private Vector3 home;
        private Spring3 shake;
        private Color teamColor;
        private float time, flash, burn, smokeTimer, charge;
        private float fraction = 1f;
        private float deadTime = -1f;
        private int blasts;
        private bool ruined;

        public float Height => height;
        public Vector3 ShotOrigin { get; private set; }

        /// <summary>facing — куди дивиться споруда, поки немає цілі.</summary>
        public void Init(Team team, Vector2 position, Vector2 facing)
        {
            teamColor = TeamColors.Get(team);
            home = Field.Point(position);
            transform.SetPositionAndRotation(home, Field.Facing(facing));
            block = new MaterialPropertyBlock();
            shieldBlock = new MaterialPropertyBlock();
            time = Random.value * 10f;
            Collect();
            ShotOrigin = cannons.Count > 0 ? cannons[0].muzzles[0].position : Field.Point(position, height * 0.7f);
            ruin.gameObject.SetActive(false);
        }

        private void Collect()
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            for (int i = 0; i < 12; i++)
            {
                if (bones.TryGetValue("Plate" + i, out Transform plate)) plates.Add(plate);
                if (bones.TryGetValue("Smoke" + i, out Transform point)) smokePoints.Add(point);
            }
            bones.TryGetValue("Crystal", out crystal);
            bones.TryGetValue("Ring0", out ringA);
            bones.TryGetValue("Ring1", out ringB);
            foundation = bones["Foundation"];
            ruin = bones["Ruin"];
            if (bones.TryGetValue("Shield", out Transform dome)) shield = dome.GetComponent<Renderer>();
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
                if (r != shield) renderers.Add(r);

            if (bones.TryGetValue("Turret", out Transform turret))
                cannons.Add(MakeCannon(turret, bones["Barrels"], new[] { bones["BarrelL"], bones["BarrelR"] }, new[] { bones["MuzzleL"], bones["MuzzleR"] }));
            for (int i = 0; i < 4; i++)
                if (bones.TryGetValue("Cannon" + i, out Transform cannon))
                    cannons.Add(MakeCannon(cannon, cannon, new[] { bones[$"Barrel{i}0"], bones[$"Barrel{i}1"] }, new[] { bones[$"Muzzle{i}0"], bones[$"Muzzle{i}1"] }));
        }

        private static Cannon MakeCannon(Transform turret, Transform pitch, Transform[] barrels, Transform[] muzzles)
        {
            var cannon = new Cannon { turret = turret, pitch = pitch, barrels = barrels, muzzles = muzzles, sweep = Random.value * 10f };
            cannon.rest = new Vector3[barrels.Length];
            cannon.recoil = new Spring[barrels.Length];
            for (int i = 0; i < barrels.Length; i++) cannon.rest[i] = barrels[i].localPosition;
            return cannon;
        }

        // ---------- Кожен кадр ----------

        public void Tick(bool hasTarget, Vector3 target, float dt)
        {
            time += dt;
            shake.Step(Vector3.zero, 7f, 0.22f, dt);
            TickShield(dt);
            if (deadTime >= 0f)
            {
                TickCollapse(dt);
                return;
            }
            transform.position = home + shake.Value;
            foreach (Cannon cannon in cannons) Aim(cannon, hasTarget, target, dt);
            TickCrystal(dt);
            TickDamage(dt);
            UpdateFlash(dt);
        }

        private void Aim(Cannon cannon, bool hasTarget, Vector3 target, float dt)
        {
            float wantedYaw, wantedTilt = 0f;
            if (hasTarget)
            {
                Vector3 local = transform.InverseTransformPoint(target) - transform.InverseTransformPoint(cannon.pitch.position);
                wantedYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                wantedTilt = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -20f, 38f);
            }
            else
            {
                // Без цілі гармата неквапно оглядає свій сектор: повернулася — постояла — повернулася назад.
                float s = Mathf.Sin((time + cannon.sweep) * 0.55f);
                wantedYaw = Mathf.Clamp(s * 1.9f, -1f, 1f) * 32f;
            }
            cannon.yaw = Mathf.SmoothDampAngle(cannon.yaw, wantedYaw, ref cannon.yawVelocity, hasTarget ? 0.09f : 0.35f, hasTarget ? 620f : 90f, dt);
            cannon.tilt = Mathf.SmoothDampAngle(cannon.tilt, wantedTilt, ref cannon.tiltVelocity, 0.10f, 400f, dt);
            cannon.kick.Step(0f, 5f, 0.5f, dt);

            Quaternion turn = Quaternion.Euler(0f, cannon.yaw, 0f);
            if (cannon.pitch == cannon.turret)
            {
                cannon.turret.localRotation = turn * Quaternion.Euler(cannon.tilt - cannon.kick.Value, 0f, 0f);
            }
            else
            {
                cannon.turret.localRotation = turn * Quaternion.Euler(-cannon.kick.Value * 0.35f, 0f, 0f);
                cannon.pitch.localRotation = Quaternion.Euler(cannon.tilt - cannon.kick.Value * 0.6f, 0f, 0f);
            }
            for (int i = 0; i < cannon.barrels.Length; i++)
            {
                cannon.recoil[i].Step(0f, 4.2f, 0.85f, dt);
                cannon.barrels[i].localPosition = cannon.rest[i] + Vector3.forward * Mathf.Clamp(cannon.recoil[i].Value, -0.34f, 0.06f);
            }
        }

        private void TickCrystal(float dt)
        {
            if (crystal == null) return;
            charge = Mathf.MoveTowards(charge, 0f, dt * 2.2f);
            float weak = 1f - fraction;
            // Що менше HP, то нервовіше тремтить кристал.
            Vector3 jitter = Random.insideUnitSphere * (0.05f * Mathf.Clamp01(weak * 1.6f - 0.5f));
            crystal.localPosition = new Vector3(0f, 2.98f + Mathf.Sin(time * 1.7f) * 0.09f + charge * 0.12f, 0f) + jitter;
            crystal.Rotate(0f, (38f + charge * 420f) * dt, 0f, Space.Self);
            crystal.localScale = Vector3.one * (1f + charge * 0.10f);
            ringA.localPosition = ringB.localPosition = new Vector3(0f, 2.98f + Mathf.Sin(time * 1.7f - 0.6f) * 0.06f, 0f);
            float wobble = 9f + weak * 16f;
            ringA.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.1f) * wobble, time * 55f, Mathf.Cos(time * 1.3f) * wobble);
            ringB.localRotation = Quaternion.Euler(Mathf.Cos(time * 1.4f) * wobble * 1.6f, -time * 80f, Mathf.Sin(time * 1.2f) * wobble * 1.6f);
        }

        /// <summary>Хвилі від влучань згасають; пробитий щит розсипається, а відновлена башта вмикає його знову.</summary>
        private void TickShield(float dt)
        {
            if (shield == null) return;
            shieldBreak = Mathf.MoveTowards(shieldBreak, fraction > ShieldLimit ? 0f : 1f, dt / 0.6f);
            shield.enabled = shieldBreak < 1f;
            if (!shield.enabled) return;
            for (int i = 0; i < hits.Length; i++) hits[i].w = Mathf.Max(0f, hits[i].w - dt / 0.55f);
            shieldBlock.SetVectorArray(HitsId, hits);
            shieldBlock.SetFloat(BreakId, shieldBreak);
            shield.SetPropertyBlock(shieldBlock);
        }

        // ---------- Постріл ----------

        /// <summary>Постріл: стріляє гармата, що найкраще дивиться на ціль; стволи чергуються.</summary>
        public void Fire(Vector3 target)
        {
            Cannon best = cannons[0];
            float bestAngle = float.MaxValue;
            foreach (Cannon cannon in cannons)
            {
                float angle = Vector3.Angle(cannon.pitch.forward, target - cannon.pitch.position) + (target - cannon.pitch.position).magnitude * 6f;
                if (angle >= bestAngle) continue;
                bestAngle = angle;
                best = cannon;
            }
            int barrel = best.next;
            best.next = (best.next + 1) % best.barrels.Length;
            best.recoil[barrel].Kick(-13f);
            best.kick.Kick(190f);
            charge = 1f;

            ShotOrigin = best.muzzles[barrel].position;
            Vector3 direction = (target - ShotOrigin).normalized;
            shake.Kick(-direction * 0.5f);
            Fx.Muzzle(ShotOrigin, direction, teamColor, power);
            AudioManager.PlayAt(cannons.Count > 1 ? SoundId.FortressShot : SoundId.TowerShot, ShotOrigin);
        }

        // ---------- Пошкодження ----------

        /// <summary>Нова частка HP. hit — щойно влучили (спалах і здригання), from — звідки б'ють.</summary>
        public void SetHealth(float value, bool hit, Vector2 from)
        {
            float before = fraction;
            fraction = value;
            if (hit && value > 0f)
            {
                flash = 1f;
                shake.Kick(new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f).normalized * Mathf.Lerp(0.7f, 2.4f, (before - value) * 12f));
            }
            if (hit && shield != null)
            {
                Vector3 side = transform.InverseTransformDirection((Vector3)from - home).normalized;
                Vector3 direction = new Vector3(side.x, Random.Range(0.25f, 0.6f), side.z).normalized;
                hits[nextHit] = new Vector4(direction.x, direction.y, direction.z, 1f);
                nextHit = (nextHit + 1) % hits.Length;
                if (value > ShieldLimit) AudioManager.PlayAt(SoundId.ShieldHit, home);
            }
            if (before > ShieldLimit && value <= ShieldLimit)
            {
                BreakArmor(plates.Count / 3, 0.35f);
                AudioManager.PlayAt(SoundId.ShieldBreak, home);
                Fx.Ring(home + Field.Up * 0.05f, teamColor, 3.4f * size, 0.45f);
                Fx.Glow(home + Field.Up * (height * 0.5f), teamColor, 6f * size, 0.25f);
            }
            if (before > 0.33f && value <= 0.33f) BreakArmor(plates.Count / 3, 0.75f);
        }

        private void BreakArmor(int count, float newBurn)
        {
            burn = newBurn;
            foreach (Renderer r in renderers) Paint(r);
            for (int i = 0; i < count && plates.Count > 0; i++)
            {
                int index = Random.Range(0, plates.Count);
                Transform plate = plates[index];
                plates.RemoveAt(index);
                if (plate == null) continue;
                Vector3 center = plate.GetComponent<Renderer>().bounds.center;
                Vector3 outward = (center - Field.Point(home, Field.Height(center))).normalized;
                Fx.Explosion(center, 0.45f * size, 0.05f);
                Debris.Throw(plate, outward * Random.Range(3f, 5f) + Field.Up * Random.Range(4f, 6.5f), Random.insideUnitSphere * 520f, 3.2f);
            }
            Fx.Shake(0.16f);
        }

        private void TickDamage(float dt)
        {
            if (fraction > 0.66f || smokePoints.Count == 0) return;
            smokeTimer -= dt;
            if (smokeTimer > 0f) return;
            bool critical = fraction <= 0.33f;
            smokeTimer = critical ? 0.09f : 0.22f;
            Transform point = smokePoints[critical ? Random.Range(0, smokePoints.Count) : 0];
            Fx.Smoke(point.position, (critical ? 0.62f : 0.42f) * size);
            if (!critical) return;
            Fx.Flame(point.position, 0.42f * size);
            if (Random.value < 0.10f) Fx.Sparks(point.position, Field.Up, new Color(1f, 0.8f, 0.45f), 7);
        }

        private void UpdateFlash(float dt)
        {
            if (flash <= 0f) return;
            flash = Mathf.Max(0f, flash - dt / FlashTime);
            foreach (Renderer r in renderers) Paint(r);
        }

        private void Paint(Renderer r)
        {
            if (r == null) return;
            block.SetFloat(FlashAmountId, flash * 0.55f);
            block.SetFloat(BurnId, burn);
            r.SetPropertyBlock(flash <= 0f && burn <= 0f ? null : block);
        }

        // ---------- Руйнування ----------

        public void Collapse()
        {
            if (deadTime >= 0f) return;
            deadTime = 0f;
            fraction = 0f;
        }

        private void TickCollapse(float dt)
        {
            deadTime += dt;
            if (!ruined)
            {
                // Споруда здригається дедалі сильніше, з неї б'ють дрібні вибухи — і нарешті великий.
                float k = deadTime / CollapseTime;
                transform.position = home + (Vector3)(Random.insideUnitCircle * (0.10f * k * k));
                while (blasts < 6 && deadTime > 0.05f + blasts * 0.15f)
                {
                    blasts++;
                    Vector2 side = Random.insideUnitCircle.normalized * (0.95f * size);
                    Vector3 point = home + new Vector3(side.x, side.y, 0f) + Field.Up * (height * Random.Range(0.2f, 0.75f));
                    Fx.Explosion(point, Random.Range(0.45f, 0.75f) * size, 0.10f);
                    flash = 1f;
                }
                TickCrystal(dt);
                UpdateFlash(dt);
                if (k >= 1f) Blow();
                return;
            }

            transform.position = home;
            if (deadTime > SmolderTime) return;
            smokeTimer -= dt;
            if (smokeTimer > 0f) return;
            float calm = Mathf.InverseLerp(CollapseTime, SmolderTime, deadTime); // руїна поступово вщухає
            smokeTimer = Mathf.Lerp(0.08f, 0.55f, calm);
            Vector3 spot = home + (Vector3)(Random.insideUnitCircle * (0.7f * size)) + Field.Up * 0.5f;
            Fx.Smoke(spot, Mathf.Lerp(0.85f, 0.45f, calm) * size);
            if (calm < 0.6f) Fx.Flame(spot, Mathf.Lerp(0.6f, 0.25f, calm) * size);
        }

        private void Blow()
        {
            ruined = true;
            Vector3 center = home + Field.Up * (height * 0.38f);
            var flying = new List<Renderer>();
            foreach (Renderer r in renderers)
            {
                if (r == null || r.transform == foundation || r.transform.IsChildOf(ruin)) continue;
                // Великий корпус зникає у вогні, гармати й броня розлітаються.
                bool body = r.name.StartsWith("Drum") || r.name.StartsWith("Bunker") || r.name.StartsWith("Bastion");
                if (body) r.enabled = false;
                else flying.Add(r);
            }
            Debris.Shatter(flying, home, Vector2.zero, 7.5f, 3.4f);
            ruin.gameObject.SetActive(true);
            burn = 0.55f;
            flash = 0f;
            foreach (Renderer r in GetComponentsInChildren<MeshRenderer>()) Paint(r);

            AudioManager.PlayAt(SoundId.TowerFall, home);
            AudioManager.Duck(0.75f);
            Fx.Explosion(center, 2.0f * size, 0.75f, false);
            Fx.Ring(home + Field.Up * 0.05f, teamColor, 6.5f * size, 0.65f);
            Fx.Light(center, teamColor, 16f * size, 14f, 0.7f);
            Fx.Glow(center + Field.Up * 0.5f, teamColor, 9f * size, 0.30f);
        }
    }
}
