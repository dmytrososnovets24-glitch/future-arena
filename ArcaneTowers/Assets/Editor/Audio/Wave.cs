using System;
using System.IO;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Звуковий відрізок: лівий і правий канали, 44 100 чисел від −1 до 1 на секунду. З таких відрізків складено
    /// все, що чути в грі, — від клацання кнопки до музики. Готових записів немає, лише формули.
    /// </summary>
    public sealed class Wave
    {
        public const int Rate = 44100;
        public const float Step = 1f / Rate;

        public readonly float[] L, R;

        public int Length => L.Length;
        public float Seconds => L.Length * Step;

        public Wave(int samples)
        {
            L = new float[samples];
            R = new float[samples];
        }

        public Wave(float seconds) : this(Mathf.CeilToInt(seconds * Rate)) { }

        /// <summary>Заповнити відрізок формулою: час у секундах → рівень сигналу.</summary>
        public static Wave Make(float seconds, Func<float, float> shape)
        {
            var wave = new Wave(seconds);
            for (int i = 0; i < wave.Length; i++) wave.L[i] = wave.R[i] = shape(i * Step);
            return wave;
        }

        /// <summary>Те саме, але формула рахує канали окремо: так звук стає широким.</summary>
        public static Wave Stereo(float seconds, Func<float, Vector2> shape)
        {
            var wave = new Wave(seconds);
            for (int i = 0; i < wave.Length; i++)
            {
                Vector2 value = shape(i * Step);
                wave.L[i] = value.x;
                wave.R[i] = value.y;
            }
            return wave;
        }

        /// <summary>Згасання: 1 на початку, у 2.7 раза тихіше за кожні fall секунд.</summary>
        public static float Fall(float t, float fall) => t < 0f ? 0f : Mathf.Exp(-t / fall);

        /// <summary>Плавний підйом від 0 до 1 за rise секунд.</summary>
        public static float Rise(float t, float rise) => Mathf.SmoothStep(0f, 1f, t / rise);

        // ---------- Зведення ----------

        /// <summary>Накласти інший звук із моменту at. pan: −1 — ліворуч, 1 — праворуч.</summary>
        public Wave Mix(Wave other, float at = 0f, float gain = 1f, float pan = 0f) => MixAt(other, Mathf.RoundToInt(at * Rate), gain, pan);

        public Wave MixAt(Wave other, int offset, float gain, float pan = 0f)
        {
            float left = gain * Mathf.Min(1f, 1f - pan), right = gain * Mathf.Min(1f, 1f + pan);
            int from = Mathf.Max(0, -offset), to = Mathf.Min(other.Length, Length - offset);
            for (int i = from; i < to; i++)
            {
                L[offset + i] += other.L[i] * left;
                R[offset + i] += other.R[i] * right;
            }
            return this;
        }

        public Wave Gain(float gain)
        {
            for (int i = 0; i < Length; i++) { L[i] *= gain; R[i] *= gain; }
            return this;
        }

        /// <summary>Гучність за формулою від часу: наростання, стихання, «дихання» під барабан.</summary>
        public Wave Shape(Func<float, float> gain)
        {
            for (int i = 0; i < Length; i++)
            {
                float g = gain(i * Step);
                L[i] *= g;
                R[i] *= g;
            }
            return this;
        }

        /// <summary>М'який початок і кінець, щоб звук не клацав.</summary>
        public Wave Fade(float start, float end)
        {
            float total = Seconds;
            return Shape(t => Mathf.Clamp01(t / Mathf.Max(start, 0.0001f)) * Mathf.Clamp01((total - t) / Mathf.Max(end, 0.0001f)));
        }

        /// <summary>Обрізати до seconds із плавним стиханням наприкінці.</summary>
        public Wave Cut(float seconds, float fade) => new Wave(seconds).Mix(this).Fade(0f, fade);

        public Wave Longer(float seconds)
        {
            var result = new Wave(Length + Mathf.CeilToInt(seconds * Rate));
            return result.MixAt(this, 0, 1f);
        }

        /// <summary>Хвіст петлі (відлуння останніх нот) переноситься на її початок — і повтор не чути.</summary>
        public Wave Loop(int samples)
        {
            var result = new Wave(samples);
            for (int i = 0; i < Length; i++)
            {
                result.L[i % samples] += L[i];
                result.R[i % samples] += R[i];
            }
            return result;
        }

        // ---------- Обробка ----------

        /// <summary>Перевантаження: гучні місця м'яко «заокруглюються», звук стає щільнішим і злішим.</summary>
        public Wave Drive(float amount)
        {
            float back = 1f / (float)Math.Tanh(amount);
            for (int i = 0; i < Length; i++)
            {
                L[i] = (float)Math.Tanh(L[i] * amount) * back;
                R[i] = (float)Math.Tanh(R[i] * amount) * back;
            }
            return this;
        }

        public Wave Low(float hz, float q = 0.7f) => Low(t => hz, q);

        /// <summary>Зрізати все, що вище за hz; частота може змінюватися з часом — фільтр «відкривається».</summary>
        public Wave Low(Func<float, float> hz, float q = 0.7f)
        {
            Filter left = new Filter(), right = new Filter();
            float cutoff = 0f;
            for (int i = 0; i < Length; i++)
            {
                if ((i & 31) == 0) cutoff = hz(i * Step);
                L[i] = left.Low(L[i], cutoff, q);
                R[i] = right.Low(R[i], cutoff, q);
            }
            return this;
        }

        /// <summary>Зрізати все, що нижче за hz.</summary>
        public Wave High(float hz, float q = 0.7f)
        {
            Filter left = new Filter(), right = new Filter();
            for (int i = 0; i < Length; i++)
            {
                L[i] = left.High(L[i], hz, q);
                R[i] = right.High(R[i], hz, q);
            }
            return this;
        }

        /// <summary>Додати яскравості: усе, що вище за hz, стає гучнішим.</summary>
        public Wave Bright(float hz, float amount)
        {
            Filter left = new Filter(), right = new Filter();
            for (int i = 0; i < Length; i++)
            {
                L[i] += left.High(L[i], hz, 0.6f) * amount;
                R[i] += right.High(R[i], hz, 0.6f) * amount;
            }
            return this;
        }

        /// <summary>Луна, що перелітає з вуха у вухо.</summary>
        public Wave Echo(float seconds, float feedback, float wet, float tone = 4200f)
        {
            int delay = Mathf.RoundToInt(seconds * Rate);
            float[] a = new float[delay], b = new float[delay];
            Filter fa = new Filter(), fb = new Filter(), ha = new Filter(), hb = new Filter();
            for (int i = 0, p = 0; i < Length; i++)
            {
                float left = a[p], right = b[p];
                // Кожне повторення глухіше за попереднє й переходить в інший канал.
                a[p] = ha.High(fa.Low((L[i] + R[i]) * 0.5f + right * feedback, tone, 0.6f), 220f, 0.6f);
                b[p] = hb.High(fb.Low(left * feedback, tone, 0.6f), 220f, 0.6f);
                L[i] += left * wet;
                R[i] += right * wet;
                if (++p == delay) p = 0;
            }
            return this;
        }

        // Довжини восьми «стін» залу; взаємно прості, щоб відлуння не дзвеніло на одній ноті.
        private static readonly int[] Walls = { 1433, 1601, 1867, 2053, 2251, 2399, 2617, 2797 };
        private static readonly int[] Mirrors = { 211, 163, 557, 409 };

        /// <summary>
        /// Відлуння великого залу: звук кружляє вісьмома лініями затримки, на кожному колі тихішає й глухне.
        /// Повертає лише відлуння; seconds — за скільки воно стихне в тисячу разів.
        /// </summary>
        public Wave Hall(float seconds, float tone = 5200f, float start = 0.012f)
        {
            var result = new Wave(Length);
            int count = Walls.Length, first = Mathf.RoundToInt(start * Rate);
            var lines = new float[count][];
            var place = new int[count];
            var keep = new float[count];
            var soft = new float[count];
            for (int k = 0; k < count; k++)
            {
                lines[k] = new float[Walls[k] + 32];
                keep[k] = Mathf.Pow(10f, -3f * Walls[k] / (seconds * Rate));
            }
            float damp = 1f - Mathf.Exp(-2f * Mathf.PI * tone * Step);
            Mirror[] ml = Array.ConvertAll(Mirrors, m => new Mirror(m)), mr = Array.ConvertAll(Mirrors, m => new Mirror(m + 23));
            Filter hl = new Filter(), hr = new Filter();
            var read = new float[count];

            for (int i = 0; i < Length; i++)
            {
                float inL = i >= first ? hl.High(L[i - first], 170f, 0.6f) : 0f, inR = i >= first ? hr.High(R[i - first], 170f, 0.6f) : 0f;
                foreach (Mirror m in ml) inL = m.Pass(inL);
                foreach (Mirror m in mr) inR = m.Pass(inR);

                float sum = 0f;
                for (int k = 0; k < count; k++)
                {
                    float[] line = lines[k];
                    // Довжина ледь «дихає» — без цього зал звучить металево.
                    float shift = 12f + 9f * Mathf.Sin(i * Step * (0.6f + k * 0.13f) * 6.2832f + k);
                    float at = place[k] - Walls[k] - shift + line.Length * 2;
                    int whole = (int)at;
                    float part = at - whole;
                    float value = line[whole % line.Length] * (1f - part) + line[(whole + 1) % line.Length] * part;
                    soft[k] += (value - soft[k]) * damp;
                    read[k] = soft[k];
                    sum += soft[k];
                }
                sum *= 2f / count;
                for (int k = 0; k < count; k++)
                {
                    lines[k][place[k]] = (read[k] - sum) * keep[k] + (k % 2 == 0 ? inL : inR);
                    if (++place[k] == lines[k].Length) place[k] = 0;
                }
                result.L[i] = (read[0] - read[2] + read[4] - read[6]) * 0.4f;
                result.R[i] = (read[1] - read[3] + read[5] - read[7]) * 0.4f;
            }
            return result;
        }

        /// <summary>Поставити звук у зал: додати відлуння й місце для його хвоста.</summary>
        public Wave Room(float seconds, float wet, float tone = 5200f)
        {
            Wave longer = Longer(seconds * 0.8f);
            return longer.Mix(longer.Hall(seconds, tone), 0f, wet);
        }

        // ---------- Рівень ----------

        public float Peak()
        {
            float peak = 0f;
            for (int i = 0; i < Length; i++) peak = Mathf.Max(peak, Mathf.Max(Mathf.Abs(L[i]), Mathf.Abs(R[i])));
            return peak;
        }

        /// <summary>Підігнати найгучнішу мить до заданого рівня.</summary>
        public Wave Level(float peak = 0.9f)
        {
            float now = Peak();
            return now > 0f ? Gain(peak / now) : this;
        }

        /// <summary>
        /// Гучність так, як її чує людина (LUFS): низькі частоти важать менше, тихі місця не рахуються.
        /// За нею зводяться інструменти — у кожного свій рівень.
        /// </summary>
        public float Loudness()
        {
            Filter sl = new Filter(), sr = new Filter(), hl = new Filter(), hr = new Filter();
            const int block = Rate * 4 / 10;
            var power = new float[Length / block + 1];
            for (int i = 0; i < Length; i++)
            {
                float left = L[i] + 0.58f * sl.High(L[i], 1700f, 0.7f), right = R[i] + 0.58f * sr.High(R[i], 1700f, 0.7f);
                left = hl.High(left, 38f, 0.5f);
                right = hr.High(right, 38f, 0.5f);
                power[i / block] += (left * left + right * right) / block;
            }
            float gate = 1e-7f;
            for (int pass = 0; pass < 2; pass++)
            {
                float sum = 0f;
                int count = 0;
                foreach (float p in power) if (p > gate) { sum += p; count++; }
                if (count == 0) return -99f;
                if (pass == 1) return -0.691f + 10f * Mathf.Log10(sum / count);
                gate = sum / count * 0.1f;
            }
            return -99f;
        }

        /// <summary>Підігнати гучність до заданої (у децибелах, від −40 — ледь чутно до −10 — дуже гучно).</summary>
        public Wave Loud(float lufs) => Gain(Mathf.Pow(10f, (lufs - Loudness()) / 20f));

        /// <summary>
        /// Обмежувач: за мить до піка плавно стишує звук, щоб він не вийшов за межу й не захрипів.
        /// Рахує по колу, тож шов петлі лишається рівним.
        /// </summary>
        public Wave Limit(float ceiling = 0.89f)
        {
            const int window = 700; // 16 мс до піка й після нього
            int n = Length;
            var need = new float[n];
            for (int i = 0; i < n; i++)
            {
                float peak = Mathf.Max(Mathf.Abs(L[i]), Mathf.Abs(R[i]));
                need[i] = peak > ceiling ? ceiling / peak : 1f;
            }
            // Найменше значення у вікні (черга індексів), а потім середнє — виходить гладка крива гучності.
            var least = new float[n];
            var queue = new int[n + 4 * window];
            int head = 0, tail = 0;
            for (int i = -window; i < n + window; i++)
            {
                float value = need[(i + n) % n];
                while (tail > head && need[(queue[tail - 1] + n) % n] >= value) tail--;
                queue[tail++] = i;
                int center = i - window;
                if (center < 0) continue;
                while (queue[head] < center - window) head++;
                if (center < n) least[center] = need[(queue[head] + n) % n];
            }
            double sum = 0;
            for (int i = -window; i <= window; i++) sum += least[(i + n) % n];
            for (int i = 0; i < n; i++)
            {
                float gain = (float)(sum / (2 * window + 1));
                L[i] *= gain;
                R[i] *= gain;
                sum += least[(i + window + 1) % n] - least[(i - window + n) % n];
            }
            return this;
        }

        /// <summary>Записати у файл WAV (16 біт). Один канал — удвічі менший файл, для коротких звуків досить.</summary>
        public void Save(string path, bool mono)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            int channels = mono ? 1 : 2, bytes = Length * channels * 2;
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write(0x46464952); // "RIFF"
            writer.Write(36 + bytes);
            writer.Write(0x45564157); // "WAVE"
            writer.Write(0x20746d66); // "fmt "
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels);
            writer.Write(Rate);
            writer.Write(Rate * channels * 2);
            writer.Write((short)(channels * 2));
            writer.Write((short)16);
            writer.Write(0x61746164); // "data"
            writer.Write(bytes);
            for (int i = 0; i < Length; i++)
            {
                writer.Write(Sample(mono ? (L[i] + R[i]) * 0.5f : L[i]));
                if (!mono) writer.Write(Sample(R[i]));
            }
        }

        private static short Sample(float value) => (short)Mathf.Clamp(Mathf.RoundToInt(value * 32767f), -32768, 32767);
    }

    /// <summary>Генератор тону: пам'ятає фазу, тож висоту можна міняти на ходу без клацань.</summary>
    public sealed class Osc
    {
        private float phase;

        public Osc(float phase = 0f) => this.phase = phase;

        private float Next(float hz)
        {
            phase += hz * Wave.Step;
            if (phase >= 1f) phase -= 1f;
            else if (phase < 0f) phase += 1f;
            return phase;
        }

        /// <summary>Чистий тон.</summary>
        public float Sine(float hz) => Mathf.Sin(Next(hz) * 6.2831853f);

        /// <summary>Пилка — яскравий «синтезаторний» тон з усіма обертонами.</summary>
        public float Saw(float hz)
        {
            float p = Next(hz);
            return 2f * p - 1f - Corner(p, Mathf.Abs(hz) * Wave.Step);
        }

        /// <summary>Прямокутна хвиля — порожнистий «ігровий» тон; width — частка верхньої полиці.</summary>
        public float Square(float hz, float width = 0.5f)
        {
            float p = Next(hz), step = Mathf.Abs(hz) * Wave.Step, other = p - width;
            if (other < 0f) other += 1f;
            return (p < width ? 1f : -1f) + Corner(p, step) - Corner(other, step) + 1f - 2f * width;
        }

        /// <summary>Згладжує стрибок хвилі (PolyBLEP): без цього високі ноти брязкають.</summary>
        private static float Corner(float p, float step)
        {
            if (p < step)
            {
                p /= step;
                return p + p - p * p - 1f;
            }
            if (p > 1f - step)
            {
                p = (p - 1f) / step;
                return p * p + p + p + 1f;
            }
            return 0f;
        }
    }

    /// <summary>Фільтр: пропускає низькі, середні або високі частоти; q — наскільки він «підспівує» на межі.</summary>
    public sealed class Filter
    {
        private float one, two, hzNow = -1f, qNow, a1, a2, a3, k;

        private void Run(float x, float hz, float q, out float low, out float band, out float high)
        {
            if (hz != hzNow || q != qNow)
            {
                hzNow = hz;
                qNow = q;
                float g = Mathf.Tan(Mathf.PI * Mathf.Clamp(hz, 10f, 20000f) * Wave.Step);
                k = 1f / q;
                a1 = 1f / (1f + g * (g + k));
                a2 = g * a1;
                a3 = g * a2;
            }
            float v3 = x - two, v1 = a1 * one + a2 * v3, v2 = two + a2 * one + a3 * v3;
            one = 2f * v1 - one;
            two = 2f * v2 - two;
            low = v2;
            band = v1 * k;
            high = x - k * v1 - v2;
        }

        public float Low(float x, float hz, float q = 0.7f)
        {
            Run(x, hz, q, out float low, out _, out _);
            return low;
        }

        public float Band(float x, float hz, float q = 1f)
        {
            Run(x, hz, q, out _, out float band, out _);
            return band;
        }

        public float High(float x, float hz, float q = 0.7f)
        {
            Run(x, hz, q, out _, out _, out float high);
            return high;
        }
    }

    /// <summary>Дзеркало для відлуння: розсипає різкий звук на безліч дрібних відбитків.</summary>
    public sealed class Mirror
    {
        private readonly float[] line;
        private int place;

        public Mirror(int length) => line = new float[length];

        public float Pass(float x)
        {
            float old = line[place];
            float value = x + old * 0.62f;
            line[place] = value;
            if (++place == line.Length) place = 0;
            return old - value * 0.62f;
        }
    }

    /// <summary>Шум і випадкові числа зі сталим зерном: повторне створення дає точно той самий звук.</summary>
    public sealed class Noise
    {
        private uint state;
        private float low0, low1, low2;

        public Noise(int seed) => state = (uint)(seed * 7919 + 104729) | 1u;

        /// <summary>Білий шум — «шшш».</summary>
        public float White()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state * (2f / uint.MaxValue) - 1f;
        }

        /// <summary>Рожевий шум — м'якший, як водоспад: низьких частот більше.</summary>
        public float Pink()
        {
            float white = White();
            low0 = 0.99765f * low0 + white * 0.0990460f;
            low1 = 0.96300f * low1 + white * 0.2965164f;
            low2 = 0.57000f * low2 + white * 1.0526913f;
            return (low0 + low1 + low2 + white * 0.1848f) * 0.25f;
        }

        public float Range(float from, float to) => Mathf.Lerp(from, to, White() * 0.5f + 0.5f);
    }
}
