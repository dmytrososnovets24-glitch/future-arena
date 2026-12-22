using UnityEngine;
using static ArcaneTowers.EditorTools.Instruments;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Музика гри, записана нотами. Одна тема (ля мінор) звучить скрізь: у меню — спокійно, у бою — на повну силу,
    /// в останню хвилину — швидше й вище, а в мить перемоги переходить у мажор.
    /// </summary>
    internal static class Music
    {
        // Головна тема: вісім тактів. Ритм 3-3-2 дає їй поштовх уперед.
        private const string Theme =
            "E5:3 A5:3 G5:2 E5:4 D5:2 E5:2 | C5:6 A4:2 C5:4 D5:4 | E5:3 G5:3 E5:2 D5:4 C5:2 D5:2 | B4:6 G4:2 B4:4 D5:4 | " +
            "E5:3 A5:3 G5:2 A5:4 B5:2 C6:2 | A5:6 F5:2 A5:4 G5:4 | F5:3 E5:3 D5:2 F5:4 E5:2 D5:2 | E5:8 G#4:4 B4:4 |";
        // Її друге проведення — вище й неспокійніше.
        private const string High =
            "A5:3 C6:3 B5:2 A5:4 G5:2 A5:2 | F5:6 C5:2 F5:4 G5:4 | G5:3 C6:3 B5:2 G5:4 E5:2 G5:2 | D5:6 B4:2 D5:4 G5:4 | " +
            "A5:3 C6:3 B5:2 C6:4 D6:2 E6:2 | C6:6 A5:2 C6:4 B5:4 | A5:3 F5:3 D5:2 A5:4 G5:2 F5:2 | E5:6 G#5:2 B5:8 |";
        // Тиха середина.
        private const string Calm =
            "A4:8 C5:8 | B4:8 D5:8 | C5:12 B4:2 A4:2 | G4:16 | A4:8 C5:8 | D5:8 B4:8 | E5:12 D5:2 C5:2 | B4:8 G#4:8 |";
        private const string Heroic = "Am F C G Am F Dm E ";

        /// <summary>Бій: 128 ударів на хвилину, 64 такти — рівно дві хвилини.</summary>
        public static Wave Battle()
        {
            var song = new Song(128f, 5f, "Am Am F F Am Am Dm E " + Heroic + Heroic + Heroic + "F G Am Em F G C E " + Heroic + Heroic + "Am Am F F Am Am G E");

            // Барабани: розгін → повний ритм → тиша посередині → знову на повну.
            song.Beat(0, 15, "9...9...9...9...");
            song.Beat(15, 16, "9...9...........");
            song.Beat(16, 31, "9...9...9...9...");
            song.Beat(31, 32, "9...9.....9.....");
            song.Beat(36, 38, "9...9...9...9...");
            song.Beat(40, 55, "9...9...9...9...");
            song.Beat(55, 56, "9...9...9.......");
            song.Beat(56, 64, "9...9...9...9...");
            song.Add(-15.5f, 0f, 0f, song.Kicks);
            song.Add(-19.5f, 0.10f, 0f, w =>
            {
                Wave clap = Clap();
                song.Drum(w, clap, 8, 32, "....9.......9.......9.......9..3");
                song.Drum(w, clap, 40, 64, "....9.......9.......9.......9..3");
                song.Drum(w, clap, 34, 38, "........7.......");
            });
            song.Add(-22f, 0.12f, 0f, w =>
            {
                Wave snare = Snare();
                song.Drum(w, snare, 15, 16, "........4.5.6789");
                song.Drum(w, snare, 31, 32, "............6789");
                song.Drum(w, snare, 38, 40, "3...4...5...6...4.5.6.7.67788999");
                song.Drum(w, snare, 55, 56, "........4.5.6789");
                song.Drum(w, snare, 63, 64, "............5.79");
            });
            song.Add(-25f, 0.05f, 0.35f, w =>
            {
                Wave closed = Hat(0.022f), open = Hat(0.10f, 6);
                song.Drum(w, closed, 4, 8, "2.4.2.5.2.4.2.53", 0.15f);
                song.Drum(w, closed, 8, 32, "5264526452645267", 0.15f);
                song.Drum(w, closed, 32, 40, "3...4...3...4.2.", 0.15f);
                song.Drum(w, closed, 40, 64, "5264526452645267", 0.15f);
                song.Drum(w, open, 8, 31, "..7...7...7...7.", -0.15f);
                song.Drum(w, open, 40, 55, "..8...8...8...8.", -0.15f);
                song.Drum(w, open, 56, 63, "..6...6...6...6.", -0.15f);
            });
            song.Add(-24f, 0.18f, 0f, w =>
            {
                Wave low = Tom(82f), middle = Tom(110f), high = Tom(147f);
                foreach ((int from, int to) in new[] { (0, 8), (24, 32), (56, 64) })
                {
                    song.Drum(w, low, from, to, "...6......6.....", -0.3f);
                    song.Drum(w, middle, from, to, "......5......5..", 0.1f);
                    song.Drum(w, high, from, to, "...............6", 0.4f);
                }
            });
            song.Add(-26f, 0.25f, 0f, w =>
            {
                Wave crash = Crash();
                foreach (int bar in new[] { 0, 8, 16, 24, 40, 48, 56 }) w.Mix(crash, song.Time(bar), bar % 16 == 0 || bar == 40 ? 1f : 0.55f);
                w.Mix(Riser(song.Time(2)), song.Time(14), 0.7f);
                w.Mix(Riser(song.Time(4)), song.Time(36), 1f);
                w.Mix(Riser(song.Time(1)), song.Time(31), 0.5f);
                w.Mix(Riser(song.Time(2)), song.Time(54), 0.7f);
            });
            song.Add(-22f, 0.10f, 0f, w =>
            {
                Wave boom = Boom();
                foreach (int bar in new[] { 16, 32, 40 }) w.Mix(boom, song.Time(bar));
            });

            song.Add(-16f, 0f, 0.80f, w =>
            {
                song.Bass(w, 0, 8, "x-.x-.x-..x-x-.o", Bass);
                song.Bass(w, 8, 16, "x-.x-.x-..x-x-.oo.xx.xx.x.x-x-.5", Bass);
                song.Bass(w, 16, 32, ".xxo.xxx.xxo.xx5", Bass);
                song.Bass(w, 32, 40, "x---------------", Bass);
                song.Bass(w, 40, 56, ".xxo.xxx.xxo.xx5", Bass);
                song.Bass(w, 56, 64, "x-.x-.x-..x-x-.o", Bass);
                w.High(48f);
            });
            // Арпеджіо весь час відкривається й закривається — рух відчутний навіть на одному акорді.
            song.Add(-21.5f, 0.22f, 0.45f, w =>
            {
                song.Arp(w, 0, 32, "0234543202346543", Pluck);
                song.Arp(w, 32, 40, "0.2.3.4.5.4.3.2.", Pluck);
                song.Arp(w, 40, 64, "0234543202346543", Pluck, 0, "9.67.6.79.67.67.");
                w.Low(t =>
                {
                    float bar = t / song.Time(1);
                    float open = bar < 16f ? bar / 16f : bar < 32f ? 0.85f : bar < 40f ? 0.35f + (bar - 32f) / 14f : bar < 56f ? 1f : 1f - (bar - 56f) / 8f;
                    return 750f + 8500f * open * open;
                }, 0.9f).Echo(song.Echo, 0.42f, 0.34f);
            });
            song.Add(-19.5f, 0.24f, 0.72f, w =>
            {
                song.Chord(w, 8, 16, "x-.x-.x-..x-x-..", (hz, s, f) => SuperSaw(hz, s, f, 0.004f, 0.10f));
                song.Chord(w, 16, 32, "x---------------", (hz, s, f) => SuperSaw(hz, s, f, 0.02f, 0.20f));
                song.Chord(w, 32, 40, "x---------------", (hz, s, f) => SuperSaw(hz, s, f, 0.35f, 0.40f));
                song.Chord(w, 40, 56, "x-----x-----x---", (hz, s, f) => SuperSaw(hz, s, f, 0.006f, 0.16f));
                w.High(190f).Low(t =>
                {
                    float bar = t / song.Time(1);
                    return bar < 16f ? 1800f + 200f * bar : bar < 32f ? 5600f : bar < 40f ? 900f + 520f * (bar - 32f) : 7000f;
                });
            });
            song.AddLine(-16.5f, 0.20f, 0.22f, length => song.Lead(song.Line((16, Theme, 0, 0.9f), (24, Theme, 0, 1f), (40, High, 0, 1f), (48, Theme, 0, 1f)), length, 3600f)
                .High(240f).Echo(song.Echo, 0.38f, 0.24f));
            // Другий голос октавою нижче заходить на повторах і робить тему ширшою.
            song.AddLine(-22.5f, 0.18f, 0.35f, length => song.Lead(song.Line((24, Theme, -12, 1f), (40, High, -12, 1f), (48, High, 0, 0.7f)), length, 2400f).High(200f));
            song.Add(-19f, 0.45f, 0f, w =>
            {
                song.Tune(w, 32, Calm, Bell, 12);
                w.Echo(song.Echo, 0.45f, 0.35f);
            });
            return song.Render(-16f, 2.1f, true);
        }

        /// <summary>Остання хвилина: 140 ударів, 36 тактів ≈ 62 секунди. Бас «галопує», тема лунає вище, виє сирена.</summary>
        public static Wave FinalMinute()
        {
            var song = new Song(140f, 5f, "Am Am Am E " + Heroic + Heroic + "Am Am Bb Bb Am Am E E " + Heroic);

            song.Beat(0, 3, "9...9...9...9...");
            song.Beat(3, 4, "9...9...........");
            song.Beat(4, 19, "9...9...9...9.7.");
            song.Beat(19, 20, "9...9...9.......");
            song.Beat(20, 26, "9.........9.....");
            song.Beat(26, 27, "9...9...9...9...");
            song.Beat(28, 36, "9...9...9...9.7.");
            song.Add(-15f, 0f, 0f, song.Kicks);
            song.Add(-19f, 0.10f, 0f, w =>
            {
                Wave clap = Clap();
                song.Drum(w, clap, 4, 20, "....9.......9..4");
                song.Drum(w, clap, 20, 26, "........9.......");
                song.Drum(w, clap, 28, 36, "....9.......9..4");
            });
            song.Add(-21.5f, 0.10f, 0f, w =>
            {
                Wave snare = Snare();
                song.Drum(w, snare, 3, 4, "........5.6.7899");
                song.Drum(w, snare, 11, 12, "............6789");
                song.Drum(w, snare, 19, 20, "..........5.6789");
                song.Drum(w, snare, 26, 28, "3.4.4.5.5.5.6.6.5566667777888999");
                song.Drum(w, snare, 35, 36, "............6789");
            });
            song.Add(-24.5f, 0.05f, 0.30f, w =>
            {
                Wave closed = Hat(0.018f), open = Hat(0.08f, 6);
                song.Drum(w, closed, 0, 36, "6364636463646367", 0.15f);
                song.Drum(w, open, 4, 20, "..8...8...8...8.", -0.15f);
                song.Drum(w, open, 28, 36, "..8...8...8...8.", -0.15f);
            });
            song.Add(-22.5f, 0.16f, 0f, w =>
            {
                Wave low = Tom(82f), middle = Tom(123f), high = Tom(165f);
                song.Drum(w, low, 20, 28, "7..5..7...5.7...", -0.3f);
                song.Drum(w, middle, 20, 28, "....6......6..5.", 0.1f);
                song.Drum(w, high, 20, 28, "..............56", 0.4f);
                song.Drum(w, low, 0, 4, "7.....6...6.....", -0.3f);
            });
            song.Add(-25f, 0.25f, 0f, w =>
            {
                Wave crash = Crash();
                foreach (int bar in new[] { 0, 4, 12, 20, 28 }) w.Mix(crash, song.Time(bar));
                w.Mix(Riser(song.Time(2)), song.Time(2), 0.8f);
                w.Mix(Riser(song.Time(1)), song.Time(19), 0.6f);
                w.Mix(Riser(song.Time(3)), song.Time(25), 1f);
            });
            song.Add(-21f, 0.10f, 0f, w =>
            {
                Wave boom = Boom();
                foreach (int bar in new[] { 0, 4, 20, 28 }) w.Mix(boom, song.Time(bar));
            });
            song.Add(-25f, 0.30f, 0.2f, w =>
            {
                w.Mix(Siren(song.Time(4), 440f, 622f, song.Time(1)), 0f);
                w.Mix(Siren(song.Time(8), 440f, 622f, song.Time(1)), song.Time(20), 0.8f);
                w.Echo(song.Echo, 0.4f, 0.3f);
            });

            song.Add(-15.5f, 0f, 0.72f, w =>
            {
                song.Bass(w, 0, 20, "x.xxx.xxx.xxx.xo", Bass);
                song.Bass(w, 20, 28, "x-.x-.x-..x-x-.o", Bass);
                song.Bass(w, 28, 36, "x.xxx.xxx.xxx.xo", Bass);
                w.High(48f);
            });
            song.Add(-21f, 0.20f, 0.4f, w =>
            {
                song.Arp(w, 0, 36, "0353235303532353", Pluck, 0, "9.67.6.79.67.67.");
                w.Low(t =>
                {
                    float bar = t / song.Time(1);
                    return bar < 4f ? 1200f + 1600f * bar : bar >= 20f && bar < 28f ? 1500f + 900f * (bar - 20f) : 8500f;
                }, 0.9f).Echo(song.Echo, 0.38f, 0.30f);
            });
            song.Add(-19f, 0.20f, 0.70f, w =>
            {
                song.Chord(w, 4, 20, "x-.x-.x-..x-x-..", (hz, s, f) => SuperSaw(hz, s, f, 0.004f, 0.12f));
                song.Chord(w, 20, 28, "x--.........x-..", (hz, s, f) => SuperSaw(hz, s, f, 0.004f, 0.18f));
                song.Chord(w, 28, 36, "x-----x-----x---", (hz, s, f) => SuperSaw(hz, s, f, 0.006f, 0.14f));
                w.High(200f).Low(7200f);
            });
            song.AddLine(-16f, 0.18f, 0.20f, length => song.Lead(song.Line((4, Theme, 0, 1f), (12, High, 0, 1f), (28, High, 0, 1f)), length, 4200f)
                .High(240f).Echo(song.Echo, 0.36f, 0.22f));
            song.AddLine(-22f, 0.18f, 0.30f, length => song.Lead(song.Line((12, High, -12, 1f), (28, Theme, 0, 1f)), length, 2600f).High(200f));
            return song.Render(-15.5f, 1.7f, true);
        }

        /// <summary>Меню: 96 ударів, 32 такти — 80 секунд. М'які акорди, дзвіночки, далека тема.</summary>
        public static Wave Menu()
        {
            const string soft = "Am7 Fmaj7 Cadd9 Gadd9 Am7 Fmaj7 Dm7 Em7 ";
            var song = new Song(96f, 7f, soft + soft + soft + soft);

            song.Beat(8, 30, "9.........7.....");
            song.Add(-22f, 0f, 0f, w =>
            {
                song.Kicks(w);
                w.Low(1400f);
            });
            song.Add(-27f, 0.30f, 0f, w =>
            {
                song.Drum(w, Clap(), 8, 30, "....6.......6...");
                w.Low(4500f);
            });
            song.Add(-28f, 0.10f, 0f, w =>
            {
                Wave closed = Hat(0.025f), open = Hat(0.09f, 6);
                song.Drum(w, closed, 8, 32, "3.5.3.6.3.5.3.62", 0.2f);
                song.Drum(w, open, 16, 30, "..........4.....", -0.2f);
            });
            song.Add(-20f, 0f, 0.35f, w =>
            {
                song.Bass(w, 0, 8, "x---------------", Sub, 12);
                song.Bass(w, 8, 32, "x-----x-x-----5-", Sub, 12);
            });
            // Подушка акордів: повільний фільтр «дихає», ніби хвиля.
            song.Add(-22f, 0.45f, 0.25f, w =>
            {
                song.Chord(w, 0, 32, "x---------------", (hz, s, f) => SuperSaw(hz, s, f, 0.7f, 1.3f));
                w.High(230f).Low(t => 950f + 550f * Mathf.Sin(t / song.Time(8) * 6.2832f - 1.2f) + (t > song.Time(16) && t < song.Time(28) ? 500f : 0f));
            });
            song.Add(-20f, 0.50f, 0f, w =>
            {
                song.Arp(w, 0, 32, "0.2.3.1.4.3.2.3.0.2.3.5.4.3.1.2.", Bell, 12, "9.6.7.5.8.6.7.5.");
                w.Echo(song.Echo, 0.45f, 0.35f);
            });
            song.Add(-27f, 0.35f, 0.3f, w =>
            {
                song.Arp(w, 16, 30, "0213243502132435", Pluck, 0, "7.45.4.57.45.45.");
                w.Low(t => 900f + 1500f * Mathf.Clamp01((t - song.Time(16)) / song.Time(8))).Echo(song.Echo, 0.4f, 0.4f);
            });
            song.AddLine(-20.5f, 0.55f, 0.1f, length => song.Lead(song.Line((16, Theme, -12, 0.85f), (24, Calm, 0, 0.8f)), length, 1100f).High(200f).Echo(song.Echo, 0.42f, 0.35f));
            return song.Render(-19f, 3.2f, true, 1.5f);
        }

        // ---------- Фінали ----------

        /// <summary>Перемога: фа — соль — ля мажор. Мінорна тема нарешті стає мажорною.</summary>
        public static Wave Victory()
        {
            var song = new Song(132f, 3.2f, "F G A A");
            song.Add(-18f, 0.1f, 0f, w =>
            {
                Wave boom = Boom(), crash = Crash(), clap = Clap();
                foreach (float beat in new[] { 0f, 1f }) w.Mix(boom, song.Time(beat * 0.5f), 0.7f);
                w.Mix(boom, song.Time(1)).Mix(crash, song.Time(1)).Mix(crash, 0f, 0.5f);
                song.Drum(w, clap, 0, 1, "9..9..9.9..9..99");
            });
            song.Add(-16f, 0.30f, 0f, w =>
            {
                foreach ((string chord, float at, float length) in new[] { ("A3 C4 F4 A4 C5", 0f, 7f), ("B3 D4 G4 B4 D5", 8f, 7f), ("A3 C#4 E4 A4 C#5 E5", 16f, 26f) })
                    foreach (string name in chord.Split(' '))
                        w.Mix(SuperSaw(Note.Pitched(Note.Parse(name)), length * 15f / 132f, 1f, 0.006f, 0.7f), song.Time(0, at));
                w.High(150f).Low(6500f);
            });
            song.Add(-18f, 0f, 0f, w =>
            {
                foreach ((string name, float at, float length) in new[] { ("F1", 0f, 8f), ("G1", 8f, 8f), ("A1", 16f, 24f) })
                    w.Mix(Bass(Note.Pitched(Note.Parse(name)), length * 15f / 132f, 1f), song.Time(0, at));
            });
            song.AddLine(-15f, 0.30f, 0f, length => song.Lead(Note.Read("C5:3 F5:3 A5:2 D5:3 G5:3 B5:2 | C#6:3 A5:3 C#6:2 E6:8 | E6:14 -:2 |"), length, 5200f).High(220f).Echo(song.Echo, 0.35f, 0.2f));
            song.Add(-22f, 0.5f, 0f, w =>
            {
                song.Tune(w, 1, "A5:1 C#6:1 E6:1 A6:1 C#7:1 E7:1 A6:1 C#7:1 E7:1 A7:3 E7:4 |", Bell);
                w.Echo(song.Echo, 0.4f, 0.4f);
            });
            return song.Render(-14f, 2.4f, false).Cut(7.6f, 1.2f);
        }

        /// <summary>Поразка: мелодія сходить униз, наприкінці живлення «вимикається».</summary>
        public static Wave Defeat()
        {
            var song = new Song(100f, 3f, "Dm Am");
            song.Add(-16f, 0.40f, 0f, w =>
            {
                song.Chord(w, 0, 2, "x---------------", (hz, s, f) => SuperSaw(hz, s, f, 0.03f, 1.1f), false);
                w.High(120f).Low(t => 2600f * Mathf.Exp(-t / 1.6f) + 260f);
            });
            song.AddLine(-16f, 0.40f, 0f, length => song.Lead(Note.Read("F5:4 E5:2 D5:4 C5:2 B4:4 | A4:14 -:2 |"), length, 1900f).High(180f).Echo(song.Echo, 0.4f, 0.3f));
            song.Add(-19f, 0.15f, 0f, w =>
            {
                Wave boom = Boom();
                w.Mix(boom).Mix(boom, song.Time(1));
                var tone = new Osc();
                w.Mix(Wave.Make(1.7f, t => tone.Saw(30f + 300f * Mathf.Exp(-t / 0.5f)) * Wave.Rise(t, 0.05f)).Low(700f).Fade(0f, 0.5f), song.Time(1), 0.35f);
            });
            return song.Render(-16f, 2.8f, false).Cut(6.4f, 1.4f);
        }

        /// <summary>Нічия: акорд, що лишається без розв'язки.</summary>
        public static Wave Draw()
        {
            var song = new Song(110f, 3f, "Fmaj7 Gadd9");
            song.Add(-16f, 0.40f, 0f, w =>
            {
                song.Chord(w, 0, 2, "x---------------", (hz, s, f) => SuperSaw(hz, s, f, 0.02f, 0.9f), false);
                w.High(130f).Low(2600f);
            });
            song.Add(-17f, 0.5f, 0f, w =>
            {
                song.Tune(w, 0, "A5:3 C6:3 B5:2 A5:4 E5:4 | D5:3 G5:3 A5:10 |", Bell);
                w.Echo(song.Echo, 0.4f, 0.35f);
            });
            song.Add(-21f, 0.1f, 0f, w => w.Mix(Boom()));
            return song.Render(-16f, 2.6f, false).Cut(6.2f, 1.2f);
        }
    }
}
