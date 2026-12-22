using UnityEngine;
using static ArcaneTowers.EditorTools.Wave;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Звукові ефекти. Кожен складено з кількох простих шарів: різкий початок (шум), тіло (тон, що падає),
    /// низький поштовх і відлуння арени. seed — «зерно»: ті самі формули з іншим зерном дають новий варіант звуку.
    /// </summary>
    internal static class SoundDesign
    {
        // ---------- Постріли ----------

        /// <summary>Плазмовий карабін Спектра: коротке «п'ю» з товчком.</summary>
        public static Wave Carbine(int seed)
        {
            var noise = new Noise(seed);
            float tune = noise.Range(0.92f, 1.08f);
            Osc body = new Osc(), mod = new Osc(), low = new Osc();
            Filter air = new Filter(), soft = new Filter();
            return Make(0.32f, t =>
            {
                float hz = tune * (210f + 1900f * Fall(t, 0.030f));
                float pew = body.Saw(hz + mod.Sine(hz * 1.51f) * hz * 0.8f * Fall(t, 0.045f)) * Fall(t, 0.060f);
                float push = low.Sine(72f + 230f * Fall(t, 0.020f)) * Fall(t, 0.055f);
                float hiss = air.Band(noise.White(), 900f + 5200f * Fall(t, 0.05f), 0.9f) * Fall(t, 0.075f);
                return soft.Low(pew * 0.75f + push * 0.5f + hiss * 0.9f, 8500f);
            }).Drive(1.8f).Fade(0.0005f, 0.05f).Room(0.6f, 0.16f).Level();
        }

        /// <summary>Скорострілка Оси: подвійний високий «дзиґ».</summary>
        public static Wave DroneShot(int seed)
        {
            var noise = new Noise(seed + 20);
            float tune = noise.Range(0.93f, 1.09f);
            Osc body = new Osc(), low = new Osc();
            Filter air = new Filter(), soft = new Filter();
            return Make(0.26f, t =>
            {
                float s = t < 0.058f ? t : t - 0.058f, second = t < 0.058f ? 1f : 0.85f;
                float zip = body.Square(tune * second * (620f + 3000f * Fall(s, 0.016f)), 0.3f) * Fall(s, 0.030f);
                float push = low.Sine(120f + 260f * Fall(s, 0.014f)) * Fall(s, 0.030f);
                return soft.Low(zip * 0.5f + push * 0.7f + air.Band(noise.White(), 4200f, 0.8f) * Fall(s, 0.022f) * 0.6f, 8000f);
            }).Drive(1.5f).Fade(0.0005f, 0.04f).Room(0.5f, 0.14f).Level();
        }

        /// <summary>Рейкова гармата Меха: тріск повітря, низький удар і дзвін металу.</summary>
        public static Wave Railgun(int seed)
        {
            var noise = new Noise(seed + 40);
            float tune = noise.Range(0.94f, 1.06f);
            Osc body = new Osc(), low = new Osc();
            Osc[] ring = { new Osc(), new Osc(), new Osc(), new Osc() };
            float[] tones = { 523f, 1187f, 1876f, 2741f };
            Filter crack = new Filter(), growl = new Filter();
            return Make(0.75f, t =>
            {
                float snap = crack.Low(noise.White(), 900f + 9500f * Fall(t, 0.060f)) * (Fall(t, 0.05f) + 0.45f * Fall(t, 0.17f));
                float arc = growl.Band(body.Saw(tune * (88f + 420f * Fall(t, 0.03f)) * (1f + noise.White() * 0.25f)), 1100f, 0.7f) * Fall(t, 0.13f);
                float push = low.Sine(44f + 170f * Fall(t, 0.045f)) * Fall(t, 0.19f);
                float metal = 0f;
                for (int i = 0; i < ring.Length; i++) metal += ring[i].Sine(tones[i] * tune) * Fall(t, 0.16f - i * 0.03f);
                return snap * 1.1f + arc * 1.5f + push * 0.62f + metal * 0.10f;
            }).High(46f).Drive(2.6f).Bright(1500f, 0.5f).Fade(0.0005f, 0.1f).Room(1.1f, 0.22f).Level();
        }

        /// <summary>Гармата вежі: глухіша за карабін, важча.</summary>
        public static Wave TowerShot(int seed)
        {
            var noise = new Noise(seed + 60);
            float tune = noise.Range(0.94f, 1.07f);
            Osc body = new Osc(), mod = new Osc(), low = new Osc();
            Filter air = new Filter(), soft = new Filter();
            return Make(0.45f, t =>
            {
                float hz = tune * (125f + 980f * Fall(t, 0.040f));
                float pew = body.Saw(hz + mod.Sine(hz * 0.5f) * hz * 0.6f * Fall(t, 0.08f)) * Fall(t, 0.085f);
                float push = low.Sine(54f + 190f * Fall(t, 0.032f)) * Fall(t, 0.11f);
                float hiss = air.Band(noise.White(), 600f + 3600f * Fall(t, 0.06f), 0.8f) * Fall(t, 0.10f);
                return soft.Low(pew * 0.9f + push * 0.55f + hiss * 1.1f, 7000f);
            }).High(50f).Drive(2f).Fade(0.0005f, 0.08f).Room(0.9f, 0.20f).Level();
        }

        /// <summary>Батарея фортеці: гармата вежі октавою нижче з тріском рейкової.</summary>
        public static Wave FortressShot(int seed)
        {
            var noise = new Noise(seed + 80);
            float tune = noise.Range(0.95f, 1.05f);
            Osc body = new Osc(), low = new Osc();
            Filter air = new Filter(), soft = new Filter();
            return Make(0.65f, t =>
            {
                float pew = body.Saw(tune * (78f + 760f * Fall(t, 0.050f))) * Fall(t, 0.12f);
                float push = low.Sine(42f + 150f * Fall(t, 0.045f)) * Fall(t, 0.17f);
                float hiss = air.Low(noise.White(), 700f + 7000f * Fall(t, 0.07f)) * Fall(t, 0.13f);
                return soft.Low(pew * 0.9f + push * 0.6f + hiss * 1.1f, 6500f);
            }).High(44f).Drive(2.2f).Fade(0.0005f, 0.1f).Room(1.1f, 0.22f).Level();
        }

        // ---------- Меч і влучання ----------

        /// <summary>Змах енергокатани: повітря свистить справа наліво, лезо гуде й дзвенить.</summary>
        public static Wave Slash(int seed)
        {
            var noise = new Noise(seed + 100);
            float tune = noise.Range(0.90f, 1.12f), side = seed % 2 == 0 ? 1f : -1f;
            Osc hum = new Osc(), hum2 = new Osc(0.5f);
            Osc[] ring = { new Osc(), new Osc(), new Osc(), new Osc() };
            float[] tones = { 3150f, 4270f, 5480f, 6890f };
            Filter air = new Filter(), blade = new Filter();
            return Stereo(0.42f, t =>
            {
                float k = Mathf.Clamp01(t / 0.19f), swing = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(k * Mathf.PI)), 1.4f);
                float whoosh = air.Band(noise.White(), tune * (650f + 3400f * swing), 1.6f) * swing;
                float energy = blade.Band(hum.Saw(tune * (150f + 130f * swing)) + hum2.Saw(tune * (151.7f + 131f * swing)), 900f + 900f * swing, 0.9f) * swing;
                float shing = 0f;
                for (int i = 0; i < ring.Length; i++) shing += ring[i].Sine(tones[i] * tune) * Fall(t - 0.085f, 0.075f);
                float mono = whoosh * 1.1f + energy * 0.35f + shing * 0.05f, pan = side * (k * 2f - 1f) * 0.6f;
                return new Vector2(mono * (1f - pan), mono * (1f + pan));
            }).Fade(0.001f, 0.08f).Room(0.6f, 0.18f).Level();
        }

        /// <summary>Удар леза по броні: негармонійні обертони металу, іскри й глухий поштовх.</summary>
        public static Wave Clang(int seed)
        {
            var noise = new Noise(seed + 120);
            float tune = noise.Range(0.86f, 1.16f);
            Wave wave = Metal(noise, 430f * tune, 0.11f, 0.45f);
            var low = new Osc();
            var spark = new Filter();
            wave.Mix(Make(0.2f, t => low.Sine(70f + 130f * Fall(t, 0.02f)) * Fall(t, 0.05f) * 0.55f
                + spark.High(noise.White(), 3500f) * Fall(t, 0.030f) * (noise.White() > 0.2f ? 1f : 0.2f) * 0.6f));
            return wave.Drive(1.4f).Fade(0.0003f, 0.08f).Room(0.6f, 0.16f).Level();
        }

        /// <summary>Влучання плазми: коротке шипіння й тріск.</summary>
        public static Wave Hit(int seed)
        {
            var noise = new Noise(seed + 140);
            float tune = noise.Range(0.85f, 1.18f);
            var low = new Osc();
            Filter air = new Filter(), spark = new Filter();
            return Make(0.26f, t =>
            {
                float burst = air.Band(noise.White(), tune * (650f + 2800f * Fall(t, 0.03f)), 0.8f) * Fall(t, 0.045f);
                float push = low.Sine(tune * (62f + 150f * Fall(t, 0.018f))) * Fall(t, 0.050f);
                float crackle = spark.High(noise.White() > 0.94f ? 1f : 0f, 1800f) * Fall(t, 0.07f);
                return burst * 1.5f + push * 0.45f + crackle * 0.8f;
            }).High(60f).Drive(1.6f).Fade(0.0004f, 0.05f).Room(0.5f, 0.14f).Level();
        }

        /// <summary>Звук металевого предмета: шість обертонів, що не складаються в чистий тон.</summary>
        private static Wave Metal(Noise noise, float hz, float fall, float seconds)
        {
            float[] ratio = { 1f, 2.29f, 3.57f, 5.28f, 7.71f, 10.9f };
            var tone = new Osc[ratio.Length];
            var pitch = new float[ratio.Length];
            for (int i = 0; i < tone.Length; i++)
            {
                tone[i] = new Osc(noise.Range(0f, 0.99f));
                pitch[i] = Mathf.Min(hz * ratio[i] * noise.Range(0.96f, 1.04f), 15000f);
            }
            return Make(seconds, t =>
            {
                float sum = 0f;
                for (int i = 0; i < tone.Length; i++) sum += tone[i].Sine(pitch[i]) * Fall(t, fall / (1f + i * 0.45f)) / (1f + i * 0.35f);
                return sum * 0.4f;
            }).Fade(0.0006f, seconds * 0.2f);
        }

        // ---------- Щит ----------

        /// <summary>Щит вежі приймає удар: пружний електричний «бвонг».</summary>
        public static Wave ShieldHit(int seed)
        {
            var noise = new Noise(seed + 160);
            float tune = noise.Range(0.9f, 1.12f);
            Osc one = new Osc(), mod = new Osc(), shake = new Osc();
            var air = new Filter();
            return Make(0.42f, t =>
            {
                float hz = tune * (330f + 260f * Fall(t, 0.05f));
                float tone = one.Sine(hz + mod.Sine(hz * 2.76f) * hz * 1.6f * Fall(t, 0.06f)) * (0.7f + 0.3f * shake.Sine(41f)) * Fall(t, 0.11f);
                return tone * 0.8f + air.Band(noise.White(), 2600f, 1.2f) * Fall(t, 0.035f) * 0.6f;
            }).Fade(0.001f, 0.1f).Room(0.8f, 0.25f).Level();
        }

        /// <summary>Щит розбито: сотня скляних скалок і гул, що провалюється вниз.</summary>
        public static Wave ShieldBreak()
        {
            var noise = new Noise(180);
            var wave = new Wave(1.6f);
            for (int i = 0; i < 110; i++)
            {
                float at = Mathf.Pow(noise.Range(0f, 1f), 2f) * 0.75f, hz = noise.Range(1900f, 9000f), fall = noise.Range(0.012f, 0.085f);
                var tone = new Osc();
                wave.Mix(Make(fall * 5f, t => tone.Sine(hz) * Fall(t, fall)).Fade(0.0004f, 0.01f), at, noise.Range(0.05f, 0.20f) * (1f - at * 0.8f), noise.Range(-0.8f, 0.8f));
            }
            Osc one = new Osc(), two = new Osc(0.4f), low = new Osc();
            Filter body = new Filter(), air = new Filter();
            wave.Mix(Make(1.2f, t =>
            {
                float hz = 60f + 1500f * Fall(t, 0.16f);
                return body.Low(one.Saw(hz) + two.Saw(hz * 1.013f), 300f + 4200f * Fall(t, 0.18f)) * Fall(t, 0.26f) * 0.42f
                    + low.Sine(48f + 90f * Fall(t, 0.08f)) * Fall(t, 0.22f) * 0.5f
                    + air.High(noise.White(), 2500f) * Fall(t, 0.05f) * 0.5f;
            }));
            return wave.High(42f).Drive(1.5f).Fade(0.0005f, 0.3f).Room(1.7f, 0.30f).Level();
        }

        // ---------- Вибухи ----------

        /// <summary>Малий вибух: загибель піхотинця чи Оси.</summary>
        public static Wave Pop(int seed) => Blast(seed + 200, 0.5f);

        /// <summary>Великий вибух: загибель Меха.</summary>
        public static Wave Explosion(int seed) => Blast(seed + 220, 1.15f);

        /// <summary>Падіння вежі: довгий гуркіт і град уламків.</summary>
        public static Wave TowerFall(int seed) => Blast(seed + 240, 2f);

        /// <summary>Вибух заданого розміру: тріск, вогняна куля, низький удар і уламки, що підстрибують на підлозі.</summary>
        private static Wave Blast(int seed, float size)
        {
            Noise a = new Noise(seed), b = new Noise(seed + 500), slow = new Noise(seed + 900);
            Filter ca = new Filter(), cb = new Filter(), ba = new Filter(), bb = new Filter(), rough = new Filter();
            var low = new Osc();
            float tune = a.Range(0.92f, 1.08f);
            Wave wave = Stereo(0.5f + size * 1.15f, t =>
            {
                float crack = Fall(t, 0.030f + 0.035f * size) + 0.45f * Fall(t, 0.13f * size), cut = 620f + 9500f * Fall(t, 0.060f * size);
                // Полум'я реве нерівно: гучність тремтить від повільного шуму.
                float roar = Fall(t, 0.24f * size) * (1f + 1.8f * rough.Low(slow.White(), 14f)), deep = 330f + 2300f * Fall(t, 0.18f * size);
                float push = low.Sine(tune * (38f + 125f * Fall(t, 0.065f * size + 0.02f))) * Fall(t, 0.19f * size + 0.04f) * 0.62f;
                float left = a.White(), right = b.White();
                return new Vector2(
                    ca.Low(left, cut) * crack + ba.Low(left, deep) * roar * 1.9f + push,
                    cb.Low(right, cut) * crack + bb.Low(right, deep) * roar * 1.9f + push);
            }).High(38f).Drive(2.7f).Bright(1200f, 0.35f);

            // Уламки: кожен падає, підстрибує кілька разів — щоразу нижче й частіше.
            int pieces = Mathf.RoundToInt(size * 7f);
            for (int i = 0; i < pieces; i++)
            {
                float at = a.Range(0.22f, 0.55f) * (0.5f + size * 0.55f), jump = a.Range(0.10f, 0.22f), power = a.Range(0.08f, 0.20f), pan = a.Range(-0.8f, 0.8f);
                Wave piece = Metal(a, a.Range(500f, 1900f), a.Range(0.02f, 0.06f), 0.25f);
                for (int hop = 0; hop < 4; hop++)
                {
                    wave.Mix(piece, at, power, pan);
                    at += jump;
                    jump *= 0.62f;
                    power *= 0.55f;
                }
            }
            return wave.Fade(0.0005f, 0.25f * size).Room(0.7f + size * 0.85f, 0.24f + size * 0.06f).Level(0.95f);
        }

        // ---------- Рух ----------

        /// <summary>Крок Меха: глухий удар, брязкіт броні, дзижчання приводу.</summary>
        public static Wave Step(int seed)
        {
            var noise = new Noise(seed + 260);
            float tune = noise.Range(0.90f, 1.12f);
            Osc low = new Osc(), motor = new Osc();
            Filter dust = new Filter(), servo = new Filter();
            Wave wave = Make(0.32f, t => low.Sine(tune * (42f + 62f * Fall(t, 0.03f))) * Fall(t, 0.075f) * 0.8f
                + dust.Low(noise.White(), 1500f) * Fall(t, 0.050f) * 0.9f
                + servo.Band(motor.Saw(tune * (180f + 260f * t)), 1100f, 1.4f) * Mathf.Sin(Mathf.Clamp01(t / 0.2f) * Mathf.PI) * 0.16f);
            return wave.Mix(Metal(noise, 290f * tune, 0.05f, 0.25f), 0.004f, 0.75f).High(48f).Drive(1.5f).Fade(0.0005f, 0.06f).Room(0.7f, 0.14f).Level();
        }

        /// <summary>Десант: спалах променя й свист падіння, що нижчає до самої землі (0.34 с).</summary>
        public static Wave Drop()
        {
            var noise = new Noise(280);
            Osc one = new Osc(), zap = new Osc();
            var air = new Filter();
            return Make(0.40f, t =>
            {
                float k = Mathf.Clamp01(t / 0.34f), hz = Mathf.Lerp(1750f, 330f, k * k);
                float whistle = one.Sine(hz) * 0.32f * k * (t < 0.34f ? 1f : Fall(t - 0.34f, 0.015f));
                float wind = air.Band(noise.White(), hz * 1.6f, 1.2f) * k * (t < 0.34f ? 1f : Fall(t - 0.34f, 0.02f));
                return whistle + wind * 0.8f + zap.Saw(240f + 1500f * Fall(t, 0.035f)) * Fall(t, 0.045f) * 0.4f;
            }).Fade(0.001f, 0.03f).Room(0.6f, 0.18f).Level();
        }

        /// <summary>Приземлення піхоти.</summary>
        public static Wave Land(int seed) => Landing(new Noise(seed + 300), 0.75f);

        /// <summary>Приземлення Меха — земля здригається.</summary>
        public static Wave LandHeavy(int seed) => Landing(new Noise(seed + 320), 1.6f);

        private static Wave Landing(Noise noise, float size)
        {
            float tune = noise.Range(0.92f, 1.08f);
            Osc low = new Osc(), ring = new Osc();
            var dust = new Filter();
            Wave wave = Make(0.35f + size * 0.3f, t => low.Sine(tune * (58f / Mathf.Sqrt(size) + 110f * Fall(t, 0.03f * size))) * Fall(t, 0.085f * size) * 0.75f
                + dust.Low(noise.White(), 1100f + 4800f * Fall(t, 0.04f)) * Fall(t, 0.070f * size) * 1.1f
                + ring.Sine(420f + 460f * Fall(t, 0.08f)) * Fall(t, 0.12f) * 0.13f);
            return wave.Mix(Metal(noise, 360f / size, 0.07f * size, 0.4f), 0.006f, 0.65f).High(44f).Drive(1.9f).Fade(0.0005f, 0.1f).Room(0.8f + size * 0.3f, 0.18f).Level();
        }

        // ---------- Заклинання ----------

        /// <summary>Орбітальна гармата набирає заряд: тон і тремтіння пришвидшуються (0.6 с до удару).</summary>
        public static Wave StrikeCharge()
        {
            var noise = new Noise(340);
            Osc one = new Osc(), two = new Osc(0.3f), beat = new Osc();
            Filter air = new Filter(), soft = new Filter();
            return Make(0.62f, t =>
            {
                float k = Mathf.Clamp01(t / 0.6f), hz = 130f * Mathf.Pow(11f, k * k);
                float pulse = 0.65f + 0.35f * beat.Sine(10f + 42f * k);
                float tone = soft.Low(one.Saw(hz) + two.Saw(hz * 1.01f), 700f + 5000f * k) * 0.4f + air.Band(noise.White(), 900f + 5500f * k, 1.5f) * 0.8f;
                return tone * pulse * (0.15f + 0.85f * k * k);
            }).Fade(0.01f, 0.012f).Room(0.8f, 0.15f).Level();
        }

        /// <summary>Орбітальний удар: вибух, розпечений промінь і хвиля.</summary>
        public static Wave StrikeBlast()
        {
            Wave wave = Blast(360, 1.75f);
            var noise = new Noise(361);
            Osc a = new Osc(), b = new Osc(0.3f), c = new Osc(0.6f), gate = new Osc();
            Filter beam = new Filter(), sizzle = new Filter();
            wave.Mix(Make(0.95f, t =>
            {
                float hz = 62f + 260f * Fall(t, 0.10f);
                float core = beam.Low(a.Saw(hz) + b.Saw(hz * 1.012f) + c.Saw(hz * 2.007f), 500f + 5200f * Fall(t, 0.18f)) * Fall(t, 0.24f) * 0.36f;
                return core + sizzle.Band(noise.White(), 5200f, 0.8f) * (0.6f + 0.4f * gate.Square(63f)) * Fall(t, 0.16f) * 0.7f;
            }).Drive(1.8f).Fade(0.001f, 0.2f), 0f, 0.62f);
            return wave.Level(0.97f);
        }

        /// <summary>Ремонтне поле (3 с): м'який акорд, що розгортається вгору, і дрібні дзвіночки нанороботів.</summary>
        public static Wave Repair()
        {
            var noise = new Noise(380);
            var wave = new Wave(3.2f);
            string[] chord = { "A3", "E4", "A4", "B4", "E5", "A5" };
            for (int i = 0; i < chord.Length; i++)
            {
                float hz = Note.Pitched(Note.Parse(chord[i]));
                wave.Mix(Instruments.Bell(hz, 1f, 0.7f), i * 0.075f, 0.42f, (i % 2) * 0.6f - 0.3f);
                Osc one = new Osc(), two = new Osc(), slow = new Osc(i * 0.2f);
                wave.Mix(Make(2.9f, t => (one.Sine(hz) + two.Sine(hz * 1.004f)) * (0.7f + 0.3f * slow.Sine(4f)) * Rise(t, 0.35f) * Mathf.Clamp01((2.9f - t) / 0.8f)), i * 0.06f, 0.10f);
            }
            string[] sparks = { "A6", "B6", "D7", "E7", "A7" };
            for (float at = 0.25f; at < 2.6f; at += noise.Range(0.06f, 0.15f))
                wave.Mix(Instruments.Bell(Note.Pitched(Note.Parse(sparks[(int)noise.Range(0f, 4.99f)])), 0.05f, 0.3f), at, noise.Range(0.10f, 0.26f), noise.Range(-0.8f, 0.8f));
            return wave.Room(1.6f, 0.35f).Fade(0.002f, 0.6f).Level(0.8f);
        }

        // ---------- Інтерфейс ----------

        public static Wave Click()
        {
            var noise = new Noise(400);
            Osc one = new Osc(), two = new Osc();
            var tick = new Filter();
            return Make(0.09f, t => one.Sine(940f + 620f * Fall(t, 0.006f)) * Fall(t, 0.013f) * 0.8f + two.Sine(2349f) * Fall(t, 0.006f) * 0.35f
                + tick.High(noise.White(), 3000f) * Fall(t, 0.0018f) * 0.5f).Fade(0.0004f, 0.02f).Level(0.7f);
        }

        /// <summary>Перемикання вкладки: легкий рух повітря й дві ноти.</summary>
        public static Wave Tab()
        {
            var noise = new Noise(401);
            Osc one = new Osc(), two = new Osc();
            var air = new Filter();
            return Make(0.24f, t => air.Band(noise.White(), 900f + 9000f * t, 1.2f) * Mathf.Sin(Mathf.Clamp01(t / 0.13f) * Mathf.PI) * 0.55f
                + one.Sine(659f) * Fall(t, 0.030f) * 0.5f + two.Sine(988f) * Fall(t - 0.055f, 0.045f) * 0.55f).Fade(0.001f, 0.04f).Room(0.4f, 0.12f).Level(0.7f);
        }

        /// <summary>Карту взято: висхідний щипок.</summary>
        public static Wave Select()
        {
            Osc one = new Osc(), two = new Osc(0.4f);
            var filter = new Filter();
            return Make(0.20f, t =>
            {
                float hz = 880f - 330f * Fall(t, 0.018f);
                return filter.Low(one.Saw(hz) + two.Square(hz * 1.004f, 0.3f), 700f + 4800f * Fall(t, 0.035f)) * Fall(t, 0.050f);
            }).Fade(0.001f, 0.04f).Room(0.4f, 0.12f).Level(0.7f);
        }

        /// <summary>Карту зіграно: ствердний подвійний тон із поштовхом.</summary>
        public static Wave Place()
        {
            Osc one = new Osc(), two = new Osc(), low = new Osc();
            Filter fa = new Filter(), fb = new Filter();
            return Make(0.34f, t => fa.Low(one.Saw(440f), 600f + 3600f * Fall(t, 0.04f)) * Fall(t, 0.07f) * 0.5f
                + fb.Low(two.Saw(659f), 600f + 4600f * Fall(t - 0.05f, 0.05f)) * Fall(t - 0.05f, 0.09f) * 0.6f
                + low.Sine(70f + 120f * Fall(t, 0.02f)) * Fall(t, 0.06f) * 0.8f).Fade(0.001f, 0.06f).Room(0.6f, 0.16f).Level(0.8f);
        }

        /// <summary>Не можна: два глухі гудки.</summary>
        public static Wave Reject()
        {
            Osc one = new Osc(), two = new Osc(0.3f);
            var filter = new Filter();
            return Make(0.26f, t =>
            {
                float on = t < 0.085f || t > 0.115f && t < 0.215f ? 1f : 0f, low = t > 0.1f ? 0.89f : 1f;
                return filter.Low((one.Square(174f * low) + two.Saw(185f * low)) * on, 1300f);
            }).Fade(0.002f, 0.03f).Level(0.6f);
        }

        /// <summary>Нагорода: три скляні ноти вгору.</summary>
        public static Wave Claim()
        {
            var wave = new Wave(0.9f);
            string[] notes = { "A5", "E6", "A6" };
            for (int i = 0; i < notes.Length; i++) wave.Mix(Instruments.Bell(Note.Pitched(Note.Parse(notes[i])), 0.35f, 0.75f), i * 0.065f, 0.6f, i * 0.3f - 0.3f);
            return wave.Room(1f, 0.25f).Fade(0f, 0.2f).Level(0.75f);
        }

        /// <summary>Карту покращено: енергія набирає силу й спалахує мажорним акордом.</summary>
        public static Wave Upgrade()
        {
            var wave = new Wave(1.8f);
            wave.Mix(Instruments.Riser(0.42f), 0f, 0.5f);
            string[] notes = { "A3", "A4", "C#5", "E5", "A5", "C#6", "E6" };
            for (int i = 0; i < notes.Length; i++)
            {
                float hz = Note.Pitched(Note.Parse(notes[i]));
                wave.Mix(Instruments.SuperSaw(hz, 0.22f, 1f, 0.004f, 0.6f).Low(4200f), 0.42f, 0.30f);
                wave.Mix(Instruments.Bell(hz * 2f, 0.5f, 0.8f), 0.42f + i * 0.045f, 0.20f, i * 0.2f - 0.6f);
            }
            wave.Mix(Instruments.Boom(), 0.42f, 0.35f);
            return wave.Room(1.5f, 0.28f).Fade(0.005f, 0.5f).Level(0.85f);
        }

        /// <summary>Скриня тремтить (0.75 с): замки клацають дедалі частіше, усередині гуде енергія.</summary>
        public static Wave ChestShake()
        {
            var noise = new Noise(420);
            var wave = new Wave(0.78f);
            for (float at = 0f, gap = 0.085f; at < 0.72f; at += gap, gap *= 0.90f)
                wave.Mix(Metal(noise, noise.Range(620f, 980f), 0.018f, 0.09f), at, 0.35f + at * 0.6f, noise.Range(-0.5f, 0.5f));
            Osc one = new Osc(), two = new Osc(0.5f);
            var filter = new Filter();
            wave.Mix(Make(0.76f, t =>
            {
                float k = t / 0.76f, hz = 90f * Mathf.Pow(4.5f, k * k);
                return filter.Low(one.Saw(hz) + two.Saw(hz * 1.015f), 400f + 2600f * k) * k * k * 0.40f;
            }));
            return wave.Fade(0.002f, 0.02f).Room(0.5f, 0.12f).Level(0.8f);
        }

        /// <summary>Скриня відкрилася: клацання засува, шипіння пневматики й сяйливий акорд.</summary>
        public static Wave ChestOpen()
        {
            var noise = new Noise(440);
            var wave = new Wave(2.4f);
            wave.Mix(Metal(noise, 240f, 0.09f, 0.4f), 0f, 0.7f).Mix(Instruments.Boom(), 0f, 0.45f);
            var air = new Filter();
            wave.Mix(Make(0.7f, t => air.High(noise.White(), 2400f + 2500f * t) * Mathf.Clamp01(t / 0.01f) * Fall(t, 0.14f)), 0.01f, 0.30f);
            string[] notes = { "A3", "E4", "A4", "C#5", "E5", "B5" };
            for (int i = 0; i < notes.Length; i++)
            {
                float hz = Note.Pitched(Note.Parse(notes[i]));
                wave.Mix(Instruments.SuperSaw(hz, 0.75f, 1f, 0.03f, 0.9f).Low(3600f), 0.03f, 0.26f);
                wave.Mix(Instruments.Bell(hz * 2f, 0.6f, 0.8f), 0.06f + i * 0.055f, 0.24f, i * 0.24f - 0.6f);
            }
            return wave.Room(1.8f, 0.32f).Fade(0.0005f, 0.7f).Level(0.9f);
        }

        /// <summary>Броньовані стулки сходяться (0.22 с) і вдаряються.</summary>
        public static Wave DoorsClose()
        {
            var noise = new Noise(460);
            Osc motor = new Osc(), low = new Osc();
            Filter air = new Filter(), servo = new Filter(), dust = new Filter();
            Wave wave = Make(1.1f, t =>
            {
                float k = Mathf.Clamp01(t / 0.22f), slide = t < 0.22f ? k * k : 0f, s = t - 0.22f;
                return air.Band(noise.White(), 350f + 900f * k, 0.9f) * slide * 0.7f + servo.Band(motor.Saw(70f + 110f * k), 900f, 1.1f) * slide * 0.5f
                    + low.Sine(40f + 90f * Fall(s, 0.04f)) * Fall(s, 0.17f) * 0.7f + dust.Low(noise.White(), 900f + 6000f * Fall(s, 0.03f)) * Fall(s, 0.08f) * 1.2f;
            });
            wave.Mix(Metal(noise, 131f, 0.34f, 0.85f), 0.22f, 1f).Mix(Metal(noise, 247f, 0.22f, 0.6f), 0.226f, 0.8f);
            return wave.High(44f).Drive(1.6f).Bright(1400f, 0.5f).Fade(0.002f, 0.2f).Room(1.5f, 0.26f).Level(0.9f);
        }

        /// <summary>Стулки розходяться: пневматика видихає, приводи гудуть.</summary>
        public static Wave DoorsOpen()
        {
            var noise = new Noise(461);
            Osc motor = new Osc(), second = new Osc(0.3f), low = new Osc();
            Filter air = new Filter(), servo = new Filter(), wind = new Filter();
            Wave wave = Make(0.75f, t =>
            {
                float k = Mathf.Clamp01(t / 0.45f), slide = Mathf.Sin(k * Mathf.PI);
                return air.High(noise.White(), 2600f) * Fall(t, 0.09f) * 0.55f + servo.Band(motor.Saw(150f - 60f * k) + second.Saw(152f - 60f * k), 750f, 1f) * slide * 0.35f
                    + wind.Band(noise.White(), 420f, 0.8f) * slide * 0.7f + low.Sine(48f + 50f * Fall(t - 0.45f, 0.02f)) * Fall(t - 0.45f, 0.06f) * 0.7f;
            });
            return wave.Mix(Metal(noise, 210f, 0.06f, 0.25f), 0.45f, 0.25f).Fade(0.002f, 0.1f).Room(1f, 0.22f).Level(0.75f);
        }

        // ---------- Матч ----------

        /// <summary>Відлік 3-2-1.</summary>
        public static Wave Tick()
        {
            Osc one = new Osc(), two = new Osc(), low = new Osc();
            var filter = new Filter();
            return Make(0.35f, t => filter.Low(one.Square(440f, 0.4f), 900f + 3500f * Fall(t, 0.03f)) * Fall(t, 0.07f) * 0.45f + two.Sine(880f) * Fall(t, 0.09f) * 0.4f
                + low.Sine(62f + 110f * Fall(t, 0.025f)) * Fall(t, 0.09f)).Fade(0.001f, 0.08f).Room(1.1f, 0.24f).Level(0.85f);
        }

        /// <summary>«В бій!»</summary>
        public static Wave Go()
        {
            var wave = new Wave(1.3f);
            foreach (string name in new[] { "A3", "E4", "A4", "E5", "A5" })
                wave.Mix(Instruments.SuperSaw(Note.Pitched(Note.Parse(name)), 0.28f, 1f, 0.003f, 0.5f), 0f, 0.45f);
            wave.Low(t => 900f + 7000f * Fall(t, 0.25f));
            wave.Mix(Instruments.Boom(), 0f, 0.6f).Mix(Instruments.Crash(), 0f, 0.4f);
            return wave.Drive(1.3f).Room(1.6f, 0.26f).Fade(0.001f, 0.5f).Level(0.95f);
        }

        /// <summary>Тривога останньої хвилини: три пари тонів.</summary>
        public static Wave Alarm()
        {
            Osc one = new Osc(), two = new Osc(0.4f);
            var filter = new Filter();
            return Make(1.02f, t =>
            {
                float part = t % 0.34f, hz = part < 0.17f ? 622f : 466f, shape = Mathf.Clamp01(part % 0.17f / 0.004f) * Mathf.Clamp01((0.17f - part % 0.17f) / 0.02f);
                return filter.Low(one.Saw(hz) + two.Square(hz * 1.005f, 0.4f), 2600f) * shape;
            }).Fade(0.002f, 0.05f).Echo(0.17f, 0.3f, 0.2f).Room(1.3f, 0.28f).Level(0.8f);
        }

        // ---------- Трибуни й ангар ----------

        // Форманти — частоти, що відрізняють «а» від «о» та «е».
        private static readonly Vector2[] Vowels = { new Vector2(730f, 1090f), new Vector2(570f, 840f), new Vector2(530f, 1840f) };

        /// <summary>
        /// Один голос у натовпі: дзижчання зв'язок крізь два фільтри-форманти.
        /// from → to — як змінюється висота голосу, vowel — голосна.
        /// </summary>
        private static Wave Voice(Noise noise, float seconds, float from, float to, int vowel)
        {
            Osc cords = new Osc(noise.Range(0f, 0.99f)), wobble = new Osc(noise.Range(0f, 0.99f));
            Filter first = new Filter(), second = new Filter();
            Vector2 formant = Vowels[vowel] * noise.Range(0.92f, 1.15f);
            float rate = noise.Range(4.2f, 6.5f);
            return Make(seconds, t =>
            {
                float k = t / seconds, hz = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k * 2.2f)) * (1f + 0.02f * wobble.Sine(rate)) * (k > 0.7f ? 1f - (k - 0.7f) * 0.35f : 1f);
                float source = cords.Saw(hz) + noise.White() * 0.35f;
                return (first.Band(source, formant.x, 4f) + second.Band(source, formant.y, 5f) * 0.6f) * Rise(t, 0.07f) * Mathf.Clamp01((1f - k) / 0.35f);
            });
        }

        /// <summary>Гомін трибун (петля 12 с): десятки голосів і шум залу.</summary>
        public static Wave Crowd()
        {
            const float length = 12f;
            var noise = new Noise(500);
            var wave = new Wave(length + 4f);
            for (int i = 0; i < 150; i++)
            {
                float hz = noise.Range(105f, 270f);
                wave.Mix(Voice(noise, noise.Range(0.35f, 1.3f), hz, hz * noise.Range(0.85f, 1.2f), (int)noise.Range(0f, 2.99f)), noise.Range(0f, length), noise.Range(0.10f, 0.34f), noise.Range(-0.9f, 0.9f));
            }
            Noise a = new Noise(501), b = new Noise(502);
            Filter fa = new Filter(), fb = new Filter(), sa = new Filter(), sb = new Filter();
            Noise ma = new Noise(503), mb = new Noise(504);
            Wave bed = Stereo(length + 4f, t => new Vector2(
                fa.Band(a.Pink(), 620f, 0.45f) * (1f + 5f * sa.Low(ma.White(), 1.1f)), fb.Band(b.Pink(), 680f, 0.45f) * (1f + 5f * sb.Low(mb.White(), 1.1f))));
            wave.Mix(bed.Fade(0.5f, 3.4f), 0f, 0.55f);
            Wave hall = wave.Hall(2.6f, 3200f);
            return wave.Gain(0.35f).Mix(hall, 0f, 1f).Loop(Mathf.RoundToInt(length * Rate)).High(140f).Bright(1500f, 0.7f).Level(0.7f);
        }

        /// <summary>Трибуни вибухають радістю: голоси злітають угору, плескіт, свист.</summary>
        public static Wave Cheer(int seed)
        {
            var noise = new Noise(seed + 520);
            var wave = new Wave(3.4f);
            for (int i = 0; i < 95; i++)
            {
                float hz = noise.Range(150f, 390f), at = Mathf.Pow(noise.Range(0f, 1f), 2f) * 0.6f;
                wave.Mix(Voice(noise, noise.Range(1.1f, 2.7f), hz, hz * noise.Range(1.15f, 1.5f), (int)noise.Range(0f, 2.99f)), at, noise.Range(0.12f, 0.34f), noise.Range(-0.9f, 0.9f));
            }
            // Плескіт: тисяча коротких шумів.
            for (int i = 0; i < 420; i++)
            {
                float at = 0.15f + noise.Range(0f, 2.7f), hz = noise.Range(950f, 2600f);
                var hands = new Filter();
                wave.Mix(Make(0.03f, t => hands.Band(noise.White(), hz, 1.4f) * Fall(t, 0.005f)), at, noise.Range(0.5f, 1.5f) * (1f - at / 3.2f), noise.Range(-0.9f, 0.9f));
            }
            for (int i = 0; i < 3; i++)
            {
                var lips = new Osc();
                float from = noise.Range(1700f, 2100f), to = noise.Range(2500f, 3000f);
                wave.Mix(Make(0.55f, t => lips.Sine(Mathf.Lerp(from, to, Mathf.Sin(t / 0.55f * Mathf.PI))) * Mathf.Sin(t / 0.55f * Mathf.PI)), noise.Range(0.2f, 1.8f), 0.09f, noise.Range(-0.8f, 0.8f));
            }
            Wave hall = wave.Hall(2.4f, 6500f);
            return wave.Gain(0.45f).Mix(hall, 0f, 1f).High(160f).Bright(1500f, 1.1f).Fade(0.01f, 0.9f).Level(0.85f);
        }

        /// <summary>Трибуни зітхають: «о-о-о», що сповзає вниз.</summary>
        public static Wave Groan(int seed)
        {
            var noise = new Noise(seed + 540);
            var wave = new Wave(2.6f);
            for (int i = 0; i < 70; i++)
            {
                float hz = noise.Range(130f, 280f);
                wave.Mix(Voice(noise, noise.Range(1f, 1.9f), hz * 1.12f, hz * noise.Range(0.74f, 0.86f), 1), Mathf.Pow(noise.Range(0f, 1f), 2f) * 0.35f, noise.Range(0.12f, 0.34f), noise.Range(-0.9f, 0.9f));
            }
            Wave hall = wave.Hall(2.2f, 2800f);
            return wave.Gain(0.45f).Mix(hall, 0f, 1f).High(130f).Fade(0.01f, 0.8f).Level(0.75f);
        }

        /// <summary>Гул ангара (петля 12 с): трансформатор, вентиляція, далекий брязкіт і приводи.</summary>
        public static Wave Hangar()
        {
            const float length = 12f;
            var noise = new Noise(560);
            var far = new Wave(length + 4f);
            for (int i = 0; i < 5; i++) far.Mix(Metal(noise, noise.Range(150f, 520f), 0.16f, 0.8f), 0.6f + i * 2.3f + noise.Range(0f, 1.2f), noise.Range(0.12f, 0.3f), noise.Range(-0.8f, 0.8f));
            for (int i = 0; i < 4; i++)
            {
                var motor = new Osc();
                var servo = new Filter();
                float from = noise.Range(110f, 190f), to = from * noise.Range(1.3f, 1.9f);
                far.Mix(Make(1.1f, t => servo.Band(motor.Saw(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / 1.1f))), 900f, 1.2f) * Mathf.Sin(t / 1.1f * Mathf.PI)), 1.5f + i * 2.7f, 0.10f, noise.Range(-0.7f, 0.7f));
            }
            Wave wave = far.Hall(3f, 2600f);
            // Тони гулу вкладаються в петлю цілим числом коливань — шва не чути.
            Osc one = new Osc(), two = new Osc(), three = new Osc(), slow = new Osc();
            Noise a = new Noise(561), b = new Noise(562);
            Filter fa = new Filter(), fb = new Filter();
            wave.Mix(Stereo(length + 4f, t =>
            {
                float hum = one.Sine(50f) * 0.5f + two.Sine(100f) * 0.35f + three.Sine(150.25f) * 0.12f, wind = 0.75f + 0.25f * slow.Sine(0.25f);
                return new Vector2(hum * 0.10f + fa.Band(a.Pink(), 380f, 0.5f) * 0.20f * wind, hum * 0.10f + fb.Band(b.Pink(), 420f, 0.5f) * 0.20f * wind);
            }).Fade(0.5f, 3.4f));
            return wave.Loop(Mathf.RoundToInt(length * Rate)).Level(0.6f);
        }

        /// <summary>Зварювання: тріск дуги з частотою мережі.</summary>
        public static Wave Weld(int seed)
        {
            var noise = new Noise(seed + 580);
            Osc mains = new Osc(), buzz = new Osc();
            Filter air = new Filter(), body = new Filter();
            float gate = 1f;
            return Make(0.45f, t =>
            {
                if (noise.White() > 0.997f) gate = noise.Range(0.15f, 1f);
                float arc = 0.55f + 0.45f * mains.Square(100f, 0.6f);
                return (air.Band(noise.White(), 4600f, 0.7f) + body.Band(buzz.Saw(100f), 1300f, 0.8f) * 0.5f) * arc * gate;
            }).Fade(0.01f, 0.08f).Room(1.2f, 0.25f).Level(0.7f);
        }
    }
}
