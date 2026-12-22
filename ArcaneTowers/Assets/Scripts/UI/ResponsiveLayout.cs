using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Розкладка під форму екрана. Кожен блок інтерфейсу має два місця: для широкого екрана (монітор) і для
    /// вертикального (телефон). Скрипт перемикає їх, масштаб інтерфейсу й вигляд камери.
    /// </summary>
    public class ResponsiveLayout : MonoBehaviour
    {
        /// <summary>Місце блока: до якої точки екрана прив'язаний, де стоїть, якого розміру.</summary>
        [System.Serializable]
        public struct Place
        {
            public Vector2 anchorMin, anchorMax, pivot, position, size;
            public float scale;
            public bool hidden;
        }

        [System.Serializable]
        public class Block
        {
            public RectTransform target;
            public Place wide, tall;
        }

        public static ResponsiveLayout Instance { get; private set; }

        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private CanvasScaler scaler;
        [Tooltip("З якого співвідношення ширини до висоти вмикається широка розкладка")]
        [SerializeField] private float wideFromAspect = 1.1f;
        [SerializeField] private List<Block> blocks = new List<Block>();

        private static readonly Vector2 WideReference = new Vector2(1920f, 1080f), TallReference = new Vector2(1080f, 1920f);
        private float appliedAspect = -1f;

        public bool IsLandscape { get; private set; }

        /// <summary>Співвідношення сторін для знімків і тестів; 0 — брати з екрана.</summary>
        public float ForcedAspect { get; set; }

        private void Awake()
        {
            Instance = this;
            Apply(CurrentAspect); // ще до Start інших скриптів: на початку бою камера «прилітає» від цього виду
        }

        /// <summary>Додає блок з двома місцями (викликає будівник інтерфейсу).</summary>
        public void Add(RectTransform target, Place wide, Place tall) =>
            blocks.Add(new Block { target = target, wide = wide, tall = tall });

        private void LateUpdate()
        {
            float aspect = CurrentAspect;
            if (!Mathf.Approximately(aspect, appliedAspect)) Apply(aspect);
        }

        public float CurrentAspect => ForcedAspect > 0f ? ForcedAspect : Screen.width / (float)Mathf.Max(1, Screen.height);

        /// <summary>Застосувати розкладку для співвідношення сторін width / height.</summary>
        public void Apply(float aspect)
        {
            appliedAspect = aspect;
            IsLandscape = aspect >= wideFromAspect;
            scaler.referenceResolution = IsLandscape ? WideReference : TallReference;
            cameraRig.Apply(aspect, IsLandscape);

            foreach (Block block in blocks)
            {
                if (block.target == null) continue;
                Place p = IsLandscape ? block.wide : block.tall;
                if (block.wide.hidden || block.tall.hidden) block.target.gameObject.SetActive(!p.hidden);
                block.target.anchorMin = p.anchorMin;
                block.target.anchorMax = p.anchorMax;
                block.target.pivot = p.pivot;
                block.target.sizeDelta = p.size;
                block.target.anchoredPosition = p.position;
                block.target.localScale = Vector3.one * p.scale;
                if (block.target.TryGetComponent(out PressEffect press)) press.BaseScale = p.scale;
            }
        }
    }
}
