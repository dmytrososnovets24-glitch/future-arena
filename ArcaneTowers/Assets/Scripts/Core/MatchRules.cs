using UnityEngine;

namespace ArcaneTowers
{
    public enum MatchOutcome
    {
        None,
        PlayerWin, // Victory
        EnemyWin,  // Defeat
        Draw
    }

    public enum MatchEndReason
    {
        FortressDestroyed,
        TimeUp
    }

    /// <summary>Підсумок матчу для екрана результату.</summary>
    public class MatchResult
    {
        public MatchOutcome Outcome;
        public MatchEndReason Reason;
        /// <summary>Скільки ворожих споруд знищив гравець.</summary>
        public int DestroyedByPlayer;
        /// <summary>Скільки споруд гравця знищив суперник.</summary>
        public int DestroyedByEnemy;
        public int PlayerBuildingsHp;
        public int EnemyBuildingsHp;
    }

    /// <summary>Правила визначення переможця (розділ 2 завдання).</summary>
    public static class MatchRules
    {
        /// <summary>
        /// Переможець, коли час вийшов:
        /// 1) хто знищив більше ворожих башт;
        /// 2) за рівності — у кого більше сумарного HP споруд;
        /// 3) якщо й HP однакове — нічия.
        /// </summary>
        public static MatchOutcome ResolveByTime(int destroyedByPlayer, int destroyedByEnemy,
            int playerBuildingsHp, int enemyBuildingsHp)
        {
            if (destroyedByPlayer != destroyedByEnemy)
                return destroyedByPlayer > destroyedByEnemy ? MatchOutcome.PlayerWin : MatchOutcome.EnemyWin;

            if (playerBuildingsHp != enemyBuildingsHp)
                return playerBuildingsHp > enemyBuildingsHp ? MatchOutcome.PlayerWin : MatchOutcome.EnemyWin;

            return MatchOutcome.Draw;
        }

        /// <summary>Переможець при знищенні фортеці: виграє той, чию фортецю НЕ зруйновано.</summary>
        public static MatchOutcome ResolveByFortress(Team fortressOwner) =>
            fortressOwner == Team.Enemy ? MatchOutcome.PlayerWin : MatchOutcome.EnemyWin;

        /// <summary>HP округлюємо до цілого, щоб дрібні похибки float не вирішували переможця.</summary>
        public static int RoundHp(float hp) => Mathf.CeilToInt(hp - 0.001f);
    }
}
