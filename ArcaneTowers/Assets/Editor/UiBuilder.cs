using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static ArcaneTowers.EditorTools.EditorAssetUtils;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Створює інтерфейс гравця (розділ 10): таймер, енергію, 4 карти, наступну карту, підказку.
    /// Макет розрахований на вертикальний екран 1080×1920 і масштабується під інші розміри.
    /// </summary>
    public static class UiBuilder
    {
        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        private static readonly Color PanelColor = new Color(0.10f, 0.11f, 0.18f, 1f);
        private static readonly Color CardColor = new Color(0.20f, 0.22f, 0.33f, 1f);
        private static readonly Color EnergyColor = new Color(0.78f, 0.35f, 1f, 1f);
        private static readonly Color SelectedColor = new Color(1f, 0.85f, 0.3f, 1f);

        private const string KenneyUi = "Assets/Art/Kenney/UI";

        private static Font font;
        private static Sprite rounded;
        private static Sprite knob;

        /// <summary>Кнопка Kenney UI Pack заданого кольору (green, blue, yellow, grey, red).</summary>
        private static Sprite KenneyButton(string color) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{KenneyUi}/button_{color}.png");

        public static UIManager Build(Camera camera, GameManager game, MatchTimer timer, CardPlayer player,
            PlayerInputController input)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            CreateEventSystem();

            // Canvas у режимі Screen Space – Camera: UI рендериться камерою (і потрапляє на скріншоти).
            var canvasObject = new GameObject("UI", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 1000;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // орієнтуємось на висоту екрана
            canvasObject.AddComponent<GraphicRaycaster>();

            UIManager ui = canvasObject.AddComponent<UIManager>();
            RectTransform root = canvasObject.GetComponent<RectTransform>();

            // --- Таймер (вгорі по центру) ---
            RectTransform timerPanel = CreatePanel("TimerPanel", root, rounded, new Color(0f, 0f, 0f, 0.55f));
            Anchor(timerPanel, new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(240f, 80f));
            Text timerText = CreateText("TimerText", timerPanel, "4:00", 56, Color.white, TextAnchor.MiddleCenter);
            Stretch(timerText.rectTransform);

            Text doubleEnergy = CreateText("DoubleEnergyText", root, "Енергія ×2!", 34,
                new Color(1f, 0.6f, 1f), TextAnchor.MiddleCenter);
            Anchor(doubleEnergy.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(400f, 44f));
            doubleEnergy.enabled = false;

            // --- Нижня панель ---
            RectTransform bottom = CreatePanel("BottomPanel", root, null, PanelColor);
            bottom.anchorMin = new Vector2(0f, 0f);
            bottom.anchorMax = new Vector2(1f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = Vector2.zero;
            bottom.sizeDelta = new Vector2(0f, 400f);

            // Наступна карта.
            RectTransform next = CreatePanel("NextCard", bottom, rounded, CardColor);
            Anchor(next, new Vector2(0.5f, 0f), new Vector2(-445f, 120f), new Vector2(120f, 150f));
            Text nextLabel = CreateText("Label", next, "Далі", 26, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperCenter);
            Anchor(nextLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(120f, 34f));
            Image nextIcon = CreateImage("Icon", next, null, Color.white);
            Anchor(nextIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(96f, 96f));
            nextIcon.preserveAspect = true;

            // 4 карти в руці.
            var cardViews = new CardView[Deck.HandSize];
            for (int i = 0; i < Deck.HandSize; i++)
                cardViews[i] = CreateCard(bottom, i, new Vector2(-270f + i * 215f, 140f));

            // Енергія.
            RectTransform energyBar = CreatePanel("EnergyBar", bottom, rounded, new Color(0f, 0f, 0f, 0.6f));
            Anchor(energyBar, new Vector2(0.5f, 0f), new Vector2(50f, 335f), new Vector2(860f, 46f));

            // Простий квадратний спрайт: заокруглений 9-slice у режимі Filled дає розмитий край,
            // а без спрайта Image взагалі ігнорує fillAmount.
            Image energyFill = CreateImage("Fill", energyBar, SceneBuilder.Square, EnergyColor);
            Stretch(energyFill.rectTransform, 4f);
            energyFill.type = Image.Type.Filled;
            energyFill.fillMethod = Image.FillMethod.Horizontal;
            energyFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            energyFill.fillAmount = 0.5f;

            for (int i = 1; i < 10; i++) // поділки на кожну одиницю енергії
            {
                Image tick = CreateImage($"Tick_{i}", energyBar, null, new Color(0f, 0f, 0f, 0.45f));
                RectTransform r = tick.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(i / 10f, 0.5f);
                r.sizeDelta = new Vector2(3f, 38f);
                r.anchoredPosition = Vector2.zero;
            }

            Image energyBadge = CreateImage("EnergyBadge", bottom, knob, EnergyColor);
            Anchor(energyBadge.rectTransform, new Vector2(0.5f, 0f), new Vector2(-405f, 335f), new Vector2(76f, 76f));
            Text energyText = CreateText("EnergyText", energyBadge.rectTransform, "5", 44, Color.white, TextAnchor.MiddleCenter);
            Stretch(energyText.rectTransform);

            // Підказка над панеллю.
            Text hint = CreateText("HintText", root, "", 38, new Color(1f, 0.9f, 0.4f), TextAnchor.MiddleCenter);
            Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 450f), new Vector2(1000f, 60f));
            hint.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            // Великий відлік 3-2-1 по центру.
            Text countdown = CreateText("CountdownText", root, "3", 200, Color.white, TextAnchor.MiddleCenter);
            Anchor(countdown.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(800f, 260f));
            var countdownOutline = countdown.gameObject.AddComponent<Outline>();
            countdownOutline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            countdownOutline.effectDistance = new Vector2(4f, -4f);

            CreateResultScreen(root, game);
            Button menuSettingsButton = CreateMainMenu(root, game);
            CreateSettingsPanel(root, game, menuSettingsButton);

            // Розкладка під форму екрана: на широкому моніторі панель карт — праворуч від арени.
            ResponsiveLayout layout = canvasObject.AddComponent<ResponsiveLayout>();
            SetField(layout, "worldCamera", camera);
            SetField(layout, "cardPanel", bottom);

            SetField(ui, "game", game);
            SetField(ui, "countdownText", countdown);
            SetField(ui, "timer", timer);
            SetField(ui, "player", player);
            SetField(ui, "input", input);
            SetField(ui, "timerText", timerText);
            SetField(ui, "doubleEnergyText", doubleEnergy);
            SetField(ui, "energyFill", energyFill);
            SetField(ui, "energyText", energyText);
            SetList(ui, "cardViews", cardViews);
            SetField(ui, "nextCardIcon", nextIcon);
            SetField(ui, "hintText", hint);

            return ui;
        }

        private static CardView CreateCard(RectTransform parent, int index, Vector2 position)
        {
            var cardObject = new GameObject($"Card_{index}", typeof(RectTransform));
            var rect = cardObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Anchor(rect, new Vector2(0.5f, 0f), position, new Vector2(195f, 250f));

            CanvasGroup group = cardObject.AddComponent<CanvasGroup>();

            // Рамка вибору (позаду картки, трохи більша).
            Image frame = CreateImage("SelectionFrame", rect, rounded, SelectedColor);
            Stretch(frame.rectTransform, -8f);
            frame.gameObject.SetActive(false);

            Image background = CreateImage("Background", rect, rounded, CardColor);
            Stretch(background.rectTransform);
            background.raycastTarget = true;

            var button = cardObject.AddComponent<Button>();
            button.targetGraphic = background;

            Image icon = CreateImage("Icon", rect, null, Color.white);
            Anchor(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(160f, 150f));
            icon.preserveAspect = true;

            Text nameText = CreateText("Name", rect, "Карта", 30, Color.white, TextAnchor.MiddleCenter);
            Anchor(nameText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(190f, 40f));

            Image costBadge = CreateImage("CostBadge", rect, knob, EnergyColor);
            Anchor(costBadge.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -26f), new Vector2(58f, 58f));
            Text costText = CreateText("Cost", costBadge.rectTransform, "3", 36, Color.white, TextAnchor.MiddleCenter);
            Stretch(costText.rectTransform);

            Text keyHint = CreateText("Key", rect, (index + 1).ToString(), 24, new Color(1f, 1f, 1f, 0.45f), TextAnchor.UpperRight);
            Anchor(keyHint.rectTransform, new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(40f, 34f));

            CardView view = cardObject.AddComponent<CardView>();
            SetField(view, "button", button);
            SetField(view, "icon", icon);
            SetField(view, "nameText", nameText);
            SetField(view, "costText", costText);
            SetField(view, "selectionFrame", frame.gameObject);
            SetField(view, "canvasGroup", group);
            return view;
        }

        /// <summary>Екран результату: затемнення + панель із заголовком, підсумком і кнопкою Restart.</summary>
        private static void CreateResultScreen(RectTransform root, GameManager game)
        {
            var screenObject = new GameObject("ResultScreen", typeof(RectTransform));
            var screenRect = screenObject.GetComponent<RectTransform>();
            screenRect.SetParent(root, false);
            Stretch(screenRect);
            ResultScreen screen = screenObject.AddComponent<ResultScreen>();

            // Панель, яку показуємо в кінці матчу (на початку вимкнена).
            Image dim = CreateImage("Panel", screenRect, null, new Color(0f, 0f, 0f, 0.65f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true; // блокує кліки по полю

            RectTransform card = CreatePanel("Card", dim.rectTransform, rounded, PanelColor);
            Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(0f, 100f), new Vector2(900f, 640f));

            Text title = CreateText("Title", card, "VICTORY", 130, Color.white, TextAnchor.MiddleCenter);
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(880f, 160f));
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            titleOutline.effectDistance = new Vector2(4f, -4f);

            Text subtitle = CreateText("Subtitle", card, "", 38, Color.white, TextAnchor.MiddleCenter);
            Anchor(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -235f), new Vector2(860f, 50f));

            Text stats = CreateText("Stats", card, "", 32, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter);
            Anchor(stats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(860f, 100f));
            stats.lineSpacing = 1.2f;

            Button button = CreateButton("RestartButton", card, KenneyButton("green"), "Грати знову", 44,
                new Vector2(0.5f, 0f), new Vector2(-130f, 100f), new Vector2(380f, 110f));
            Button menuButton = CreateButton("MenuButton", card, KenneyButton("grey"), "Меню", 44,
                new Vector2(0.5f, 0f), new Vector2(225f, 100f), new Vector2(260f, 110f));

            dim.gameObject.SetActive(false); // показується лише в кінці матчу
            SetField(screen, "menuButton", menuButton);

            SetField(screen, "game", game);
            SetField(screen, "panel", dim.gameObject);
            SetField(screen, "titleText", title);
            SetField(screen, "subtitleText", subtitle);
            SetField(screen, "statsText", stats);
            SetField(screen, "restartButton", button);
        }

        /// <summary>Головне меню: назва, складність ШІ, «Грати», «Налаштування», «Вихід». Повертає кнопку налаштувань.</summary>
        private static Button CreateMainMenu(RectTransform root, GameManager game)
        {
            var menuObject = new GameObject("MainMenu", typeof(RectTransform));
            var menuRect = menuObject.GetComponent<RectTransform>();
            menuRect.SetParent(root, false);
            Stretch(menuRect);
            MainMenu menu = menuObject.AddComponent<MainMenu>();

            Image dim = CreateImage("Panel", menuRect, null, new Color(0.03f, 0.05f, 0.08f, 0.78f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Text title = CreateText("Title", dim.rectTransform, "ARCANE TOWERS", 104, new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter);
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(1060f, 160f));
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.25f, 0.1f, 0f, 1f);
            titleOutline.effectDistance = new Vector2(5f, -5f);

            Text subtitle = CreateText("Subtitle", dim.rectTransform, "Тактичний бій у реальному часі", 42,
                new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter);
            Anchor(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(1000f, 60f));

            Text difficultyLabel = CreateText("DifficultyLabel", dim.rectTransform, "Складність суперника", 40,
                Color.white, TextAnchor.MiddleCenter);
            Anchor(difficultyLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(900f, 60f));

            string[] names = { "Легкий", "Звичайний", "Складний" };
            string[] colors = { "green", "blue", "red" };
            var difficultyButtons = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                difficultyButtons[i] = CreateButton($"Difficulty_{i}", dim.rectTransform, KenneyButton(colors[i]), names[i], 38,
                    new Vector2(0.5f, 0.5f), new Vector2(-320f + i * 320f, 130f), new Vector2(290f, 100f));
            }

            Text hint = CreateText("DifficultyHint", dim.rectTransform, "", 32, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter);
            Anchor(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1000f, 50f));

            Button play = CreateButton("PlayButton", dim.rectTransform, KenneyButton("yellow"), "ГРАТИ", 64,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(520f, 150f));
            Button settings = CreateButton("SettingsButton", dim.rectTransform, KenneyButton("blue"), "Налаштування", 40,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -295f), new Vector2(420f, 100f));
            Button quit = CreateButton("QuitButton", dim.rectTransform, KenneyButton("grey"), "Вихід", 40,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -410f), new Vector2(320f, 100f));

            Text credits = CreateText("Credits", dim.rectTransform,
                "Графіка й звуки: Kenney.nl  •  Музика: RandomMind  (CC0)", 26,
                new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleCenter);
            Anchor(credits.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 450f), new Vector2(1000f, 40f));

            SetField(menu, "game", game);
            SetField(menu, "panel", dim.gameObject);
            SetField(menu, "playButton", play);
            SetField(menu, "quitButton", quit);
            SetList(menu, "difficultyButtons", difficultyButtons);
            SetField(menu, "difficultyHint", hint);
            return settings;
        }

        /// <summary>Панель налаштувань звуку + кнопка паузи (II) у лівому верхньому куті під час бою.</summary>
        private static void CreateSettingsPanel(RectTransform root, GameManager game, Button menuSettingsButton)
        {
            var settingsObject = new GameObject("SettingsPanel", typeof(RectTransform));
            var settingsRect = settingsObject.GetComponent<RectTransform>();
            settingsRect.SetParent(root, false);
            Stretch(settingsRect);
            SettingsPanel settings = settingsObject.AddComponent<SettingsPanel>();

            // Кнопка паузи в бою (поза панеллю, щоб була видна, коли панель закрита).
            Button pause = CreateButton("PauseButton", settingsRect, KenneyButton("grey"), "II", 44,
                new Vector2(0f, 1f), new Vector2(75f, -55f), new Vector2(100f, 90f));

            Image dim = CreateImage("Panel", settingsRect, null, new Color(0f, 0f, 0f, 0.7f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            RectTransform card = CreatePanel("Card", dim.rectTransform, rounded, PanelColor);
            Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(880f, 820f));

            Text title = CreateText("Title", card, "Налаштування", 72, new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter);
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(840f, 100f));

            // --- Музика ---
            Text musicLabel = CreateText("MusicLabel", card, "Гучність музики", 40, Color.white, TextAnchor.MiddleLeft);
            Anchor(musicLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-110f, -190f), new Vector2(560f, 50f));
            Text musicValue = CreateText("MusicValue", card, "100%", 40, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleRight);
            Anchor(musicValue.rectTransform, new Vector2(0.5f, 1f), new Vector2(260f, -190f), new Vector2(200f, 50f));
            Slider musicSlider = CreateSlider("MusicSlider", card, new Vector2(0f, -260f));
            Button musicToggle = CreateButton("MusicToggle", card, KenneyButton("blue"), "Вимкнути музику", 36,
                new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(520f, 90f));

            // --- Ефекти ---
            Text effectsLabel = CreateText("EffectsLabel", card, "Гучність звуків", 40, Color.white, TextAnchor.MiddleLeft);
            Anchor(effectsLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-110f, -470f), new Vector2(560f, 50f));
            Text effectsValue = CreateText("EffectsValue", card, "100%", 40, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleRight);
            Anchor(effectsValue.rectTransform, new Vector2(0.5f, 1f), new Vector2(260f, -470f), new Vector2(200f, 50f));
            Slider effectsSlider = CreateSlider("EffectsSlider", card, new Vector2(0f, -540f));

            // --- Кнопки ---
            Button close = CreateButton("CloseButton", card, KenneyButton("green"), "Продовжити", 42,
                new Vector2(0.5f, 0f), new Vector2(-150f, 100f), new Vector2(380f, 110f));
            Button exitToMenu = CreateButton("ExitToMenuButton", card, KenneyButton("grey"), "Меню", 42,
                new Vector2(0.5f, 0f), new Vector2(225f, 100f), new Vector2(260f, 110f));

            dim.gameObject.SetActive(false);

            SetField(settings, "game", game);
            SetField(settings, "panel", dim.gameObject);
            SetField(settings, "titleText", title);
            SetField(settings, "musicSlider", musicSlider);
            SetField(settings, "musicValueText", musicValue);
            SetField(settings, "musicToggleButton", musicToggle);
            SetField(settings, "musicToggleText", musicToggle.GetComponentInChildren<Text>());
            SetField(settings, "effectsSlider", effectsSlider);
            SetField(settings, "effectsValueText", effectsValue);
            SetField(settings, "closeButton", close);
            SetField(settings, "pauseButton", pause);
            SetField(settings, "menuSettingsButton", menuSettingsButton);
            SetField(settings, "exitToMenuButton", exitToMenu);
        }

        /// <summary>Повзунок 0..1: фон, заповнення і «ручка».</summary>
        private static Slider CreateSlider(string name, RectTransform parent, Vector2 position)
        {
            var sliderObject = new GameObject(name, typeof(RectTransform));
            var rect = sliderObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Anchor(rect, new Vector2(0.5f, 1f), position, new Vector2(720f, 44f));

            Image background = CreateImage("Background", rect, rounded, new Color(0f, 0f, 0f, 0.6f));
            Stretch(background.rectTransform);

            var fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(rect, false);
            Stretch(fillArea, 6f);
            Image fill = CreateImage("Fill", fillArea, rounded, EnergyColor);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(rect, false);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(28f, 0f);
            handleArea.offsetMax = new Vector2(-28f, 0f);
            Image handle = CreateImage("Handle", handleArea, knob, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(64f, 64f);
            handle.raycastTarget = true;

            var slider = sliderObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            background.raycastTarget = true; // клік по смузі теж пересуває повзунок
            return slider;
        }

        /// <summary>Кнопка з 9-slice спрайтом і підписом.</summary>
        private static Button CreateButton(string name, RectTransform parent, Sprite sprite, string label, int fontSize,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = CreateImage(name, parent, sprite != null ? sprite : rounded, Color.white);
            Anchor(image.rectTransform, anchor, position, size);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            // На світлих кнопках (сіра, жовта) — темний текст, на решті — білий.
            bool lightButton = sprite != null && (sprite.name.Contains("grey") || sprite.name.Contains("yellow"));
            Color textColor = lightButton ? new Color(0.22f, 0.2f, 0.18f) : Color.white;
            Text text = CreateText("Label", image.rectTransform, label, fontSize, textColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(0f, 6f); // трохи вище через «глибину» кнопки
            if (!lightButton)
                text.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.45f);
            return button;
        }

        private static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>(); // UI для нової Input System
        }

        // ---------- Допоміжні методи ----------

        private static RectTransform CreatePanel(string name, RectTransform parent, Sprite sprite, Color color)
        {
            Image image = CreateImage(name, parent, sprite, color);
            return image.rectTransform;
        }

        private static Image CreateImage(string name, RectTransform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            return image;
        }

        private static Text CreateText(string name, RectTransform parent, string value, int size, Color color, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
