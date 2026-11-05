using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Покращений ШІ (розділ 8, додаткові бали). Перебирає можливі дії, кожній ставить оцінку (score)
    /// і виконує найкращу:
    /// • захищається, якщо вороги наблизилися до його башт;
    /// • атакує слабшу ворожу башту;
    /// • накопичує енергію для сильних карт, якщо нічого термінового немає;
    /// • застосовує заклинання проти груп військ.
    /// </summary>
    public class ScoredAIStrategy : IAIStrategy
    {
        /// <summary>Нижче цієї оцінки ШІ краще почекає й накопичить енергію.</summary>
        private const float PatienceThreshold = 45f;
        /// <summary>Скільки енергії мати перед «необов'язковою» атакою.</summary>
        private const int SaveEnergyUntil = 7;

        private struct Candidate
        {
            public AIAction Action;
            public float Score;
        }

        public bool TryChooseAction(CardPlayer self, out AIAction action)
        {
            Team me = self.Team;
            LaneThreat threat = MeasureThreat(me);
            var candidates = new List<Candidate>();

            for (int slot = 0; slot < self.Deck.Hand.Count; slot++)
            {
                CardData card = self.Deck.Hand[slot];
                if (!self.Energy.CanSpend(card.cost)) continue;

                switch (card)
                {
                    case UnitCardData unitCard:
                        AddUnitCandidates(candidates, slot, unitCard, me, threat);
                        break;
                    case FireballCardData fireball:
                        AddFireballCandidate(candidates, slot, fireball, me);
                        break;
                    case HealCardData heal:
                        AddHealCandidate(candidates, slot, heal, me);
                        break;
                }
            }

            action = default;
            if (candidates.Count == 0) return false;

            Candidate best = candidates[0];
            foreach (Candidate c in candidates)
                if (c.Score > best.Score) best = c;

            // Нічого термінового — збираємо енергію на сильніший хід (але не впираємося в максимум).
            bool urgent = best.Score >= PatienceThreshold;
            bool energyAlmostFull = self.Energy.Current >= self.Energy.Max - 1f;
            if (!urgent && !energyAlmostFull && self.Energy.Whole < SaveEnergyUntil) return false;

            action = best.Action;
            return true;
        }

        // ---------- Військо ----------

        private static void AddUnitCandidates(List<Candidate> list, int slot, UnitCardData card, Team me, LaneThreat threat)
        {
            UnitData unit = card.unit;
            bool fightsUnits = (unit.targets & (TargetMask.Ground | TargetMask.Air)) != 0;
            float noise = Random.Range(0f, 5f);

            foreach (LaneSide lane in new[] { LaneSide.Left, LaneSide.Right })
            {
                LaneThreat.Info info = threat.For(lane);

                // 1) Захист: вороги на нашій половині цієї дороги.
                if (info.EnemyHp > 0f && fightsUnits)
                {
                    float score = 50f + info.EnemyHp / 40f;
                    if (info.HasAir && unit.targets.Allows(UnitLayer.Air)) score += 25f;      // є чим збити повітряних
                    if (info.HasAir && !unit.targets.Allows(UnitLayer.Air)) score -= 20f;     // цей юніт їх не дістане
                    list.Add(new Candidate { Action = new AIAction(slot, DefensePosition(me, lane, info, unit)), Score = score + noise });
                }

                // 2) Атака: краще по дорозі зі слабшою ворожою баштою.
                float towerHealth = EnemyTowerHealthFraction(me, lane);
                float attack = 25f + (1f - towerHealth) * 25f;
                if (unit.targets == TargetMask.Buildings) attack += 12f;  // голем — саме для штурму
                if (info.EnemyHp > 0f) attack -= 15f;                     // спершу треба відбитися
                list.Add(new Candidate { Action = new AIAction(slot, AttackPosition(me, lane, unit)), Score = attack + noise });
            }
        }

        private static Vector2 DefensePosition(Team me, LaneSide lane, LaneThreat.Info info, UnitData unit)
        {
            float x = lane == LaneSide.Left ? -ArenaLayout.LaneX : ArenaLayout.LaneX;
            float back = -me.ForwardSign(); // напрямок «додому»
            // Між загрозою і своєю баштою; стрілки — трохи далі від загрози.
            float depth = Mathf.Abs(info.ClosestEnemyY);
            float y = back * Mathf.Clamp(depth + (unit.IsRanged ? 3f : 1.5f), ArenaLayout.RiverHalfHeight + 1f, ArenaLayout.SideTowerY - 0.5f);
            return new Vector2(x + Random.Range(-0.6f, 0.6f), y);
        }

        private static Vector2 AttackPosition(Team me, LaneSide lane, UnitData unit)
        {
            float x = lane == LaneSide.Left ? -ArenaLayout.LaneX : ArenaLayout.LaneX;
            float back = -me.ForwardSign();
            // Повільних «танків» ставимо глибше — щоб інші війська встигли підтягнутися за ними.
            float depth = unit.targets == TargetMask.Buildings ? 7.5f : 3f;
            return new Vector2(x + Random.Range(-0.6f, 0.6f), back * depth);
        }

        private static float EnemyTowerHealthFraction(Team me, LaneSide lane)
        {
            foreach (Health h in TargetRegistry.All)
            {
                if (h == null || h.Team == me || h.Layer != UnitLayer.Building) continue;
                Tower tower = h.GetComponent<Tower>();
                if (tower != null && tower.Type == TowerType.Side && tower.Lane == lane)
                    return h.Current / h.Max;
            }
            return 0f; // башту вже зруйновано — дорога до фортеці відкрита
        }

        // ---------- Заклинання ----------

        private static void AddFireballCandidate(List<Candidate> list, int slot, FireballCardData fireball, Team me)
        {
            int count = AIQueries.FindBestCluster(me.Opponent(), fireball.radius, null, out Vector2 center);
            if (count < 2) return;
            float score = 30f + count * 18f;
            list.Add(new Candidate { Action = new AIAction(slot, center), Score = score });
        }

        private static void AddHealCandidate(List<Candidate> list, int slot, HealCardData heal, Team me)
        {
            int wounded = AIQueries.FindBestCluster(me, heal.radius, h => h.Current < h.Max * 0.6f, out Vector2 center);
            if (wounded < 1) return;
            float score = 25f + wounded * 15f;
            list.Add(new Candidate { Action = new AIAction(slot, center), Score = score });
        }

        // ---------- Оцінка загроз ----------

        /// <summary>Скільки ворожих військ на нашій половині кожної дороги.</summary>
        private class LaneThreat
        {
            public struct Info
            {
                public float EnemyHp;
                public bool HasAir;
                public float ClosestEnemyY;
            }

            private Info left;
            private Info right;

            public Info For(LaneSide side) => side == LaneSide.Left ? left : right;

            public void Add(Health enemy, Team me)
            {
                ref Info info = ref (enemy.Position.x < 0f ? ref left : ref right);
                info.EnemyHp += enemy.Current;
                info.HasAir |= enemy.Layer == UnitLayer.Air;

                float distanceHome = Mathf.Abs(enemy.Position.y);
                if (info.ClosestEnemyY == 0f || distanceHome > Mathf.Abs(info.ClosestEnemyY))
                    info.ClosestEnemyY = enemy.Position.y;
            }
        }

        private static LaneThreat MeasureThreat(Team me)
        {
            var threat = new LaneThreat();
            foreach (Health h in TargetRegistry.All)
            {
                if (h == null || !h.IsAlive || h.Team == me || h.Layer == UnitLayer.Building) continue;
                // Загроза — ворог на нашій половині або вже біля річки з нашого боку.
                bool onMyHalf = h.Position.y * (-me.ForwardSign()) > -1.5f;
                if (onMyHalf) threat.Add(h, me);
            }
            return threat;
        }
    }
}
