namespace ArcaneTowers
{
    public enum AIDifficulty
    {
        Easy,
        Normal,
        Hard
    }

    /// <summary>
    /// Налаштування, які мають пережити перезапуск сцени (вибір складності в меню, Restart без меню).
    /// </summary>
    public static class GameSettings
    {
        public static AIDifficulty Difficulty = AIDifficulty.Normal;

        /// <summary>Після Restart одразу починаємо новий матч, без головного меню.</summary>
        public static bool SkipMenuOnce;
    }
}
