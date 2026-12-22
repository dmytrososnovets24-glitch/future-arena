using UnityEngine;
using static ArcaneTowers.EditorTools.Wave;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Інструменти музики: барабани, бас, синтезатори. Кожен повертає одну ноту — hz (висота), seconds (тривалість),
    /// force (сила удару від 0 до 1: сильніша нота не лише гучніша, а й яскравіша).
    /// </summary>
    internal static class Instruments
    {
        // ---------- Барабани ----------

        /// <summary>Бочка: чистий тон, що за мить падає з «клацання» до низького гулу.</summary>
        public static Wave Kick()
        {
            var body = new Osc();
            var noise = new Noise(1);
            var snap = new Filter();
            return Make(0.44f, t =>
            {
                float tone = body.Sine(52f + 125f * Fall(t, 0.028f) + 900f * Fall(t, 0.0045f)) * Fall(t, 0.125f);
                return tone * 1.25f + snap.High(noise.White(), 2600f) * Fall(t, 0.004f) * 0.45f;
            }).Drive(1.7f).Fade(0.0005f, 0.08f).Level(1f);
        }

        /// <summary>Плескіт: три короткі шуми поспіль і хвіст; канали різні, тому звук широкий.</summary>
        public static Wave Clap()
        {
            Noise a = new Noise(2), b = new Noise(3);
            Filter fa = new Filter(), fb = new Filter(), ga = new Filter(), gb = new Filter();
            var body = new Osc();
            return Stereo(0.42f, t =>
            {
                float hands = Fall(t, 0.004f) + Fall(t - 0.011f, 0.004f) + Fall(t - 0.023f, 0.005f) + 0.75f * Fall(t - 0.033f, 0.070f);
                float drum = body.Sine(178f + 90f * Fall(t, 0.012f)) * Fall(t, 0.055f) * 0.55f;
                float left = a.White(), right = b.White();
                return new Vector2(
                    (fa.Band(left, 1350f, 0.8f) * 1.5f + ga.High(left, 4200f) * 0.35f) * hands + drum,
                    (fb.Band(right, 1500f, 0.8f) * 1.5f + gb.High(right, 4400f) * 0.35f) * hands + drum);
            }).Drive(1.5f).Fade(0f, 0.05f).Level(1f);
        }

        /// <summary>Малий барабан для дробу перед кульмінацією.</summary>
        public static Wave Snare()
        {
            var noise = new Noise(4);
            Osc low = new Osc(), high = new Osc();
            var filter = new Filter();
            return Make(0.24f, t => low.Sine(188f + 60f * Fall(t, 0.01f)) * Fall(t, 0.05f) * 0.7f + high.Sine(331f) * Fall(t, 0.03f) * 0.35f
                + filter.High(noise.White(), 1500f) * Fall(t, 0.065f) * 0.8f).Drive(1.6f).Fade(0f, 0.04f).Level(1f);
        }

        // Частоти шести «металевих» генераторів: негармонійна суміш звучить як тарілка.
        private static readonly float[] Metal = { 2053f, 3044f, 3696f, 5227f, 5400f, 8000f };

        /// <summary>Тарілочки: суміш металу й шуму вище 7 кГц. fall — як довго дзвенять.</summary>
        public static Wave Hat(float fall, int seed = 5)
        {
            Noise a = new Noise(seed), b = new Noise(seed + 40);
            Filter fa = new Filter(), fb = new Filter();
            var metal = new Osc[Metal.Length];
            for (int i = 0; i < metal.Length; i++) metal[i] = new Osc(i * 0.17f);
            return Stereo(fall * 5f + 0.02f, t =>
            {
                float ring = 0f;
                for (int i = 0; i < metal.Length; i++) ring += metal[i].Square(Metal[i]);
                float shape = Fall(t, fall);
                return new Vector2(fa.High(a.White() * 0.75f + ring * 0.09f, 7600f, 0.8f) * shape, fb.High(b.White() * 0.75f + ring * 0.09f, 7900f, 0.8f) * shape);
            }).Fade(0.0006f, 0.01f).Level(1f);
        }

        public static Wave Crash()
        {
            Noise a = new Noise(8), b = new Noise(9);
            Filter fa = new Filter(), fb = new Filter();
            return Stereo(2.6f, t =>
            {
                float shape = 0.35f * Fall(t, 0.06f) + 0.65f * Fall(t, 0.62f), hz = 2600f + 2600f * Fall(t, 0.5f);
                return new Vector2(fa.High(a.White(), hz) * shape, fb.High(b.White(), hz) * shape);
            }).Fade(0.001f, 0.4f).Level(1f);
        }

        /// <summary>Том — низький електронний барабан певної висоти.</summary>
        public static Wave Tom(float hz)
        {
            var body = new Osc();
            var noise = new Noise(10);
            var filter = new Filter();
            return Make(0.40f, t => body.Sine(hz * (1f + 0.9f * Fall(t, 0.035f))) * Fall(t, 0.11f) + filter.Band(noise.White(), hz * 7f, 0.8f) * Fall(t, 0.02f) * 0.35f)
                .Drive(1.6f).Fade(0.0005f, 0.06f).Level(1f);
        }

        /// <summary>Глибокий удар на початку частини.</summary>
        public static Wave Boom()
        {
            var body = new Osc();
            var noise = new Noise(11);
            var filter = new Filter();
            return Make(1.8f, t => body.Sine(46f + 70f * Fall(t, 0.10f)) * Fall(t, 0.32f) * 0.8f + filter.Low(noise.White(), 260f + 3400f * Fall(t, 0.09f)) * Fall(t, 0.26f))
                .High(40f).Drive(1.6f).Fade(0.001f, 0.4f).Level(1f);
        }

        /// <summary>Наростання перед кульмінацією: шум, у якого фільтр повзе вгору, і тон, що підіймається на дві октави.</summary>
        public static Wave Riser(float seconds)
        {
            Noise a = new Noise(12), b = new Noise(13);
            Filter fa = new Filter(), fb = new Filter(), ft = new Filter();
            Osc one = new Osc(), two = new Osc(0.4f);
            return Stereo(seconds, t =>
            {
                float k = t / seconds, power = k * k, hz = 320f * Mathf.Pow(26f, k), tone = 110f * Mathf.Pow(4f, k);
                float saw = ft.Low(one.Saw(tone) + two.Saw(tone * 1.008f), 500f + 5000f * k) * 0.22f * power;
                return new Vector2(fa.Band(a.White(), hz, 1.4f) * power + saw, fb.Band(b.White(), hz * 1.04f, 1.4f) * power + saw);
            }).Fade(0.02f, 0.015f).Level(1f);
        }

        // ---------- Бас ----------

        /// <summary>Бас: дві розстроєні пилки крізь фільтр, що швидко закривається («м'яв»), і чистий тон знизу.</summary>
        public static Wave Bass(float hz, float seconds, float force)
        {
            Osc one = new Osc(), two = new Osc(0.31f), wide = new Osc(0.6f), sub = new Osc();
            Filter first = new Filter(), second = new Filter();
            float length = seconds + 0.03f;
            return Make(length, t =>
            {
                float tone = one.Saw(hz) * 0.5f + two.Saw(hz * 1.007f) * 0.4f + wide.Square(hz * 0.998f, 0.35f) * 0.22f;
                float cut = 230f + (600f + 2300f * force) * Fall(t, 0.08f) + 240f * force;
                tone = second.Low(first.Low(tone, cut, 1.5f), cut * 1.4f, 0.7f);
                float shape = Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((length - t) / 0.03f);
                return (tone + sub.Sine(hz) * 0.30f) * shape * (0.55f + 0.45f * force);
            }).Drive(2.2f);
        }

        /// <summary>Глибокий м'який бас для меню.</summary>
        public static Wave Sub(float hz, float seconds, float force)
        {
            Osc one = new Osc(), two = new Osc();
            var filter = new Filter();
            float length = seconds + 0.12f;
            return Make(length, t => (one.Sine(hz) + filter.Low(two.Saw(hz * 2f), 260f + 300f * Fall(t, 0.2f)) * 0.35f)
                * Rise(t, 0.02f) * Mathf.Clamp01((length - t) / 0.12f) * force);
        }

        // ---------- Синтезатори ----------

        /// <summary>Короткий щипок для арпеджіо; канали ледь розстроєні — звук розлітається вшир.</summary>
        public static Wave Pluck(float hz, float seconds, float force)
        {
            Osc a1 = new Osc(), a2 = new Osc(0.5f), b1 = new Osc(0.13f), b2 = new Osc(0.71f);
            Filter fa = new Filter(), fb = new Filter();
            float ring = 0.13f + seconds * 0.35f;
            return Stereo(ring * 3.2f, t =>
            {
                float cut = 420f + (1500f + 4200f * force) * Fall(t, 0.055f + 0.05f * force);
                float shape = Mathf.Clamp01(t / 0.002f) * Fall(t, ring) * (0.35f + 0.65f * force);
                float left = a1.Saw(hz * 1.0035f) * 0.6f + a2.Square(hz * 0.9985f, 0.3f) * 0.5f, right = b1.Saw(hz * 0.9965f) * 0.6f + b2.Square(hz * 1.0015f, 0.3f) * 0.5f;
                return new Vector2(fa.Low(left, cut, 1.3f), fb.Low(right, cut, 1.3f)) * shape;
            }).Fade(0f, 0.03f);
        }

        // Розстроєння семи пилок (частки півтону) — класичний «супертон» електронної музики.
        private static readonly float[] Detune = { 0f, -0.21f, 0.20f, -0.12f, 0.13f, -0.045f, 0.05f };

        /// <summary>Сім пилок одночасно: широкий хор синтезаторів для акордів.</summary>
        public static Wave SuperSaw(float hz, float seconds, float force, float attack, float release)
        {
            var voices = new Osc[7];
            var tune = new float[7];
            for (int i = 0; i < 7; i++)
            {
                voices[i] = new Osc((i * 0.377f + hz * 0.013f) % 1f);
                tune[i] = hz * Mathf.Pow(2f, Detune[i] / 12f);
            }
            float length = seconds + release;
            return Stereo(length, t =>
            {
                float left = 0f, right = 0f;
                for (int i = 0; i < 7; i++)
                {
                    float v = voices[i].Saw(tune[i]);
                    float side = i == 0 ? 0.5f : i % 2 == 0 ? 0.85f : 0.15f;
                    left += v * (1f - side);
                    right += v * side;
                }
                float shape = Rise(t, attack) * (t < seconds ? 1f : Fall(t - seconds, release * 0.3f)) * force;
                return new Vector2(left, right) * (shape * 0.3f);
            }).Fade(0f, 0.02f);
        }

        /// <summary>Дзвіночок: один тон змінює частоту іншого (FM), і той дає скляний призвук.</summary>
        public static Wave Bell(float hz, float seconds, float force)
        {
            Osc one = new Osc(), two = new Osc(), mod = new Osc(), high = new Osc();
            float ring = Mathf.Clamp(seconds * 0.9f, 0.35f, 1.4f);
            return Stereo(ring * 3.6f, t =>
            {
                float bend = mod.Sine(hz * 3.5f) * hz * (0.6f + 1.8f * force) * Fall(t, 0.10f);
                float shape = Mathf.Clamp01(t / 0.003f) * Fall(t, ring) * (0.3f + 0.7f * force), ping = high.Sine(hz * 4f) * Fall(t, 0.09f) * 0.16f;
                return new Vector2(one.Sine(hz * 1.0015f + bend) + ping, two.Sine(hz * 0.9985f + bend) + ping) * shape;
            }).Fade(0f, 0.05f);
        }

        /// <summary>
        /// Голос мелодії: ноти зливаються — висота плавно переїжджає з однієї на іншу, а на довгих нотах тремтить.
        /// notes — уся мелодія одразу, бо кожна нота залежить від попередньої.
        /// </summary>
        public static Wave Lead(Note[] notes, float step, float length, float bright)
        {
            Osc a = new Osc(), b = new Osc(0.4f), c = new Osc(0.7f), under = new Osc(0.2f), wobble = new Osc();
            Filter fa = new Filter(), fb = new Filter();
            int index = -1;
            float hz = 440f, level = 0f;
            return Stereo(length, t =>
            {
                while (index + 1 < notes.Length && t >= notes[index + 1].Start * step)
                {
                    index++;
                    if (level < 0.02f) hz = notes[index].Hertz; // після паузи нота починається рівно
                }
                if (index < 0) return Vector2.zero;
                Note note = notes[index];
                float since = t - note.Start * step;
                bool held = since < note.Length * step * 0.93f;
                hz += (note.Hertz - hz) * (1f - Mathf.Exp(-Step / 0.016f));
                level += ((held ? 1f : 0f) - level) * (1f - Mathf.Exp(-Step / (held ? 0.006f : 0.045f)));
                float vibrato = 1f + wobble.Sine(5.6f) * 0.0055f * Mathf.Clamp01((since - 0.22f) / 0.25f), tone = hz * vibrato;

                float middle = c.Saw(tone) * 0.45f + under.Square(tone * 0.5f, 0.42f) * 0.34f;
                float cut = bright * (0.62f + 0.75f * Fall(since, 0.14f)) + tone;
                return new Vector2(fa.Low(a.Saw(tone * 1.0045f) * 0.5f + middle, cut, 1.05f), fb.Low(b.Saw(tone * 0.9955f) * 0.5f + middle, cut, 1.05f)) * (level * note.Force);
            });
        }

        /// <summary>Сирена тривоги: тон повільно ходить угору-вниз.</summary>
        public static Wave Siren(float seconds, float low, float high, float period)
        {
            Osc one = new Osc(), two = new Osc(0.3f);
            var filter = new Filter();
            return Make(seconds, t =>
            {
                float k = 0.5f - 0.5f * Mathf.Cos(t / period * 6.2832f), hz = Mathf.Lerp(low, high, k);
                return filter.Band(one.Saw(hz) + two.Square(hz * 1.004f, 0.4f) * 0.6f, 900f + 900f * k, 0.8f);
            }).Fade(0.05f, 0.2f).Level(1f);
        }
    }
}
