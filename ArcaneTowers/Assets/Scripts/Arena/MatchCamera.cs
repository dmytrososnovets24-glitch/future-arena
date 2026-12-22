using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Режисер камери: у меню показує ангар, на початку бою прилітає до поля, а коли падає фортеця —
    /// наближається до вибуху.
    /// </summary>
    public class MatchCamera : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private CameraRig rig;
        [SerializeField] private MenuStage stage;

        private bool inMenu;

        /// <summary>На екрані ще ангар: бій уже почався, але стулки не зачинилися.</summary>
        public static bool MenuOnScreen { get; private set; }

        private void Start()
        {
            inMenu = MenuOnScreen = game.State == MatchState.Menu;
            stage.gameObject.SetActive(inMenu);
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            if (!inMenu) FlyIn();
        }

        private void OnDestroy() => GameEvents.TowerDestroyed -= OnTowerDestroyed;

        private void Update()
        {
            if (!inMenu || game.State == MatchState.Menu) return;
            inMenu = false;
            // Стулки зачиняються, за ними ангар змінюється на поле бою.
            ScreenDoors.Instance.Cover(() =>
            {
                stage.gameObject.SetActive(false);
                MenuOnScreen = false;
                FlyIn();
            });
        }

        /// <summary>Приліт: камера починає ближче до середини поля й відходить до звичайного виду.</summary>
        private void FlyIn()
        {
            rig.ReleaseShot(0f);
            rig.ZoomTo(Vector2.zero, 0f, 0.52f, 0f);
            rig.ReleaseShot(2.1f);
        }

        private void OnTowerDestroyed(Tower tower)
        {
            if (tower.Type == TowerType.Fortress) rig.ZoomTo(tower.transform.position, 1.5f, 0.55f, 0.9f);
        }
    }
}
