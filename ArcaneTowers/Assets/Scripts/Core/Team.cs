namespace ArcaneTowers
{
    /// <summary>Сторона, якій належить юніт або споруда.</summary>
    public enum Team
    {
        Player = 0, // гравець, нижня половина поля
        Enemy = 1   // комп'ютер, верхня половина поля
    }

    public static class TeamExtensions
    {
        /// <summary>Протилежна команда.</summary>
        public static Team Opponent(this Team team) =>
            team == Team.Player ? Team.Enemy : Team.Player;

        /// <summary>
        /// Напрямок наступу по осі Y: гравець іде вгору (+1), ворог — вниз (-1).
        /// </summary>
        public static float ForwardSign(this Team team) =>
            team == Team.Player ? 1f : -1f;
    }
}
