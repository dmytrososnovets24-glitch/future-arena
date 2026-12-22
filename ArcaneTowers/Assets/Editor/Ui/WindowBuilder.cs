using UnityEngine;
using UnityEngine.UI;
using static ArcaneTowers.EditorTools.UiKit;

namespace ArcaneTowers.EditorTools
{
    /// <summary>Вікна поверх гри: результат матчу, пауза й налаштування звуку, підтвердження виходу.</summary>
    public static class WindowBuilder
    {
        private static readonly Color DimColor = new Color(0.015f, 0.03f, 0.07f, 0.74f);

        /// <summary>Затемнення на весь екран: клік крізь нього не проходить.</summary>
        public static RectTransform Dim(string name, Transform parent)
        {
            RectTransform rect = Node(name, parent).Stretch();
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = DimColor;
            return rect;
        }

        public static TechPanel Window(string name, Transform parent, ResponsiveLayout layout, float width, float height, float y, float tallScale, Color accent)
        {
            RectTransform rect = Node(name, parent);
            layout.Add(rect, Spot(Center, 0f, y, width, height), Spot(Center, 0f, y, width, height, tallScale));
            TechPanel panel = rect.Panel(new Vector4(36f, 0f, 36f, 0f), new Color(0.09f, 0.15f, 0.27f, 0.98f), new Color(0.03f, 0.06f, 0.12f, 0.98f),
                new Color(accent.r, accent.g, accent.b, 0.85f), 3f);
            panel.WithBrackets(Color.Lerp(accent, Color.white, 0.6f)).WithGlow(new Color(accent.r, accent.g, accent.b, 0.22f), 46f);
            panel.raycastTarget = true;
            return panel;
        }

        /// <summary>Смуга заголовка вікна з підкресленням.</summary>
        public static Text Header(Transform window, string text, float width, float height = 84f)
        {
            RectTransform strip = Node("Header", window).At(Top, 0f, -3f, width - 6f, height);
            strip.Panel(new Vector4(34f, 0f, 0f, 0f), new Color(0.15f, 0.27f, 0.46f, 0.9f), new Color(0.08f, 0.14f, 0.26f, 0.9f), Color.clear, 0f);
            RectTransform line = Node("Line", strip).At(Bottom, 0f, 0f, width - 6f, 3f);
            line.Panel(Vector4.zero, Neon, Neon, Color.clear, 0f);
            Text title = Label("Title", strip, text, 42, Color.white, TextAnchor.MiddleLeft).Outlined();
            title.rectTransform.Stretch(44f, 0f, 90f, 0f);
            return title;
        }

        public static Button CloseButton(Transform window)
        {
            TechPanel panel = Node("Close", window).At(TopRight, -16f, -14f, 62f, 62f)
                .Panel(new Vector4(14f, 0f, 14f, 0f), new Color(0.75f, 0.20f, 0.24f), new Color(0.42f, 0.08f, 0.13f), new Color(1f, 0.62f, 0.60f, 0.9f), 2f);
            Icon("Icon", panel.transform, IconShape.Close, Color.white).rectTransform.At(Center, 0f, 0f, 34f, 34f);
            return panel.Clickable();
        }

        // ---------- Результат ----------

        public static ResultScreen BuildResult(Transform canvas, ResponsiveLayout layout, GameManager game)
        {
            RectTransform root = Node("ResultScreen", canvas).Stretch();
            RectTransform dim = Dim("Panel", root);
            CanvasGroup group = dim.Group();

            TechPanel window = Window("Window", dim, layout, 880f, 610f, -44f, 1.14f, Gold);
            Text title = Label("Title", window.transform, Top, 0f, 78f, 1000f, 150f, "VICTORY", 138, Gold).Outlined(5f);
            Text subtitle = Label("Subtitle", window.transform, Top, 0f, -78f, 820f, 40f, "", 30, Color.white, TextAnchor.MiddleCenter, false);

            // --- Рахунок ---
            RectTransform score = Node("Score", window.transform).At(Top, 0f, -132f, 820f, 150f);
            CanvasGroup scoreStep = score.Group();
            Text player = ScoreSide(score, Team.Player, -1f);
            Text enemy = ScoreSide(score, Team.Enemy, 1f);
            Label("Dash", score, Center, 0f, 14f, 60f, 100f, ":", 74, Muted);
            Text hp = Label("Hp", score, Bottom, 0f, -8f, 800f, 32f, "", 22, Muted, TextAnchor.MiddleCenter, false);

            // --- Нагороди ---
            RectTransform rewards = Node("Rewards", window.transform).At(Top, 0f, -304f, 800f, 132f);
            CanvasGroup rewardStep = rewards.Group();
            var row = rewards.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 16f;
            row.childControlWidth = row.childControlHeight = row.childForceExpandWidth = row.childForceExpandHeight = false;
            var tiles = new Object[4];
            var texts = new Object[4];
            string[] icons = { "Battery", "Xp", "Trophy", "ChestCyber" };
            string[] captions = { "комірки", "досвід", "кубки", "у слот ангара" };
            for (int i = 0; i < 4; i++) tiles[i] = RewardTile(rewards, icons[i], captions[i], out texts[i]);
            Text extra = Label("Extra", window.transform, Bottom, 0f, 132f, 820f, 34f, "", 25, Gold);

            // --- Кнопки ---
            RectTransform buttons = Node("Buttons", window.transform).At(Bottom, 0f, 34f, 800f, 88f);
            CanvasGroup buttonStep = buttons.Group();
            Button restart = ActionButton("RestartButton", buttons, "ГРАТИ ЗНОВУ", 34, Gold, out _);
            ((RectTransform)restart.transform).At(Center, -140f, 0f, 420f, 86f);
            Button menu = ActionButton("MenuButton", buttons, "МЕНЮ", 32, Neon, out _);
            ((RectTransform)menu.transform).At(Center, 222f, 0f, 260f, 86f);

            ResultScreen screen = root.gameObject.AddComponent<ResultScreen>();
            Set(screen, "game", game, "group", group, "window", window, "titleText", title, "subtitleText", subtitle,
                "playerScore", player, "enemyScore", enemy, "hpText", hp, "rewards", tiles, "rewardTexts", texts, "extraText", extra,
                "chestIcon", rewards.Find("ChestCyber/Icon").GetComponent<Image>(), "chestSprites", MenuBuilder.ClosedChests,
                "steps", new Object[] { scoreStep, rewardStep, buttonStep }, "restartButton", restart, "menuButton", menu);
            dim.gameObject.SetActive(false);
            return screen;
        }

        private static Text ScoreSide(RectTransform parent, Team team, float side)
        {
            Color color = TeamColors.Get(team), dark = Color.Lerp(color, new Color(0.03f, 0.05f, 0.12f), 0.70f);
            bool left = side < 0f;
            TechPanel plate = Node("Side_" + team, parent).At(Top, side * 214f, 0f, 336f, 104f)
                .Panel(new Vector4(left ? 26f : 0f, left ? 0f : 26f, 0f, 0f), new Color(dark.r, dark.g, dark.b, 1f), new Color(0.03f, 0.05f, 0.11f, 1f),
                    new Color(color.r, color.g, color.b, 0.7f), 2f).WithSlant(left ? 26f : -26f);
            Icon("Icon", plate.transform, IconShape.Tower, Color.Lerp(color, Color.white, 0.2f)).rectTransform.At(Center, side * 100f, 4f, 56f, 56f);
            Label("Name", plate.transform, Bottom, side * 100f, 6f, 160f, 24f, left ? "ТИ" : "СУПЕРНИК", 17, Muted);
            return Label("Value", plate.transform, Center, -side * 74f, 0f, 140f, 100f, "0", 78, Color.Lerp(color, Color.white, 0.12f)).Outlined(3f);
        }

        public static RectTransform RewardTile(Transform parent, string icon, string caption, out Object text)
        {
            RectTransform tile = Node(icon, parent).At(Center, 0f, 0f, 168f, 128f);
            tile.Panel(new Vector4(14f, 0f, 14f, 0f), new Color(0.13f, 0.21f, 0.36f, 1f), new Color(0.06f, 0.10f, 0.19f, 1f), new Color(Neon.r, Neon.g, Neon.b, 0.35f), 1.5f);
            Picture("Icon", tile, IconStudio.Load(icon)).rectTransform.At(Top, 0f, 2f, 82f, 82f);
            text = Label("Amount", tile, Bottom, 0f, 22f, 160f, 32f, "+0", 27, Color.white).Outlined(1.5f);
            Label("Caption", tile, Bottom, 0f, 5f, 160f, 20f, caption, 15, Muted, TextAnchor.MiddleCenter, false);
            return tile;
        }

        // ---------- Пауза й налаштування ----------

        public static SettingsPanel BuildSettings(Transform canvas, ResponsiveLayout layout, GameManager game, Button menuSettingsButton)
        {
            RectTransform root = Node("SettingsPanel", canvas).Stretch();

            // Кнопки в бою стоять обабіч рахунку.
            Button pause = SquareButton("PauseButton", root, IconShape.Pause, Neon);
            layout.Add((RectTransform)pause.transform, Spot(TopLeft, 510f, -22f, 72f, 72f), Spot(TopLeft, 18f, -20f, 72f, 72f, 1.35f));
            Button exit = SquareButton("BattleExitButton", root, IconShape.Door, Red);
            layout.Add((RectTransform)exit.transform, Spot(TopRight, -510f, -22f, 72f, 72f), Spot(TopRight, -18f, -20f, 72f, 72f, 1.35f));

            // --- Вікно паузи ---
            RectTransform dim = Dim("Panel", root);
            TechPanel window = Window("Window", dim, layout, 760f, 780f, 0f, 1.25f, Neon);
            Text title = Header(window.transform, "НАЛАШТУВАННЯ", 760f);
            Button cross = CloseButton(window.transform);

            Slider music = VolumeRow(window.transform, "Гучність музики", -112f, out Text musicValue);
            Button toggleButton = OptionButton("MusicToggle", window.transform, -222f, "Вимкнути музику", out Text toggleText);
            Slider effects = VolumeRow(window.transform, "Гучність звуків", -306f, out Text effectsValue);
            Button graphics = OptionButton("GraphicsButton", window.transform, -424f, "Графіка: авто", out Text graphicsText);

            Button close = ActionButton("CloseButton", window.transform, "ПРОДОВЖИТИ", 34, Gold, out _);
            ((RectTransform)close.transform).At(Bottom, 0f, 138f, 640f, 88f);
            Button restart = ActionButton("RestartBattleButton", window.transform, "ПОЧАТИ ЗАНОВО", 26, Neon, out _);
            ((RectTransform)restart.transform).At(Bottom, -164f, 40f, 312f, 78f);
            Button toMenu = ActionButton("ExitToMenuButton", window.transform, "ВИЙТИ В МЕНЮ", 26, Red, out _);
            ((RectTransform)toMenu.transform).At(Bottom, 164f, 40f, 312f, 78f);
            Button reset = ActionButton("ResetProgressButton", window.transform, "СКИНУТИ ПРОГРЕС", 26, Red, out _);
            ((RectTransform)reset.transform).At(Bottom, 0f, 40f, 640f, 78f);

            // --- Підтвердження виходу з бою ---
            RectTransform confirm = Dim("ExitConfirmPanel", root);
            TechPanel question = Window("Window", confirm, layout, 720f, 350f, 0f, 1.3f, Red);
            Header(question.transform, "ВИЙТИ З БОЮ?", 720f);
            Text details = Label("Details", question.transform, Center, 0f, 18f, 620f, 90f, "Бій буде перервано, перемогу не зарахують.", 27, Color.white, TextAnchor.MiddleCenter, false).Fit(18);
            details.lineSpacing = 1.1f;
            Button yes = ActionButton("ConfirmExitYes", question.transform, "ВИЙТИ В МЕНЮ", 27, Red, out _);
            ((RectTransform)yes.transform).At(Bottom, -166f, 38f, 312f, 84f);
            Button no = ActionButton("ConfirmExitNo", question.transform, "ДАЛІ В БІЙ", 27, Gold, out _);
            ((RectTransform)no.transform).At(Bottom, 166f, 38f, 312f, 84f);

            SettingsPanel settings = root.gameObject.AddComponent<SettingsPanel>();
            Set(settings, "game", game, "panel", dim.gameObject, "titleText", title, "musicSlider", music, "musicValueText", musicValue,
                "musicToggleButton", toggleButton, "musicToggleText", toggleText, "graphicsButton", graphics, "graphicsText", graphicsText, "effectsSlider", effects, "effectsValueText", effectsValue,
                "closeButton", close, "crossButton", cross, "pauseButton", pause, "battleExitButton", exit, "menuSettingsButton", menuSettingsButton,
                "exitToMenuButton", toMenu, "restartBattleButton", restart, "resetProgressButton", reset, "exitConfirmPanel", confirm.gameObject,
                "confirmExitYesButton", yes, "confirmExitNoButton", no);
            dim.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
            return settings;
        }

        public static Button SquareButton(string name, Transform parent, IconShape shape, Color accent)
        {
            TechPanel panel = Node(name, parent).Panel(new Vector4(16f, 0f, 16f, 0f), Color.Lerp(accent, new Color(0.05f, 0.08f, 0.16f), 0.62f),
                Color.Lerp(accent, new Color(0.03f, 0.05f, 0.10f), 0.84f), new Color(accent.r, accent.g, accent.b, 0.85f), 2f);
            Icon("Icon", panel.transform, shape, Color.Lerp(accent, Color.white, 0.75f)).rectTransform.At(Center, 0f, 0f, 38f, 38f);
            return panel.Clickable();
        }

        /// <summary>Широка кнопка-перемикач у вікні налаштувань.</summary>
        private static Button OptionButton(string name, Transform window, float y, string label, out Text text)
        {
            TechPanel panel = Node(name, window).At(Top, 0f, y, 640f, 58f)
                .Panel(new Vector4(12f, 0f, 12f, 0f), new Color(0.18f, 0.29f, 0.48f), new Color(0.10f, 0.16f, 0.29f), new Color(0.50f, 0.72f, 0.95f, 0.6f), 1.5f);
            text = Label("Label", panel.transform, label, 25, Color.white);
            text.rectTransform.Stretch();
            return panel.Clickable();
        }

        /// <summary>Рядок гучності: підпис, відсотки й повзунок.</summary>
        private static Slider VolumeRow(Transform window, string label, float y, out Text value)
        {
            RectTransform row = Node(label, window).At(Top, 0f, y, 640f, 100f);
            Label("Label", row, TopLeft, 0f, 0f, 400f, 40f, label, 28, Color.white, TextAnchor.MiddleLeft, false);
            value = Label("Value", row, TopRight, 0f, 0f, 200f, 40f, "100%", 28, Neon, TextAnchor.MiddleRight);

            RectTransform track = Node("Slider", row).At(Bottom, 0f, 6f, 640f, 40f);
            TechPanel back = Node("Back", track).Stretch(0f, 9f, 0f, 9f)
                .Panel(new Vector4(6f, 6f, 6f, 6f), new Color(0.02f, 0.04f, 0.08f), new Color(0.05f, 0.08f, 0.15f), new Color(0.40f, 0.58f, 0.82f, 0.6f), 1.5f);
            back.raycastTarget = true; // клік по смузі теж пересуває повзунок
            RectTransform fillArea = Node("FillArea", track).Stretch(4f, 13f, 4f, 13f);
            RectTransform fill = Node("Fill", fillArea);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.sizeDelta = Vector2.zero;
            fill.Panel(new Vector4(4f, 4f, 4f, 4f), new Color(0.45f, 0.92f, 1f), new Color(0.12f, 0.52f, 0.95f), Color.clear, 0f);
            RectTransform handleArea = Node("HandleArea", track).Stretch(16f, 0f, 16f, 0f);
            TechIcon handle = Icon("Handle", handleArea, IconShape.Hexagon, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(46f, 4f);
            handle.raycastTarget = true;
            Icon("Inner", handle.transform, IconShape.Hexagon, new Color(0.10f, 0.42f, 0.80f)).rectTransform.At(Center, 0f, 0f, 30f, 30f);

            Slider slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            var navigation = slider.navigation;
            navigation.mode = Navigation.Mode.None;
            slider.navigation = navigation;
            return slider;
        }
    }
}
