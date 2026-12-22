using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static ArcaneTowers.EditorTools.UiKit;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Інтерфейс бою (розділ 10): рахунок і таймер угорі, HP фортець по кутах, рука з карт і енергія внизу,
    /// відлік, оголошення, підказки, пауза, екран результату. Розміри — для екрана 1920×1080; для вертикального
    /// екрана блоки мають друге місце й масштаб.
    /// </summary>
    public static class UiBuilder
    {
        public static UIManager Build(CameraRig rig, GameManager game, MatchTimer timer, CardPlayer player, PlayerInputController input,
            out ResponsiveLayout layout, out Transform canvasRoot)
        {
            LoadFonts();
            Canvas canvas = CreateCanvas(rig, out CanvasScaler scaler);
            canvasRoot = canvas.transform;
            layout = canvas.gameObject.AddComponent<ResponsiveLayout>();
            Set(layout, "cameraRig", rig, "scaler", scaler);

            RectTransform battle = Node("Battle", canvas.transform).Stretch();
            UIManager ui = canvas.gameObject.AddComponent<UIManager>();
            Set(ui, "game", game, "timer", timer, "player", player, "input", input, "battleRoot", battle.gameObject);

            BuildScore(battle, layout, ui);
            BuildFortressStatus(battle, layout, Team.Player);
            BuildFortressStatus(battle, layout, Team.Enemy);
            BuildHand(battle, layout, ui);
            BuildHint(battle, layout, ui);
            BuildAnnouncer(battle, layout, game, timer);
            BuildCountdown(battle, game);
            return ui;
        }

        /// <summary>
        /// Інтерфейс малює окрема камера поверх 3D-сцени: сяйво й корекція кольору на нього не діють,
        /// тому текст і картки лишаються чіткими.
        /// </summary>
        private static Canvas CreateCanvas(CameraRig rig, out CanvasScaler scaler)
        {
            int layer = LayerMask.NameToLayer("UI");
            var cameraObject = new GameObject("UI Camera");
            cameraObject.transform.SetParent(rig.transform, false);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20f;
            camera.cullingMask = 1 << layer;
            camera.clearFlags = CameraClearFlags.Depth;
            var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderType = CameraRenderType.Overlay;
            data.renderPostProcessing = false;
            data.renderShadows = false;
            rig.Camera.cullingMask = ~(1 << layer);
            rig.Camera.GetComponent<UniversalAdditionalCameraData>().cameraStack.Add(camera);

            var go = new GameObject("Canvas") { layer = layer };
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>().pixelDragThreshold = 14;
            events.AddComponent<InputSystemUIInputModule>();
            return canvas;
        }

        // ---------- Рахунок і таймер ----------

        private static void BuildScore(RectTransform parent, ResponsiveLayout layout, UIManager ui)
        {
            RectTransform root = Node("Score", parent);
            layout.Add(root, Spot(Top, 0f, 0f, 700f, 130f), Spot(Top, 0f, -14f, 700f, 130f, 1.16f));

            Graphic[] playerIcons = ScoreSide(root, Team.Player, -1f);
            Graphic[] enemyIcons = ScoreSide(root, Team.Enemy, 1f);

            TechPanel middle = Node("Middle", root).At(Top, 0f, 6f, 232f, 84f)
                .Panel(new Vector4(0f, 0f, 24f, 24f), new Color(0.07f, 0.11f, 0.20f, 0.98f), new Color(0.03f, 0.05f, 0.11f, 0.98f), new Color(0.55f, 0.72f, 0.92f, 0.65f), 2f);
            Text left = Label("PlayerCount", middle.transform, Center, -52f, 2f, 70f, 70f, "0", 54, TeamColors.Player);
            Label("Dash", middle.transform, Center, 0f, 5f, 40f, 70f, ":", 42, Muted);
            Text right = Label("EnemyCount", middle.transform, Center, 52f, 2f, 70f, 70f, "0", 54, TeamColors.Enemy);

            TechPanel clock = Node("Timer", root).At(Top, 0f, -72f, 150f, 48f)
                .Panel(new Vector4(0f, 0f, 14f, 14f), new Color(0.05f, 0.08f, 0.15f, 0.98f), new Color(0.03f, 0.05f, 0.10f, 0.98f), new Color(0.55f, 0.72f, 0.92f, 0.4f), 1.5f);
            Text time = Label("Time", clock.transform, "4:00", 34, Color.white);
            time.rectTransform.Stretch(0f, 0f, 0f, 2f);

            TechPanel chip = Node("DoubleEnergy", root).At(Top, 0f, -124f, 190f, 34f)
                .Panel(new Vector4(10f, 10f, 10f, 10f), new Color(0.55f, 0.24f, 0.92f, 0.96f), new Color(0.30f, 0.10f, 0.60f, 0.96f), new Color(0.86f, 0.68f, 1f, 0.9f), 1.5f);
            chip.WithGlow(new Color(0.70f, 0.35f, 1f, 0.5f), 18f);
            Label("Label", chip.transform, "ЕНЕРГІЯ ×2", 20, Color.white).rectTransform.Stretch();

            TowerScoreView score = root.gameObject.AddComponent<TowerScoreView>();
            Set(score, "playerScore", playerIcons, "enemyScore", enemyIcons, "playerCount", left, "enemyCount", right);
            Set(ui, "timerText", time, "doubleEnergyChip", chip.gameObject);
        }

        /// <summary>Крило рахунку: три значки споруд суперника, що загоряються, коли їх зруйновано.</summary>
        private static Graphic[] ScoreSide(RectTransform root, Team team, float side)
        {
            Color color = TeamColors.Get(team);
            Color dark = Color.Lerp(color, new Color(0.03f, 0.05f, 0.12f), 0.72f);
            bool left = side < 0f;
            TechPanel wing = Node("Wing_" + team, root).At(Top, side * 212f, 4f, 256f, 68f)
                .Panel(new Vector4(0f, 0f, left ? 0f : 26f, left ? 26f : 0f), new Color(dark.r, dark.g, dark.b, 0.96f), new Color(0.03f, 0.05f, 0.11f, 0.96f),
                    new Color(color.r, color.g, color.b, 0.75f), 2f);
            var icons = new Graphic[3];
            for (int i = 0; i < 3; i++)
            {
                // Фортеця — ближче до рахунку: вона найважливіша.
                bool fortress = i == 2;
                float x = side * (72f - i * 62f) - side * 8f;
                TechIcon icon = Icon("Tower" + i, wing.transform, fortress ? IconShape.Fortress : IconShape.Tower, color);
                icon.rectTransform.At(Center, x, 2f, fortress ? 46f : 40f, fortress ? 46f : 40f);
                icons[i] = icon;
            }
            return icons;
        }

        /// <summary>Кут екрана: щит, ім'я й велика смужка HP фортеці (лише на широкому екрані).</summary>
        private static void BuildFortressStatus(RectTransform parent, ResponsiveLayout layout, Team team)
        {
            bool left = team == Team.Player;
            float s = left ? 1f : -1f;
            Vector2 corner = left ? TopLeft : TopRight, side = left ? Left : Right;
            Color color = TeamColors.Get(team);

            RectTransform root = Node("Status_" + team, parent);
            layout.Add(root, Spot(corner, s * 26f, -20f, 470f, 92f), Hidden);
            TechPanel plate = Node("Plate", root).At(side, s * 62f, 0f, 404f, 72f)
                .Panel(left ? new Vector4(0f, 0f, 26f, 0f) : new Vector4(0f, 0f, 0f, 26f), new Color(0.07f, 0.11f, 0.20f, 0.92f), new Color(0.03f, 0.05f, 0.11f, 0.92f),
                    new Color(color.r, color.g, color.b, 0.55f), 2f);
            Text name = Label("Name", plate.transform, side, s * 44f, 16f, 330f, 28f, "", 20, Color.white, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            TechBar bar = Bar("Hp", plate.transform, 6, 3f, left ? 7f : -7f, Color.Lerp(color, Color.black, 0.18f), color, 1f, !left);
            bar.rectTransform.At(side, s * 46f, -13f, 326f, 22f);
            Text hp = Label("HpText", bar.transform, "3000 / 3000", 17, Color.white).Outlined(1.2f, 0.8f);
            hp.rectTransform.Stretch(0f, 0f, 0f, 1f);

            TechIcon back = Icon("Badge", root, IconShape.Shield, Color.Lerp(color, Color.white, 0.25f));
            back.rectTransform.At(side, 0f, 0f, 96f, 96f);
            TechIcon inner = Icon("Inner", back.transform, IconShape.Shield, Color.Lerp(color, new Color(0.02f, 0.04f, 0.10f), 0.62f));
            inner.rectTransform.At(Center, 0f, 0f, 82f, 82f);
            TechIcon mark = Icon("Mark", back.transform, IconShape.Fortress, Color.Lerp(color, Color.white, 0.55f));
            mark.rectTransform.At(Center, 0f, 3f, 46f, 46f);

            FortressStatus status = root.gameObject.AddComponent<FortressStatus>();
            Set(status, "team", team, "bar", bar, "hpText", hp, "nameText", name);
        }

        // ---------- Рука й енергія ----------

        private const float CardWidth = 146f, CardHeight = 184f, CardGap = 12f;

        private static void BuildHand(RectTransform parent, ResponsiveLayout layout, UIManager ui)
        {
            RectTransform root = Node("Hand", parent);
            layout.Add(root, Spot(Bottom, 0f, 0f, 790f, 252f), Spot(Bottom, 0f, 22f, 790f, 252f, 1.33f));

            TechPanel back = Node("Panel", root).At(Bottom, 52f, -6f, 686f, 258f)
                .Panel(new Vector4(30f, 30f, 0f, 0f), new Color(0.08f, 0.14f, 0.25f, 0.90f), new Color(0.03f, 0.05f, 0.11f, 0.96f), new Color(Neon.r, Neon.g, Neon.b, 0.6f), 2.5f)
                .WithBrackets(new Color(0.75f, 0.96f, 1f, 1f));
            back.raycastTarget = true; // клік по панелі не ставить військо на поле під нею

            // --- Енергія ---
            TechBar energy = Bar("Energy", back.transform, 10, 5f, 10f, Violet, Violet, 0.45f);
            energy.rectTransform.At(Bottom, 24f, 20f, 566f, 26f);
            TechIcon badge = Icon("EnergyBadge", back.transform, IconShape.Hexagon, new Color(0.93f, 0.82f, 1f));
            badge.rectTransform.At(BottomLeft, 8f, 2f, 64f, 64f);
            TechIcon badgeInner = Icon("Inner", badge.transform, IconShape.Hexagon, new Color(0.40f, 0.16f, 0.80f));
            badgeInner.rectTransform.At(Center, 0f, 0f, 55f, 55f);
            Text energyText = Label("Value", badge.transform, "5", 32, Color.white).Outlined(1.5f, 0.7f);
            energyText.rectTransform.Stretch(0f, 0f, 0f, 1f);

            // --- Чотири карти ---
            RectTransform row = Node("Cards", back.transform).At(Bottom, 0f, 60f, CardWidth * 4f + CardGap * 3f, CardHeight);
            var views = new Object[4];
            for (int i = 0; i < 4; i++) views[i] = BuildCard(row, i);

            // --- Наступна карта ---
            RectTransform next = Node("Next", root).At(BottomLeft, 0f, 58f, 92f, 150f);
            Label("Label", next, Top, 0f, 0f, 92f, 26f, "ДАЛІ", 19, Color.white).Outlined();
            TechPanel frame = Node("Frame", next).At(Bottom, 0f, 0f, 88f, 114f).Panel(12f, new Color(0.55f, 0.72f, 0.92f, 0.8f));
            Image nextIcon = Portrait(frame.rectTransform, 5f, 9f);

            Set(ui, "energyBar", energy, "energyText", energyText, "energyBadge", badge.rectTransform, "cardViews", views, "nextCardIcon", nextIcon);
        }

        /// <summary>Портрет у рамці: маска зі зрізаними кутами й картинка всередині.</summary>
        public static Image Portrait(RectTransform frame, float margin, float cut)
        {
            RectTransform window = Node("Window", frame).Stretch(margin, margin, margin, margin);
            window.Panel(new Vector4(cut, 0f, cut, 0f), Color.white, Color.white, Color.clear, 0f);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Image image = Picture("Portrait", window, null);
            image.rectTransform.Stretch();
            image.preserveAspect = false;
            return image;
        }

        private static CardView BuildCard(RectTransform row, int index)
        {
            RectTransform root = Node("Card_" + index, row).At(BottomLeft, index * (CardWidth + CardGap), 0f, CardWidth, CardHeight);
            // Опора внизу посередині: вибрана карта росте вгору.
            root.pivot = Bottom;
            root.anchoredPosition += new Vector2(CardWidth * 0.5f, 0f);

            RectTransform selected = Node("Selected", root).Stretch(-3f, -3f, -3f, -3f);
            selected.Panel(new Vector4(19f, 0f, 19f, 0f), Color.clear, Color.clear, new Color(0.85f, 0.98f, 1f), 4f).WithGlow(new Color(Neon.r, Neon.g, Neon.b, 0.75f), 24f);

            TechPanel frame = Node("Frame", root).Stretch().Panel(new Vector4(17f, 0f, 17f, 0f), new Color(0.36f, 0.50f, 0.70f), new Color(0.15f, 0.23f, 0.38f), new Color(0.62f, 0.80f, 1f, 0.9f), 2f);
            Image portrait = Portrait(frame.rectTransform, 5f, 13f);
            var window = (RectTransform)portrait.transform.parent;

            // Темна завіса: скільки енергії ще бракує.
            var shade = Node("Shade", window).gameObject.AddComponent<Image>();
            shade.color = new Color(0.02f, 0.03f, 0.08f, 0.72f);
            shade.raycastTarget = false;
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(1f, 0f);
            shade.rectTransform.pivot = Bottom;
            shade.rectTransform.sizeDelta = Vector2.zero;

            RectTransform plate = Node("NamePlate", window);
            plate.anchorMin = Vector2.zero;
            plate.anchorMax = new Vector2(1f, 0f);
            plate.pivot = Bottom;
            plate.sizeDelta = new Vector2(0f, 36f);
            plate.Panel(Vector4.zero, new Color(0.03f, 0.05f, 0.11f, 0.80f), new Color(0.02f, 0.04f, 0.09f, 0.94f), Color.clear, 0f);
            Text name = Label("Name", plate, "", 18, Color.white).Fit(11);
            name.rectTransform.Stretch(5f, 2f, 5f, 2f);

            // Вартість — у шестикутнику.
            TechIcon cost = Icon("Cost", root, IconShape.Hexagon, new Color(0.93f, 0.82f, 1f));
            cost.rectTransform.At(TopLeft, -13f, 13f, 52f, 52f);
            TechIcon costInner = Icon("Inner", cost.transform, IconShape.Hexagon, new Color(0.42f, 0.17f, 0.84f));
            costInner.rectTransform.At(Center, 0f, 0f, 44f, 44f);
            Text costText = Label("Value", cost.transform, "3", 27, Color.white).Outlined(1.5f, 0.7f);
            costText.rectTransform.Stretch(0f, 0f, 0f, 1f);

            Button button = frame.Clickable();
            Object.DestroyImmediate(frame.GetComponent<PressEffect>()); // карта має власну анімацію
            CardView view = root.gameObject.AddComponent<CardView>();
            Set(view, "button", button, "icon", portrait, "nameText", name, "costText", costText, "selectionFrame", selected.gameObject,
                "shade", shade.rectTransform, "shadeHeight", CardHeight - 10f, "liftWhenSelected", 24f);
            return view;
        }

        // ---------- Підказка, оголошення, відлік ----------

        private static void BuildHint(RectTransform parent, ResponsiveLayout layout, UIManager ui)
        {
            RectTransform root = Node("Hint", parent);
            layout.Add(root, Spot(Bottom, 0f, 268f, 620f, 46f), Spot(Bottom, 0f, 380f, 620f, 46f, 1.35f));
            root.Panel(new Vector4(12f, 12f, 12f, 12f), new Color(0.05f, 0.08f, 0.15f, 0.92f), new Color(0.03f, 0.05f, 0.10f, 0.92f), new Color(Gold.r, Gold.g, Gold.b, 0.7f), 1.5f);
            Text text = Label("Text", root, "", 22, new Color(1f, 0.93f, 0.76f), TextAnchor.MiddleCenter, false).Fit(14);
            text.rectTransform.Stretch(14f, 2f, 14f, 2f);
            CanvasGroup group = root.Group();
            group.blocksRaycasts = false;
            Set(ui, "hintGroup", group, "hintText", text);
        }

        private static void BuildAnnouncer(RectTransform parent, ResponsiveLayout layout, GameManager game, MatchTimer timer)
        {
            RectTransform root = Node("Announcer", parent);
            // На вертикальному екрані плашка стоїть над рукою: угорі вона закривала б ворожу базу.
            layout.Add(root, Spot(Top, 0f, -196f, 760f, 104f), Spot(Bottom, 0f, 366f, 760f, 104f, 1.05f));
            RectTransform plate = Node("Plate", root).Stretch();
            TechPanel panel = plate.Panel(new Vector4(28f, 0f, 28f, 0f), new Color(0.07f, 0.11f, 0.21f, 0.93f), new Color(0.03f, 0.05f, 0.11f, 0.93f), Neon, 2.5f);
            panel.WithBrackets(Color.white);
            Text title = Label("Title", plate, Center, 0f, 14f, 720f, 54f, "", 44, Color.white).Outlined();
            Text subtitle = Label("Subtitle", plate, Center, 0f, -28f, 720f, 30f, "", 22, Muted, TextAnchor.MiddleCenter, false);
            CanvasGroup group = plate.Group();
            group.blocksRaycasts = false;
            Announcer announcer = root.gameObject.AddComponent<Announcer>();
            Set(announcer, "game", game, "timer", timer, "group", group, "plate", plate, "panel", panel, "title", title, "subtitle", subtitle);
        }

        private static void BuildCountdown(RectTransform parent, GameManager game)
        {
            RectTransform root = Node("Countdown", parent).Stretch();
            CanvasGroup group = root.Group();
            group.blocksRaycasts = false;
            RectTransform band = Node("Band", root);
            band.anchorMin = new Vector2(0f, 0.5f);
            band.anchorMax = new Vector2(1f, 0.5f);
            band.pivot = Center;
            band.sizeDelta = new Vector2(80f, 300f);
            band.anchoredPosition = new Vector2(0f, 60f);
            band.Panel(Vector4.zero, new Color(0.03f, 0.05f, 0.11f, 0.80f), new Color(0.03f, 0.05f, 0.11f, 0.80f), new Color(Neon.r, Neon.g, Neon.b, 0.75f), 3f);
            Text title = Label("Title", root, Center, 0f, 168f, 1040f, 52f, "", 40, Gold).Fit(24).Outlined();
            Text subtitle = Label("Subtitle", root, Center, 0f, 126f, 1040f, 34f, "", 25, Color.white, TextAnchor.MiddleCenter, false).Outlined(1.5f);
            Text number = Label("Number", root, Center, 0f, 14f, 1000f, 200f, "3", 180, Color.white).Outlined(4f);

            CountdownView view = root.gameObject.AddComponent<CountdownView>();
            Set(view, "game", game, "group", group, "band", band, "number", number, "title", title, "subtitle", subtitle);
        }

        // ---------- Стулки переходу ----------

        public static void BuildDoors(Transform canvas)
        {
            RectTransform root = Node("Doors", canvas).Stretch();
            RectTransform left = DoorHalf(root, Team.Player), right = DoorHalf(root, Team.Enemy);
            UiGlow flash = Node("Flash", root).At(Center, 0f, 0f, 520f, 2600f).gameObject.AddComponent<UiGlow>();
            flash.color = new Color(0.75f, 0.92f, 1f, 0f);
            flash.raycastTarget = false;
            ScreenDoors doors = root.gameObject.AddComponent<ScreenDoors>();
            Set(doors, "left", left, "right", right, "flash", flash);
        }

        /// <summary>Стулка кольору команди: ліва — синя, права — червона.</summary>
        private static RectTransform DoorHalf(RectTransform root, Team team)
        {
            bool left = team == Team.Player;
            RectTransform half = Node(left ? "Left" : "Right", root);
            half.anchorMin = new Vector2(0.5f, 0f);
            half.anchorMax = new Vector2(0.5f, 1f);
            half.pivot = left ? Right : Left; // край, що сходиться посередині
            DoorPanel door = half.gameObject.AddComponent<DoorPanel>();
            if (left) door.Setup(true, Neon, new Color(0.20f, 0.34f, 0.62f), new Color(0.07f, 0.12f, 0.27f));
            else door.Setup(false, new Color(1f, 0.42f, 0.34f), new Color(0.56f, 0.19f, 0.25f), new Color(0.23f, 0.07f, 0.13f));
            return half;
        }
    }
}
