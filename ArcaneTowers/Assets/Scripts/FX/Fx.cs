using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Усі видовищні ефекти гри: постріли, влучання, вибухи, пил, дим, хвилі, спалахи світла, тряска камери.
    /// Інші скрипти кажуть лише, ЩО сталося і де (Fx.Explosion(...)), а як це виглядає — вирішується тут.
    /// Кожен вид частинок — одна система на всю гру; ефект «сипле» в них потрібну кількість частинок.
    /// Якщо об'єкта Fx у сцені немає (тести), виклики просто нічого не роблять.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        [Header("Матеріали")]
        [SerializeField] private Material smokeMaterial;
        [SerializeField] private Material fireMaterial;
        [SerializeField] private Material glowMaterial;
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private Material shardMaterial;
        [SerializeField] private Material ringMaterial;
        [SerializeField] private Material scorchMaterial;
        [SerializeField] private Material beamMaterial;
        [SerializeField] private Material plusMaterial;
        [Header("Сітки")]
        [SerializeField] private Mesh shardMesh;
        [SerializeField] private Mesh floorQuad;
        [SerializeField] private Mesh beamMesh;

        /// <summary>Спалах світла, що швидко згасає.</summary>
        private class Flash
        {
            public Light light;
            public float time, duration, intensity;
        }

        /// <summary>Промінь між двома точками: тоншає й гасне.</summary>
        private class Beam
        {
            public GameObject go;
            public MeshRenderer renderer;
            public MaterialPropertyBlock block;
            public Color color;
            public float width, length, time, duration;
        }

        private static readonly Color Warm = new Color(1f, 0.62f, 0.26f);
        private static readonly Color DustColor = new Color(0.62f, 0.64f, 0.72f);
        private static readonly Color SmokeColor = new Color(0.30f, 0.29f, 0.33f);
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static Fx instance;
        private readonly List<ParticleSystem> systems = new List<ParticleSystem>();
        private readonly List<Flash> flashes = new List<Flash>();
        private readonly List<Beam> beams = new List<Beam>();
        private ParticleSystem smoke, fire, glow, sparks, shards, rings, scorches, pluses;

        private void Awake() => Build();
        private void OnDestroy() { if (instance == this) instance = null; }
        private void Update() => Tick(Time.deltaTime);

        /// <summary>Створити системи частинок (у грі — з Awake, у студії — вручну).</summary>
        public void Build()
        {
            instance = this;
            smoke = Make("Smoke", smokeMaterial, 400, null);
            Shape(smoke, 3.2f, -1.1f, Curve(0f, 0.35f, 0.18f, 0.80f, 0.6f, 1f, 1f, 1.12f));
            Fade(smoke, 0.35f);
            Clouds(smoke);

            fire = Make("Fire", fireMaterial, 400, null);
            Shape(fire, 5.5f, -1.6f, Curve(0f, 0.45f, 0.16f, 1f, 0.55f, 0.95f, 1f, 0.70f));
            Clouds(fire);
            var burn = fire.colorOverLifetime;
            burn.enabled = true;
            burn.color = Gradient(
                new[] { new Color(1f, 0.92f, 0.70f), new Color(1f, 0.58f, 0.16f), new Color(0.92f, 0.24f, 0.05f), new Color(0.20f, 0.07f, 0.06f) },
                new[] { 0f, 0.25f, 0.60f, 1f }, 1f, 0f);

            glow = Make("Glow", glowMaterial, 200, null);
            Shape(glow, 0f, 0f, Curve(0f, 0.75f, 0.15f, 1f, 0.5f, 0.75f, 1f, 0.1f));
            Fade(glow, 0.15f);

            sparks = Make("Sparks", sparkMaterial, 500, null);
            Shape(sparks, 1.4f, 13f, Curve(0f, 1f, 0.6f, 0.8f, 0.8f, 0.6f, 1f, 0f));
            var stretched = sparks.GetComponent<ParticleSystemRenderer>();
            stretched.renderMode = ParticleSystemRenderMode.Stretch;
            stretched.velocityScale = 0.045f;
            stretched.lengthScale = 1.6f;
            Bounce(sparks, 0.45f);

            shards = Make("Shards", shardMaterial, 300, new[] { shardMesh });
            Shape(shards, 0.4f, 17f, Curve(0f, 1f, 0.5f, 1f, 0.75f, 0.9f, 1f, 0f));
            var spin = shards.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            Bounce(shards, 0.35f);

            rings = Make("Rings", ringMaterial, 60, new[] { floorQuad });
            Shape(rings, 0f, 0f, Curve(0f, 0.12f, 0.25f, 0.62f, 0.6f, 0.9f, 1f, 1f));
            Fade(rings, 0f);

            scorches = Make("Scorches", scorchMaterial, 40, new[] { floorQuad });
            Fade(scorches, 0f);

            pluses = Make("Pluses", plusMaterial, 120, null);
            Shape(pluses, 0.6f, 0f, Curve(0f, 0f, 0.12f, 1.15f, 0.25f, 1f, 0.7f, 0.85f, 1f, 0f));
            Fade(pluses, 0.6f);
        }

        // ---------- Налаштування систем ----------

        private ParticleSystem Make(string systemName, Material material, int limit, Mesh[] meshes)
        {
            var go = new GameObject(systemName);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = limit;
            main.startSpeed = 0f;
            main.loop = true;
            main.playOnAwake = false;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.maxParticleSize = 10f;
            r.sortMode = ParticleSystemSortMode.Distance; // дальні клуби малюються першими
            if (meshes != null)
            {
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.alignment = ParticleSystemRenderSpace.World;
                r.SetMeshes(meshes);
            }
            systems.Add(system);
            system.Play();
            return system;
        }

        /// <summary>Кожен клуб бере одну з чотирьох хмаринок, інколи віддзеркалену, і повільно крутиться.</summary>
        private static void Clouds(ParticleSystem system)
        {
            ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 2;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            sheet.frameOverTime = 0f;
            ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            system.GetComponent<ParticleSystemRenderer>().flip = new Vector3(0.4f, 0f, 0f);
        }

        /// <summary>drag — опір повітря, pull — тяжіння (мінус — здіймається), size — розмір протягом життя.</summary>
        private static void Shape(ParticleSystem system, float drag, float pull, ParticleSystem.MinMaxCurve size)
        {
            if (drag > 0f)
            {
                ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = 1000f;
                limit.dampen = 0f;
                limit.drag = drag;
                limit.multiplyDragByParticleSize = false;
                limit.multiplyDragByParticleVelocity = false;
            }
            if (pull != 0f)
            {
                ParticleSystem.ForceOverLifetimeModule force = system.forceOverLifetime;
                force.enabled = true;
                force.space = ParticleSystemSimulationSpace.World;
                force.x = force.y = 0f;
                force.z = pull; // «униз» у нашому світі — це +Z
            }
            ParticleSystem.SizeOverLifetimeModule module = system.sizeOverLifetime;
            module.enabled = true;
            module.size = size;
        }

        private static void Fade(ParticleSystem system, float from)
        {
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = Gradient(new[] { Color.white, Color.white }, new[] { 0f, 1f }, 1f, 0f, from);
        }

        private void Bounce(ParticleSystem system, float bounce)
        {
            // Підлога: площина, від якої відскакують іскри й уламки (її «вгору» — −Z).
            var plane = new GameObject("Floor").transform;
            plane.SetParent(system.transform, false);
            plane.rotation = Quaternion.FromToRotation(Vector3.up, Field.Up);
            ParticleSystem.CollisionModule collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            collision.AddPlane(plane);
            collision.bounce = bounce;
            collision.dampen = 0.35f;
            collision.radiusScale = 0.5f;
        }

        private static ParticleSystem.MinMaxCurve Curve(params float[] pairs)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i < pairs.Length; i += 2) curve.AddKey(new Keyframe(pairs[i], pairs[i + 1]));
            for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
            return new ParticleSystem.MinMaxCurve(1f, curve);
        }

        private static ParticleSystem.MinMaxGradient Gradient(Color[] colors, float[] times, float alpha, float endAlpha, float fadeFrom = 0.5f)
        {
            var keys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++) keys[i] = new GradientColorKey(colors[i], times[i]);
            var gradient = new Gradient();
            gradient.SetKeys(keys, new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha, fadeFrom), new GradientAlphaKey(endAlpha, 1f) });
            return new ParticleSystem.MinMaxGradient(gradient);
        }

        // ---------- Час ----------

        /// <summary>Згасання спалахів і променів. simulate — ще й прокрутити частинки (студія, без режиму гри).</summary>
        public void Tick(float dt, bool simulate = false)
        {
            foreach (Flash flash in flashes)
            {
                if (flash.time >= flash.duration) continue;
                flash.time += dt;
                float left = Mathf.Clamp01(1f - flash.time / flash.duration);
                flash.light.intensity = flash.intensity * left * left;
                flash.light.enabled = left > 0f;
            }
            foreach (Beam beam in beams)
            {
                if (beam.time >= beam.duration) continue;
                beam.time += dt;
                Show(beam, Mathf.Clamp01(1f - beam.time / beam.duration));
            }
            if (!simulate) return;
            foreach (ParticleSystem system in systems) system.Simulate(dt, false, false, false);
        }

        /// <summary>left: 1 — щойно з'явився, 0 — згас.</summary>
        private static void Show(Beam beam, float left)
        {
            beam.go.SetActive(left > 0f);
            float width = beam.width * (0.25f + 0.75f * left);
            beam.go.transform.localScale = new Vector3(width, width, beam.length);
            beam.block.SetColor(ColorId, new Color(beam.color.r, beam.color.g, beam.color.b, left));
            beam.renderer.SetPropertyBlock(beam.block);
        }

        // ---------- Цеглинки ----------

        private static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, float life, Color color, bool turned = true)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = system == instance.smoke || system == instance.fire ? size * 1.7f : size, // хмаринка займає не всю картинку
                startLifetime = life,
                startColor = color,
                applyShapeToPosition = false
            };
            if (system == instance.shards) p.rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
            else if (turned) p.rotation = Random.Range(-28f, 28f); // клуб лише трохи нахилений: світло на ньому намальоване згори
            system.Emit(p, 1);
        }

        /// <summary>Випадковий напрям у півсфері навколо axis: spread 0 — рівно вздовж, 1 — на всі боки.</summary>
        private static Vector3 Cone(Vector3 axis, float spread) => (axis + Random.insideUnitSphere * (spread * 1.6f)).normalized;

        private static Vector3 Floor(Vector3 position, float height = 0.03f) => new Vector3(position.x, position.y, -height);

        public static void Glow(Vector3 position, Color color, float size, float life)
        {
            if (instance == null) return;
            // Велике сяйво — плаский квадрат лицем до камери, і підлога обрізала б його низ рівною лінією. Тому
            // підсуваємо його ближче до камери вздовж погляду: на екрані воно лишається на тому самому місці.
            Camera view = Camera.main;
            if (size > 1.5f && view != null) position = Vector3.MoveTowards(position, view.transform.position, size * 0.32f);
            Emit(instance.glow, position, Vector3.zero, size, life, color, false);
        }

        public static void Ring(Vector3 position, Color color, float radius, float life)
        {
            if (instance == null) return;
            var p = new ParticleSystem.EmitParams { position = position, startSize = radius * 2f, startLifetime = life, startColor = color };
            instance.rings.Emit(p, 1);
        }

        public static void Scorch(Vector2 position, float radius, float life = 9f)
        {
            if (instance == null) return;
            var p = new ParticleSystem.EmitParams
            {
                position = Field.Point(position, 0.018f + Random.value * 0.006f), startSize = radius * 2f, startLifetime = life,
                startColor = Color.white, rotation3D = new Vector3(0f, 0f, Random.Range(0f, 360f))
            };
            instance.scorches.Emit(p, 1);
        }

        /// <summary>Спалах світла, що освітлює все довкола.</summary>
        public static void Light(Vector3 position, Color color, float range, float intensity, float duration)
        {
            if (instance == null) return;
            Flash free = instance.flashes.Find(f => f.time >= f.duration);
            if (free == null)
            {
                if (instance.flashes.Count >= 14) return;
                var go = new GameObject("Flash");
                go.transform.SetParent(instance.transform, false);
                free = new Flash { light = go.AddComponent<Light>() };
                free.light.type = LightType.Point;
                free.light.shadows = LightShadows.None;
                instance.flashes.Add(free);
            }
            free.light.transform.position = position;
            free.light.color = color;
            free.light.range = range;
            free.light.intensity = free.intensity = intensity;
            free.light.enabled = true;
            free.time = 0f;
            free.duration = duration;
        }

        // ---------- Постріли й влучання ----------

        public static void Muzzle(Vector3 position, Vector3 direction, Color color, float size)
        {
            if (instance == null) return;
            Glow(position + direction * (size * 0.2f), color, size * 1.8f, 0.09f);
            Glow(position + direction * (size * 0.15f), Color.white, size * 0.9f, 0.06f);
            for (int i = 0; i < 6; i++) // язики полум'я з дула
                Emit(instance.sparks, position, Cone(direction, 0.22f) * (size * Random.Range(9f, 19f)), size * Random.Range(0.14f, 0.26f), Random.Range(0.05f, 0.11f), color, false);
            Emit(instance.smoke, position, direction * size * 1.8f + Field.Up * 0.4f, size * 0.42f, 0.38f, DustColor);
            Light(position, color, size * 5f, 4.2f, 0.10f);
        }

        /// <summary>Миттєвий промінь від дула до цілі.</summary>
        public static void Bolt(Vector3 from, Vector3 to, Color color, float width, float duration = 0.13f)
        {
            if (instance == null || (to - from).sqrMagnitude < 0.0001f) return;
            Beam beam = instance.beams.Find(b => b.time >= b.duration);
            if (beam == null)
            {
                var go = new GameObject("Beam");
                go.transform.SetParent(instance.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = instance.beamMesh;
                beam = new Beam { go = go, renderer = go.AddComponent<MeshRenderer>(), block = new MaterialPropertyBlock() };
                beam.renderer.sharedMaterial = instance.beamMaterial;
                beam.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                instance.beams.Add(beam);
            }
            beam.go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from, Field.Up));
            beam.width = width;
            beam.length = (to - from).magnitude;
            beam.color = color;
            beam.time = 0f;
            beam.duration = duration;
            Show(beam, 1f);
        }

        public static void Impact(Vector3 position, Vector3 normal, Color color, float size)
        {
            if (instance == null) return;
            Glow(position, color, size * 2.4f, 0.14f);
            Glow(position, Color.white, size * 1.1f, 0.09f);
            Sparks(position, normal, color, Mathf.RoundToInt(6 + size * 5f));
            for (int i = 0; i < 3; i++)
                Emit(instance.smoke, position, Cone(normal, 0.5f) * (size * Random.Range(1.2f, 2.6f)), size * Random.Range(0.22f, 0.40f), Random.Range(0.25f, 0.45f), DustColor);
            Light(position + normal * 0.3f, color, size * 4.5f, 4f, 0.13f);
        }

        public static void Sparks(Vector3 position, Vector3 direction, Color color, int count)
        {
            if (instance == null) return;
            for (int i = 0; i < count; i++)
                Emit(instance.sparks, position, Cone(direction, 0.55f) * Random.Range(3.5f, 9.5f), Random.Range(0.05f, 0.11f), Random.Range(0.18f, 0.45f),
                    Color.Lerp(color, Color.white, Random.value * 0.4f), false);
        }

        // ---------- Вибухи, дим, вогонь ----------

        /// <summary>Вибух: спалах → вогняна куля → дим, іскри, уламки, хвиля по підлозі й підпалина. size ≈ радіус кулі.</summary>
        /// sound = false — коли в цього вибуху є власний, більший звук.
        public static void Explosion(Vector3 position, float size, float shake, bool sound = true)
        {
            if (instance == null) return;
            if (sound) AudioManager.PlayAt(size > 1.5f ? SoundId.Explosion : SoundId.Pop, position, Mathf.InverseLerp(0.1f, 0.9f, size));
            Glow(position, Color.white, size * 4.2f, 0.10f);
            Glow(position, Warm, size * 6.5f, 0.30f);
            Light(position + Field.Up * (size * 0.6f), Warm, size * 8f, 16f, 0.42f);

            int count = Mathf.RoundToInt(Mathf.Lerp(8f, 20f, Mathf.InverseLerp(0.4f, 2.2f, size)));
            for (int i = 0; i < count; i++)
            {
                // Перші клуби лишаються в центрі й тримають форму кулі, решта розлітається довкола.
                Vector3 direction = Cone(Field.Up * 0.5f, 0.9f);
                float reach = i / (float)count;
                Emit(instance.fire, position + direction * (size * 0.25f * reach), direction * (size * Mathf.Lerp(0.8f, 5.6f, reach)),
                    size * Mathf.Lerp(1.15f, 0.55f, reach) * Random.Range(0.85f, 1.15f), Random.Range(0.36f, 0.66f), Color.white);
            }
            for (int i = 0; i < count * 2 / 3; i++)
            {
                Vector3 direction = Cone(Field.Up * 0.9f, 0.8f);
                Emit(instance.smoke, position + direction * (size * 0.2f), direction * (size * Random.Range(1.2f, 3.8f)),
                    size * Random.Range(0.60f, 1.05f), Random.Range(0.8f, 1.6f), SmokeColor * Random.Range(0.8f, 1.7f) + Color.black);
            }
            for (int i = 0; i < count; i++)
                Emit(instance.sparks, position, Cone(Field.Up * 0.6f, 0.9f) * (Mathf.Sqrt(size) * Random.Range(6f, 15f)), Random.Range(0.07f, 0.15f) * Mathf.Sqrt(size),
                    Random.Range(0.35f, 0.8f), Color.Lerp(Warm, Color.white, Random.value * 0.5f), false);
            for (int i = 0; i < count / 2; i++)
                Emit(instance.shards, position, Cone(Field.Up, 0.7f) * (Mathf.Sqrt(size) * Random.Range(4f, 9f)), size * Random.Range(0.06f, 0.15f), Random.Range(0.7f, 1.3f),
                    Color.Lerp(new Color(0.16f, 0.17f, 0.20f), new Color(0.50f, 0.52f, 0.57f), Random.value));

            if (Field.Height(position) < size * 1.6f)
            {
                Ring(Floor(position), Warm, size * 3.1f, 0.42f);
                Scorch(position, size * 1.35f);
                if (size > 0.7f) ArenaMood.Wave(position, size);
            }
            Shake(shake);
        }

        /// <summary>Клуб диму, що повільно здіймається (підбита техніка, руїни).</summary>
        public static void Smoke(Vector3 position, float size)
        {
            if (instance == null) return;
            Emit(instance.smoke, position + Random.insideUnitSphere * (size * 0.25f), Field.Up * Random.Range(1.6f, 2.6f) + Random.insideUnitSphere * 0.4f,
                size * Random.Range(0.8f, 1.25f), Random.Range(0.9f, 1.5f), SmokeColor * Random.Range(0.8f, 1.6f) + Color.black);
        }

        /// <summary>Язик вогню.</summary>
        public static void Flame(Vector3 position, float size)
        {
            if (instance == null) return;
            Emit(instance.fire, position + Random.insideUnitSphere * (size * 0.3f), Field.Up * Random.Range(1.8f, 3.2f),
                size * Random.Range(0.6f, 1.1f), Random.Range(0.28f, 0.5f), Color.white);
        }

        /// <summary>Слід за уламком: іскра вогню, що перетворюється на дим.</summary>
        public static void Trail(Vector3 position, float size)
        {
            if (instance == null) return;
            Emit(instance.fire, position, Vector3.zero, size * 0.8f, 0.22f, Color.white);
            Emit(instance.smoke, position, Field.Up * 0.5f, size, 0.55f, SmokeColor * 1.6f + Color.black);
        }

        // ---------- Заклинання й блискавки ----------

        /// <summary>Орбітальний удар: стовп світла з неба, вибух, дві хвилі, розряди по землі.</summary>
        public static void Strike(Vector2 position, Color color, float radius)
        {
            if (instance == null) return;
            Vector3 ground = Field.Point(position, 0.05f), sky = Field.Point(position, 30f);
            Bolt(sky, ground, color, radius * 1.7f, 0.60f);
            Bolt(sky, ground, Color.white, radius * 0.75f, 0.42f);
            Explosion(Field.Point(position, 0.5f), radius * 0.62f, 0.55f, false);
            AudioManager.PlayAt(SoundId.StrikeBlast, ground);
            AudioManager.Duck(0.6f);
            Glow(Field.Point(position, 1f), color, radius * 6f, 0.35f);
            Ring(ground, color, radius * 1.8f, 0.60f);
            Ring(ground, Color.white, radius * 1.2f, 0.36f);
            Scorch(position, radius * 1.15f, 12f);
            Light(Field.Point(position, 3f), color, radius * 7f, 22f, 0.65f);
            for (int i = 0; i < 7; i++)
            {
                Vector2 end = position + Field.Direction(i * 51f + Random.Range(-18f, 18f)) * (radius * Random.Range(0.8f, 1.25f));
                Lightning(Field.Point(position, 0.4f), Field.Point(end, 0.08f), color, 0.16f, Random.Range(0.18f, 0.42f));
            }
        }

        /// <summary>Блискавка: ламана з коротких променів.</summary>
        public static void Lightning(Vector3 from, Vector3 to, Color color, float width, float duration)
        {
            if (instance == null) return;
            float length = (to - from).magnitude;
            int parts = Mathf.Clamp(Mathf.RoundToInt(length / 0.55f), 3, 9);
            Vector3 before = from;
            for (int i = 1; i <= parts; i++)
            {
                Vector3 next = Vector3.Lerp(from, to, i / (float)parts);
                if (i < parts) next += Random.insideUnitSphere * (length / parts * 0.42f);
                Bolt(before, next, color, width, duration);
                before = next;
            }
            Glow(to, color, width * 7f, duration * 0.8f);
        }

        /// <summary>«Плюсик» ремонту, що злітає вгору.</summary>
        public static void Plus(Vector3 position, float size, Color color)
        {
            if (instance == null) return;
            var p = new ParticleSystem.EmitParams
            {
                position = position, velocity = Field.Up * Random.Range(1.5f, 2.6f), startSize = size, startLifetime = Random.Range(0.7f, 1.1f),
                startColor = color, rotation = Random.Range(-10f, 10f)
            };
            instance.pluses.Emit(p, 1);
        }

        /// <summary>Ремонт: навколо юніта пробігає кільце, здіймаються плюсики.</summary>
        public static void Heal(Vector2 position, float size, Color color)
        {
            if (instance == null) return;
            Ring(Field.Point(position, 0.05f), color, size * 1.3f, 0.45f);
            Glow(Field.Point(position, size * 0.8f), color, size * 2.2f, 0.30f);
            Light(Field.Point(position, size), color, size * 3.5f, 4f, 0.35f);
            for (int i = 0; i < 4; i++)
                Plus(Field.Point(position + Random.insideUnitCircle * (size * 0.7f), size * Random.Range(0.3f, 1.1f)), size * Random.Range(0.22f, 0.38f), color);
        }

        // ---------- Пил, кроки, десант ----------

        public static void Dust(Vector3 position, float size)
        {
            if (instance == null) return;
            for (int i = 0; i < 2; i++)
                Emit(instance.smoke, Floor(position, size * 0.2f), Random.insideUnitSphere * (size * 1.6f) + Field.Up * (size * 0.8f),
                    size * Random.Range(0.5f, 0.85f), Random.Range(0.3f, 0.5f), DustColor);
        }

        /// <summary>Важкий крок: пил урізнобіч і ледь помітна хвиля.</summary>
        public static void Stomp(Vector3 position, float size)
        {
            if (instance == null) return;
            AudioManager.PlayAt(SoundId.Step, position);
            DustRing(position, size, 7, 2.6f);
            Shake(0.05f * size);
        }

        private static void DustRing(Vector3 position, float size, int count, float speed)
        {
            float start = Random.value * 360f;
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Field.Direction(start + i * 360f / count + Random.Range(-14f, 14f));
                Emit(instance.smoke, Floor(position, size * 0.15f) + (Vector3)direction * (size * 0.35f), (Vector3)direction * (size * speed * Random.Range(0.8f, 1.3f)) + Field.Up * 0.5f,
                    size * Random.Range(0.45f, 0.75f), Random.Range(0.40f, 0.70f), DustColor);
            }
        }

        /// <summary>Десантний промінь з неба в точку висадки.</summary>
        public static void DropIn(Vector2 position, Color team, float size)
        {
            if (instance == null) return;
            AudioManager.PlayAt(SoundId.Drop, Field.Point(position));
            Bolt(Field.Point(position, 14f), Field.Point(position), team, size * 0.9f, 0.42f);
            Ring(Field.Point(position, 0.03f), team, size * 1.3f, 0.34f);
        }

        public static void Landing(Vector2 position, Color team, float size)
        {
            if (instance == null) return;
            Vector3 floor = Field.Point(position, 0.03f);
            AudioManager.PlayAt(size > 1.3f ? SoundId.LandHeavy : SoundId.Land, floor);
            Ring(floor, team, size * 2.3f, 0.40f);
            Glow(Field.Point(position, 0.3f), team, size * 2.8f, 0.16f);
            DustRing(floor, size, 10, 4.2f);
            Sparks(Field.Point(position, 0.15f), Field.Up, team, 8);
            Light(Field.Point(position, 0.8f), team, size * 5f, 8f, 0.25f);
            ArenaMood.Wave(position, size);
            Shake(0.10f * size);
        }

        /// <summary>Тряска камери: 0.1 — ледь помітна, 1 — вибух фортеці.</summary>
        public static void Shake(float amount)
        {
            if (CameraRig.Instance != null) CameraRig.Instance.Shake(amount);
        }
    }
}
