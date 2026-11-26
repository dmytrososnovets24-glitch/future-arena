using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Візуальні ефекти подій: поява й смерть юнітів, влучання, розіграш карт, тряска камери.
    /// Слухає GameEvents — ігрова логіка про ефекти не знає.
    /// </summary>
    public class FxManager : MonoBehaviour
    {
        [SerializeField] private CameraShake cameraShake;

        [Header("Спрайти")]
        [Tooltip("Кадри хмарки (поява / смерть юніта)")]
        [SerializeField] private Sprite[] puffFrames;
        [SerializeField] private Sprite hitSpark;
        [SerializeField] private Sprite ring;

        [Header("Кольори")]
        [SerializeField] private Color puffColor = new Color(1f, 1f, 1f, 0.8f);
        [SerializeField] private Color meleeSparkColor = new Color(1f, 0.95f, 0.7f, 1f);
        [SerializeField] private Color projectileSparkColor = new Color(1f, 0.85f, 0.5f, 0.9f);

        private void OnEnable()
        {
            GameEvents.UnitSpawned += OnUnitSpawned;
            GameEvents.UnitDied += OnUnitDied;
            GameEvents.UnitAttacked += OnUnitAttacked;
            GameEvents.ProjectileHit += OnProjectileHit;
            GameEvents.CardPlayed += OnCardPlayed;
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            GameEvents.FireballExploded += OnFireballExploded;
        }

        private void OnDisable()
        {
            GameEvents.UnitSpawned -= OnUnitSpawned;
            GameEvents.UnitDied -= OnUnitDied;
            GameEvents.UnitAttacked -= OnUnitAttacked;
            GameEvents.ProjectileHit -= OnProjectileHit;
            GameEvents.CardPlayed -= OnCardPlayed;
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            GameEvents.FireballExploded -= OnFireballExploded;
        }

        private void OnUnitSpawned(Unit unit) =>
            SpriteSequence.Spawn(puffFrames, unit.transform.position, 1.6f, puffColor, 24f, 300);

        private void OnUnitDied(Unit unit) =>
            SpriteSequence.Spawn(puffFrames, unit.transform.position, 1.3f, new Color(0.8f, 0.8f, 0.8f, 0.7f), 20f, 300);

        private void OnUnitAttacked(Unit unit, Health target, bool ranged)
        {
            if (ranged) return; // для пострілів іскра з'явиться при влучанні снаряда
            Vector2 between = Vector2.Lerp(unit.transform.position, Projectile.AimPoint(target), 0.6f) + Vector2.up * 0.3f;
            FadingCircle.Spawn(hitSpark, between, meleeSparkColor, 0.3f, 0.9f, 0.18f, 560);
        }

        private void OnProjectileHit(Vector2 position) =>
            FadingCircle.Spawn(hitSpark, position, projectileSparkColor, 0.25f, 0.8f, 0.16f, 560);

        private void OnCardPlayed(Team team, CardData card, Vector2 position)
        {
            if (card.IsSpell) return; // у заклинань свої ефекти
            Color c = TeamColors.Get(team);
            FadingCircle.Spawn(ring, position, new Color(c.r, c.g, c.b, 0.9f), 0.6f, 2.2f, 0.45f, -2);
        }

        private void OnTowerDestroyed(Tower tower)
        {
            cameraShake.Shake(tower.Type == TowerType.Fortress ? 1f : 0.6f);
        }

        private void OnFireballExploded(Vector2 position, float radius)
        {
            cameraShake.Shake(0.35f);
        }
    }
}
