using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Розкладка під форму екрана.
    /// Вертикальний екран (телефон, вікно 720×1280): панель карт знизу, камера показує арену над нею.
    /// Широкий екран (монітор ПК): панель карт праворуч від арени, камера наближається — арена більша.
    /// </summary>
    public class ResponsiveLayout : MonoBehaviour
    {
        public static ResponsiveLayout Instance { get; private set; }

        [SerializeField] private Camera worldCamera;
        [SerializeField] private RectTransform cardPanel;

        [Header("Вертикальний екран")]
        [SerializeField] private float portraitCameraSize = 22f;
        [SerializeField] private float portraitCameraY = -3.5f;

        [Header("Широкий екран")]
        [SerializeField] private float landscapeCameraSize = 18.4f;
        [SerializeField] private Vector2 landscapePanelSize = new Vector2(1100f, 420f);
        [SerializeField] private Vector2 landscapePanelOffset = new Vector2(-60f, -260f);

        private Vector2 portraitAnchorMin, portraitAnchorMax, portraitPivot, portraitPosition, portraitSize;
        private float appliedAspect = -1f;

        public bool IsLandscape { get; private set; }

        private void Awake()
        {
            Instance = this;
            portraitAnchorMin = cardPanel.anchorMin;
            portraitAnchorMax = cardPanel.anchorMax;
            portraitPivot = cardPanel.pivot;
            portraitPosition = cardPanel.anchoredPosition;
            portraitSize = cardPanel.sizeDelta;
        }

        private void LateUpdate()
        {
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 0.5625f;
            if (!Mathf.Approximately(aspect, appliedAspect)) Apply(aspect);
        }

        /// <summary>Застосувати розкладку для співвідношення сторін width / height.</summary>
        public void Apply(float aspect)
        {
            appliedAspect = aspect;
            IsLandscape = aspect > 1f;
            Vector3 cameraPosition = worldCamera.transform.position;

            if (IsLandscape)
            {
                worldCamera.orthographicSize = landscapeCameraSize;
                worldCamera.transform.position = new Vector3(cameraPosition.x, 0f, cameraPosition.z);

                cardPanel.anchorMin = cardPanel.anchorMax = new Vector2(1f, 0.5f);
                cardPanel.pivot = new Vector2(1f, 0.5f);
                cardPanel.sizeDelta = landscapePanelSize;
                cardPanel.anchoredPosition = landscapePanelOffset;
            }
            else
            {
                worldCamera.orthographicSize = portraitCameraSize;
                worldCamera.transform.position = new Vector3(cameraPosition.x, portraitCameraY, cameraPosition.z);

                cardPanel.anchorMin = portraitAnchorMin;
                cardPanel.anchorMax = portraitAnchorMax;
                cardPanel.pivot = portraitPivot;
                cardPanel.sizeDelta = portraitSize;
                cardPanel.anchoredPosition = portraitPosition;
            }

            // Тряска камери відштовхується від базової позиції — оновлюємо її.
            CameraShake shake = worldCamera.GetComponent<CameraShake>();
            if (shake != null) shake.SetBasePosition(worldCamera.transform.localPosition);
        }
    }
}
