using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace ArcaneTowers.EditorTools
{
    /// <summary>Нота: коли починається і скільки звучить (у шістнадцятих), висота (номер MIDI: 69 — ля першої октави), сила.</summary>
    internal struct Note
    {
        public float Start, Length, Force;
        public int Pitch;

        public float Hertz => Pitched(Pitch);
        public static float Pitched(int pitch) => 440f * Mathf.Pow(2f, (pitch - 69) / 12f);

        private static readonly Dictionary<char, int> Names = new Dictionary<char, int>
            { ['C'] = 0, ['D'] = 2, ['E'] = 4, ['F'] = 5, ['G'] = 7, ['A'] = 9, ['B'] = 11 };

        /// <summary>«A4» → 69, «C#5» → 73, «Bb3» → 58.</summary>
        public static int Parse(string name)
        {
            int sign = name[1] == '#' ? 1 : name[1] == 'b' ? -1 : 0;
            return Names[name[0]] + sign + 12 * (int.Parse(name.Substring(sign == 0 ? 1 : 2)) + 1);
        }

        /// <summary>Прочитати мелодію: «E5:3 A5:3 -:2 |» — нота й тривалість у шістнадцятих, «-» — пауза, «|» — кінець такту.</summary>
        public static Note[] Read(string text, float force = 1f)
        {
            var notes = new List<Note>();
            float at = 0f;
            foreach (string word in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (word == "|")
                {
                    if (at % 16f != 0f) throw new Exception($"Такт не дорівнює 16 шістнадцятим: {at} у «{text}»");
                    continue;
                }
                string[] parts = word.Split(':');
                float length = float.Parse(parts[1]);
                if (parts[0] != "-") notes.Add(new Note { Start = at, Length = length, Pitch = Parse(parts[0]), Force = force });
                at += length;
            }
            return notes.ToArray();
        }
    }

    /// <summary>
    /// Музична п'єса: доріжки інструментів, спільне відлуння залу й «дихання» — усе ледь стихає під кожен удар бочки.
    /// Доріжки рахуються паралельно, зводяться за гучністю і замикаються в безшовну петлю.
    /// </summary>
    internal sealed class Song
    {
        /// <summary>Акорди: ноти, з яких беруть звуки і синтезатори, і арпеджіо; перша — бас.</summary>
        private static readonly Dictionary<string, string> Chords = new Dictionary<string, string>
        {
            ["Am"] = "A1 A3 C4 E4", ["F"] = "F1 A3 C4 F4", ["C"] = "C2 G3 C4 E4", ["G"] = "G1 G3 B3 D4", ["Dm"] = "D2 A3 D4 F4",
            ["E"] = "E1 G#3 B3 E4", ["Em"] = "E1 G3 B3 E4", ["Bb"] = "Bb1 Bb3 D4 F4", ["A"] = "A1 A3 C#4 E4",
            // М'які акорди меню — із септимами й нонами.
            ["Am7"] = "A1 E3 G3 C4", ["Fmaj7"] = "F1 E3 A3 C4", ["Cadd9"] = "C2 E3 G3 D4", ["Gadd9"] = "G1 D3 A3 B3", ["Dm7"] = "D2 F3 A3 C4", ["Em7"] = "E1 D3 G3 B3"
        };

        private sealed class Track
        {
            public Func<Wave> Play;
            public float Loudness, Hall, Pump;
        }

        private readonly float step;    // секунд у шістнадцятій
        private readonly int bars;
        private readonly float extra;   // місце для хвостів останніх нот
        private readonly int[][] chords;
        private readonly List<Track> tracks = new List<Track>();
        private readonly List<float> kicks = new List<float>();

        public Song(float beatsPerMinute, float extra, string progression)
        {
            step = 15f / beatsPerMinute;
            this.extra = extra;
            chords = progression.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(name => Chords[name].Split(' ').Select(Note.Parse).ToArray()).ToArray();
            bars = chords.Length;
        }

        public float Time(float bar, float sixteenth = 0f) => (bar * 16f + sixteenth) * step;
        public float Echo => step * 3f; // луна в ритмі пунктиру
        private float Total => Time(bars) + extra;

        /// <summary>
        /// Додати доріжку: loudness — її гучність (LUFS), hall — скільки йде у відлуння, pump — наскільки стихає під бочку.
        /// </summary>
        public void Add(float loudness, float hall, float pump, Action<Wave> play) =>
            tracks.Add(new Track { Loudness = loudness, Hall = hall, Pump = pump, Play = () => { var wave = new Wave(Total); play(wave); return wave; } });

        /// <summary>Те саме для мелодії, що рахується одним шматком.</summary>
        public void AddLine(float loudness, float hall, float pump, Func<float, Wave> play) =>
            tracks.Add(new Track { Loudness = loudness, Hall = hall, Pump = pump, Play = () => play(Total) });

        // ---------- Запис партій ----------

        /// <summary>Ритм: 16 знаків на такт, цифра — сила удару, крапка — тиша.</summary>
        public void Drum(Wave track, Wave sound, int from, int to, string pattern, float pan = 0f)
        {
            for (int bar = from; bar < to; bar++)
                for (int i = 0; i < 16; i++)
                {
                    char mark = pattern[(bar - from) * 16 % pattern.Length + i];
                    if (mark != '.') track.Mix(sound, Time(bar, i), (mark - '0') / 9f, pan);
                }
        }

        /// <summary>Бочка: крім звуку, запам'ятовує моменти, коли решта інструментів має «вдихнути».</summary>
        public void Beat(int from, int to, string pattern)
        {
            for (int bar = from; bar < to; bar++)
                for (int i = 0; i < 16; i++)
                    if (pattern[(bar - from) * 16 % pattern.Length + i] != '.') kicks.Add(Time(bar, i));
        }

        public void Kicks(Wave track)
        {
            Wave kick = Instruments.Kick();
            foreach (float at in kicks) track.Mix(kick, at);
        }

        /// <summary>Бас грає корінь акорду: x — нота, o — октавою вище, 5 — квінта, «-» — тягнути далі, крапка — тиша.</summary>
        public void Bass(Wave track, int from, int to, string pattern, Func<float, float, float, Wave> instrument, int shift = 0)
        {
            var ready = new Dictionary<(int, int, float), Wave>();
            for (int bar = from; bar < to; bar++)
                for (int i = 0; i < 16; i++)
                {
                    int row = (bar - from) * 16 % pattern.Length;
                    char mark = pattern[row + i];
                    if (mark == '.' || mark == '-') continue;
                    int length = 1;
                    while (i + length < 16 && pattern[row + i + length] == '-') length++;
                    int pitch = chords[bar][0] + shift + (mark == 'o' ? 12 : mark == '5' ? 7 : 0);
                    float force = i % 4 == 2 || mark == 'o' ? 1f : 0.72f;
                    if (!ready.TryGetValue((pitch, length, force), out Wave note))
                        ready[(pitch, length, force)] = note = instrument(Note.Pitched(pitch), length * step * 0.92f, force);
                    track.Mix(note, Time(bar, i));
                }
        }

        /// <summary>Арпеджіо: цифра — котрий звук акорду зіграти (0 — нижній, далі вгору через октави), крапка — тиша.</summary>
        public void Arp(Wave track, int from, int to, string pattern, Func<float, float, float, Wave> instrument, int shift = 0, string accents = "9.57.6.59.57.65.")
        {
            var ready = new Dictionary<(int, float), Wave>();
            for (int bar = from; bar < to; bar++)
                for (int i = 0; i < 16; i++)
                {
                    char mark = pattern[(bar - from) * 16 % pattern.Length + i];
                    if (mark == '.') continue;
                    int index = mark - '0', tones = chords[bar].Length - 1;
                    int pitch = chords[bar][1 + index % tones] + 12 * (index / tones) + shift;
                    float force = accents[i] == '.' ? 0.4f : (accents[i] - '0') / 9f;
                    if (!ready.TryGetValue((pitch, force), out Wave note)) ready[(pitch, force)] = note = instrument(Note.Pitched(pitch), step, force);
                    track.Mix(note, Time(bar, i), 1f, (index % 3 - 1) * 0.25f);
                }
        }

        /// <summary>Акорди: ритм як у басу (x — удар, «-» — тягнути). octave додає верхній голос.</summary>
        public void Chord(Wave track, int from, int to, string pattern, Func<float, float, float, Wave> instrument, bool octave = true)
        {
            var ready = new Dictionary<(int, int), Wave>();
            for (int bar = from; bar < to; bar++)
                for (int i = 0; i < 16; i++)
                {
                    int row = (bar - from) * 16 % pattern.Length;
                    if (pattern[row + i] != 'x') continue;
                    int length = 1;
                    while (i + length < 16 && pattern[row + i + length] == '-') length++;
                    int count = chords[bar].Length;
                    for (int k = 1; k < count + (octave ? 1 : 0); k++)
                    {
                        int pitch = k < count ? chords[bar][k] : chords[bar][1] + 12;
                        if (!ready.TryGetValue((pitch, length), out Wave note))
                            ready[(pitch, length)] = note = instrument(Note.Pitched(pitch), length * step * 0.94f, 1f);
                        track.Mix(note, Time(bar, i), k == count ? 0.7f : 1f);
                    }
                }
        }

        /// <summary>Мелодія окремими нотами (дзвіночки, щипки).</summary>
        public void Tune(Wave track, float bar, string notes, Func<float, float, float, Wave> instrument, int shift = 0)
        {
            foreach (Note note in Note.Read(notes))
                track.Mix(instrument(Note.Pitched(note.Pitch + shift), note.Length * step, note.Start % 4f == 0f ? 1f : 0.75f), Time(bar, note.Start));
        }

        /// <summary>Мелодія на початку потрібного такту — для голосу, що зливає ноти.</summary>
        public Note[] Line(params (float bar, string notes, int shift, float force)[] parts) =>
            parts.SelectMany(part => Note.Read(part.notes, part.force).Select(note =>
            {
                note.Start += part.bar * 16f;
                note.Pitch += part.shift;
                return note;
            })).ToArray();

        public Wave Lead(Note[] notes, float length, float bright) => Instruments.Lead(notes, step, length, bright);

        // ---------- Зведення ----------

        public Wave Render(float loudness, float hallSeconds, bool loop, float bright = 0.75f)
        {
            int samples = Mathf.RoundToInt(Time(bars) * Wave.Rate);
            Wave mix = new Wave(Total), hall = new Wave(Total);
            float[] breath = Breath(mix.Length);
            Parallel.ForEach(tracks, new ParallelOptions { MaxDegreeOfParallelism = 6 }, track =>
            {
                Wave wave = track.Play();
                wave.Loud(track.Loudness);
                if (track.Pump > 0f)
                    for (int i = 0; i < wave.Length; i++)
                    {
                        float gain = 1f - track.Pump * breath[i];
                        wave.L[i] *= gain;
                        wave.R[i] *= gain;
                    }
                lock (mix)
                {
                    mix.MixAt(wave, 0, 1f);
                    if (track.Hall > 0f) hall.MixAt(wave, 0, track.Hall);
                }
            });
            Wave result = mix.MixAt(hall.Hall(hallSeconds, 5600f, 0.018f), 0, 1f);
            if (loop) result = result.Loop(samples);
            // Легке перевантаження «склеює» інструменти, обмежувач прибирає піки.
            return result.High(34f).Bright(2600f, bright).Loud(loudness + 1.5f).Drive(1.25f).Loud(loudness).Limit();
        }

        /// <summary>«Дихання»: 1 у мить удару бочки, далі за чверть секунди спадає до 0.</summary>
        private float[] Breath(int length)
        {
            var breath = new float[length];
            float recover = step * 3.4f;
            foreach (float at in kicks)
            {
                int from = Mathf.RoundToInt(at * Wave.Rate), count = Mathf.RoundToInt(recover * Wave.Rate);
                for (int i = 0; i < count && from + i < length; i++)
                {
                    float k = 1f - Mathf.SmoothStep(0f, 1f, i / (float)count);
                    breath[from + i] = Mathf.Max(breath[from + i], k * Mathf.Clamp01(i / 90f));
                }
            }
            return breath;
        }
    }
}
