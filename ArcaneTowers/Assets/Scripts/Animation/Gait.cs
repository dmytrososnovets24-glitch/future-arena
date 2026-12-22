using System;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Хода. Кожна нога або стоїть (ступня закріплена в точці на підлозі й не ковзає), або переноситься в нове
    /// місце попереду. Швидкість циклу рахується з пройденого шляху, тому ноги завжди встигають за тілом.
    /// Ноги чергуються за зсувом фази: у двоногих 0 і 0.5, у павука — через одну.
    /// </summary>
    public class Gait
    {
        public class Leg
        {
            public Vector3 Home;        // де ступня стоїть у спокої (простір моделі: X — убік, Z — вперед)
            public float Offset;        // зсув фази 0..1
            public Vector3 Position;    // де ступня зараз (світ, на підлозі)
            public float Lift;          // 0..1 — наскільки піднята
            public float Progress;      // 0..1 — частина перенесення
            public float Stance;        // 0..1 — частина опори під час ходи (1 — ось-ось відірветься)
            public bool Swinging;
            public Vector3 From;
        }

        public readonly Leg[] Legs;
        /// <summary>Скільки проходить тіло за повний цикл (усі ноги по кроку).</summary>
        public float Stride = 1.2f;
        /// <summary>Частка циклу, коли нога стоїть: 0.6 — хода, 0.4 — біг.</summary>
        public float Duty = 0.6f;
        /// <summary>Тривалість кроку на місці (поворот, повернення в стійку).</summary>
        public float SettleTime = 0.24f;

        public float Phase { get; private set; }
        public float Moving { get; private set; } // 0 — стоїть, 1 — іде

        /// <summary>Ступня торкнулася підлоги (номер ноги).</summary>
        public event Action<int> Landed;

        public Gait(params (Vector3 home, float offset)[] legs)
        {
            Legs = new Leg[legs.Length];
            for (int i = 0; i < legs.Length; i++) Legs[i] = new Leg { Home = legs[i].home, Offset = legs[i].offset };
        }

        /// <summary>Поставити всі ноги в стійку без анімації.</summary>
        public void Reset(Transform root)
        {
            foreach (Leg leg in Legs)
            {
                leg.Position = root.TransformPoint(leg.Home);
                leg.Swinging = false;
                leg.Lift = 0f;
                leg.Progress = 0f;
            }
        }

        /// <summary>root — корінь моделі (на підлозі), velocity — швидкість тіла у світі.</summary>
        public void Step(Transform root, Vector3 velocity, float dt)
        {
            float speed = velocity.magnitude;
            bool walking = speed > 0.08f;
            float scale = root.lossyScale.y;
            float stride = Stride * scale;
            if (walking && Moving < 0.02f && !AnySwinging()) Phase = Duty - Legs[0].Offset + 0.001f; // одразу ступаємо
            Moving = Mathf.MoveTowards(Moving, walking ? 1f : 0f, dt * 6f);
            if (walking) Phase = Mathf.Repeat(Phase + speed / stride * dt, 1f);

            float cycle = walking ? stride / speed : 1f; // секунд на цикл
            for (int i = 0; i < Legs.Length; i++)
            {
                Leg leg = Legs[i];
                Vector3 home = root.TransformPoint(leg.Home);

                if (walking)
                {
                    float p = Mathf.Repeat(Phase + leg.Offset, 1f);
                    if (p >= Duty)
                    {
                        if (!leg.Swinging) Begin(leg);
                        leg.Progress = Mathf.Max(leg.Progress, (p - Duty) / (1f - Duty));
                        // Поки нога летить, тіло йде вперед — ставимо її туди, де вона буде зручно стояти.
                        float remaining = (1f - p) * cycle;
                        Vector3 ahead = velocity / speed * (stride * Duty * 0.5f);
                        Move(leg, home + ahead + velocity * remaining);
                    }
                    else
                    {
                        if (leg.Swinging) Land(leg, i, home + velocity / speed * (stride * Duty * 0.5f));
                        leg.Stance = p / Duty;
                    }
                }
                else if (leg.Swinging)
                {
                    leg.Stance = 0f;
                    leg.Progress += dt / SettleTime;
                    Move(leg, home);
                    if (leg.Progress >= 1f) Land(leg, i, home);
                }
                else if ((leg.Position - home).magnitude > 0.10f * scale && !AnySwinging())
                {
                    Begin(leg); // стоїмо не там — переступити
                }
                else
                {
                    leg.Stance = Mathf.MoveTowards(leg.Stance, 0f, dt * 5f);
                }
            }
        }

        private bool AnySwinging()
        {
            foreach (Leg leg in Legs)
                if (leg.Swinging) return true;
            return false;
        }

        private static void Begin(Leg leg)
        {
            leg.Swinging = true;
            leg.Progress = 0f;
            leg.From = leg.Position;
        }

        private static void Move(Leg leg, Vector3 target)
        {
            float t = Mathf.Clamp01(leg.Progress);
            leg.Position = Vector3.Lerp(leg.From, target, Mathf.SmoothStep(0f, 1f, t));
            // Підйом швидкий, опускання — різке: нога «впечатується» в підлогу.
            leg.Lift = Mathf.SmoothStep(0f, 1f, t / 0.42f) * (1f - Mathf.Pow(Mathf.Clamp01((t - 0.5f) / 0.5f), 2f));
        }

        private void Land(Leg leg, int index, Vector3 position)
        {
            leg.Swinging = false;
            leg.Position = position;
            leg.Lift = 0f;
            leg.Progress = 0f;
            Landed?.Invoke(index);
        }
    }
}
