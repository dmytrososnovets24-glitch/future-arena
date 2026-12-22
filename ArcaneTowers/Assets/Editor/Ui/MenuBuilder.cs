using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static ArcaneTowers.EditorTools.UiKit;
using Place = ArcaneTowers.ResponsiveLayout.Place;

namespace ArcaneTowers.EditorTools
{
    /// <summary>
    /// Головне меню поверх 3D-ангара: командир і валюта вгорі, чотири вкладки внизу (Сюжет, Карти, Бій, Квести),
    /// вікна профілю й відкриття скрині. Кожен блок має місце для широкого екрана 1920×1080 і для вертикального 1080×1920.
    /// </summary>
    public static class MenuBuilder
    {
        private static readonly Color Green = new Color(0.35f, 0.92f, 0.58f);
        private static readonly Color StripTop = new Color(0.07f, 0.12f, 0.22f, 0.97f), StripBottom = new Color(0.03f, 0.05f, 0.11f, 0.94f);
        private static readonly Color HeadTop = new Color(0.15f, 0.27f, 0.46f, 0.95f), HeadBottom = new Color(0.08f, 0.15f, 0.28f, 0.95f);
        private static readonly Color Plate = new Color(0.04f, 0.07f, 0.14f, 0.92f);

        // Висоти смуг: угорі й унизу екрана.
        private const float TopWide = 104f, TopTall = 250f, TabsWide = 112f, TabsTall = 140f;

        private static ResponsiveLayout layout;

        /// <summary>Повертає кнопку налаштувань: її слухає SettingsPanel.</summary>
        public static Button Build(Transform canvas, ResponsiveLayout screenLayout, GameManager game, MenuStage stage, List<CardData> cards)
        {
            layout = screenLayout;
            RectTransform root = Node("MainMenu", canvas).Stretch();
            MainMenu menu = root.gameObject.AddComponent<MainMenu>();
            RectTransform panel = Node("Panel", root).Stretch();

            Shade(panel);
            RectTransform dim = WindowBuilder.Dim("Dim", panel);
            dim.GetComponent<Image>().color = new Color(0.02f, 0.035f, 0.08f, 0.80f);
            CanvasGroup dimGroup = dim.Group();
            dimGroup.blocksRaycasts = false;

            RectTransform reward = Node("RewardWindow", root).Stretch();
            RectTransform story = View("StoryView", panel), collection = View("CardsView", panel), hangar = View("HangarView", panel), quests = View("QuestsView", panel);
            BuildStory(story, menu);
            BuildCards(collection, menu, cards);
            BuildHangar(hangar, menu, stage, BuildRewardWindow(reward), out Button play, out MenuTab[] difficulty, out Text hint);
            BuildQuests(quests, menu);

            BuildTopBar(root, panel, menu, out Button quit, out Button gear);
            MenuTab[] tabs = BuildTabs(panel);
            CanvasGroup toast = BuildToast(panel, out Text toastText);
            reward.SetAsLastSibling();

            Set(menu, "game", game, "panel", panel.gameObject, "playButton", play, "quitButton", quit, "difficultyButtons", difficulty,
                "difficultyHint", hint, "tabs", tabs, "tabViews", new[] { story, collection, hangar, quests }.Select(v => v.GetComponent<CanvasGroup>()).ToArray(),
                "dim", dimGroup, "toastGroup", toast, "toastText", toastText);
            return gear;
        }

        // ---------- Спільне ----------

        private static RectTransform View(string name, Transform parent)
        {
            RectTransform view = Node(name, parent).Stretch();
            view.Group();
            return view;
        }

        /// <summary>Блок на всю ширину екрана, притиснутий до верхнього або нижнього краю.</summary>
        private static Place Strip(bool top, float height) => new Place
        {
            anchorMin = new Vector2(0f, top ? 1f : 0f), anchorMax = new Vector2(1f, top ? 1f : 0f), pivot = top ? Top : Bottom,
            size = new Vector2(0f, height), scale = 1f
        };

        /// <summary>На всю ширину батька: відступи з боків, y — від верху, висота h.</summary>
        private static RectTransform Across(this RectTransform rect, float left, float y, float right, float h)
        {
            rect.anchorMin = TopLeft;
            rect.anchorMax = TopRight;
            rect.pivot = Top;
            rect.sizeDelta = new Vector2(-left - right, h);
            rect.anchoredPosition = new Vector2((left - right) * 0.5f, -y);
            return rect;
        }

        private static TechPanel Card(string name, Transform parent, Place wide, Place tall, float cut = 22f)
        {
            RectTransform rect = Node(name, parent);
            layout.Add(rect, wide, tall);
            return rect.Panel(new Vector4(cut, 0f, cut, 0f), PanelTop, PanelBottom, new Color(Neon.r, Neon.g, Neon.b, 0.42f), 2f);
        }

        private static TechPanel Fill(string name, Transform parent, Color top, Color bottom)
        {
            return Node(name, parent).Panel(Vector4.zero, top, bottom, Color.clear, 0f);
        }

        private static RectTransform Line(Transform parent, bool top, Color color, float height = 2f)
        {
            RectTransform line = Fill("Line", parent, color, color).rectTransform;
            line.anchorMin = new Vector2(0f, top ? 1f : 0f);
            line.anchorMax = new Vector2(1f, top ? 1f : 0f);
            line.pivot = top ? Top : Bottom;
            line.sizeDelta = new Vector2(0f, height);
            line.anchoredPosition = Vector2.zero;
            return line;
        }

        /// <summary>Тінь угорі й унизу: написи читаються поверх яскравого ангара.</summary>
        private static void Shade(Transform parent)
        {
            var clear = new Color(0.02f, 0.035f, 0.08f, 0f);
            layout.Add(Fill("ShadeBottom", parent, clear, new Color(0.02f, 0.035f, 0.08f, 0.94f)).rectTransform, Strip(false, 660f), Strip(false, 1000f));
            layout.Add(Fill("ShadeTop", parent, new Color(0.02f, 0.035f, 0.08f, 0.70f), clear).rectTransform, Strip(true, 420f), Strip(true, 760f));
        }

        /// <summary>Смужка прогресу з помітним тлом: видно, скільки ще лишилося.</summary>
        private static TechBar Progress(string name, Transform parent, int segments, float gap, float slant, Color from, Color to)
        {
            TechBar bar = Bar(name, parent, segments, gap, slant, from, to);
            Set(bar, "back", new Color(0.16f, 0.24f, 0.38f, 0.95f));
            return bar;
        }

        private static Text Fitted(string name, Transform parent, string value, int size, int minimum, Color color, TextAnchor align, bool heavy = true) =>
            Label(name, parent, value, size, color, align, heavy).Fit(minimum);

        // ---------- Верхня смуга ----------

        private static void BuildTopBar(RectTransform root, RectTransform panel, MainMenu menu, out Button quit, out Button gear)
        {
            TechPanel strip = Fill("TopBar", panel, StripTop, StripBottom);
            layout.Add(strip.rectTransform, Strip(true, TopWide), Strip(true, TopTall));
            Line(strip.transform, false, new Color(Neon.r, Neon.g, Neon.b, 0.75f));

            // --- Командир ---
            RectTransform profile = Node("Profile", strip.transform);
            layout.Add(profile, Spot(TopLeft, 22f, -8f, 452f, 88f), Spot(TopLeft, 22f, -18f, 452f, 88f, 1.28f));
            Button profileButton = profile.Panel(new Vector4(16f, 0f, 30f, 0f), new Color(0.13f, 0.22f, 0.37f, 0.9f), new Color(0.06f, 0.10f, 0.19f, 0.9f),
                new Color(Neon.r, Neon.g, Neon.b, 0.35f), 1.5f).Clickable();
            RectTransform frame = Node("Avatar", profile).At(Left, 0f, 0f, 88f, 88f);
            frame.Panel(new Vector4(16f, 0f, 16f, 0f), Neon, new Color(0.10f, 0.35f, 0.70f), new Color(0.75f, 0.95f, 1f), 2f);
            UiBuilder.Portrait(frame, 4f, 13f).sprite = IconStudio.Load("Avatar");
            Text name = Label("Name", profile, TopLeft, 152f, -10f, 200f, 32f, "КОМАНДИР", 23, Color.white, TextAnchor.MiddleLeft);
            name.rectTransform.pivot = TopLeft;
            Text xpText = Label("XpText", profile, TopRight, -26f, -14f, 150f, 26f, "0 / 100", 17, Muted, TextAnchor.MiddleRight, false);
            TechBar xpBar = Progress("Xp", profile, 10, 3f, 6f, new Color(0.10f, 0.50f, 0.95f), new Color(0.40f, 0.92f, 1f));
            xpBar.rectTransform.At(BottomLeft, 150f, 17f, 276f, 17f);
            TechIcon rank = Icon("Rank", profile, IconShape.Hexagon, new Color(1f, 0.90f, 0.62f));
            rank.rectTransform.At(Left, 78f, 0f, 68f, 68f);
            Icon("Inner", rank.transform, IconShape.Hexagon, new Color(0.72f, 0.38f, 0.05f)).rectTransform.At(Center, 0f, 0f, 58f, 58f);
            Text level = Label("Level", rank.transform, "1", 32, Color.white).Outlined(1.5f, 0.7f);
            level.rectTransform.Stretch(0f, 0f, 0f, 1f);

            // --- Валюта ---
            RectTransform money = Node("Currency", strip.transform);
            layout.Add(money, Spot(TopRight, -206f, -20f, 640f, 62f), Spot(Top, 0f, -152f, 640f, 62f, 1.5f));
            Text credits = Coin(money, 0, "Battery", Neon), crystals = Coin(money, 1, "Crystal", Violet), trophies = Coin(money, 2, "Trophy", Gold);

            gear = WindowBuilder.SquareButton("SettingsButton", strip.transform, IconShape.Gear, Neon);
            layout.Add((RectTransform)gear.transform, Spot(TopRight, -106f, -15f, 72f, 72f), Spot(TopRight, -130f, -24f, 72f, 72f, 1.32f));
            quit = WindowBuilder.SquareButton("QuitButton", strip.transform, IconShape.Door, Red);
            layout.Add((RectTransform)quit.transform, Spot(TopRight, -22f, -15f, 72f, 72f), Spot(TopRight, -22f, -24f, 72f, 72f, 1.32f));

            // --- Вікно профілю ---
            RectTransform shade = WindowBuilder.Dim("ProfileWindow", root);
            TechPanel window = WindowBuilder.Window("Window", shade, layout, 700f, 600f, 0f, 1.3f, Neon);
            WindowBuilder.Header(window.transform, "КОМАНДИР", 700f);
            Button close = WindowBuilder.CloseButton(window.transform);
            close.name = "ProfileClose";
            Text names = Label("Names", window.transform, Top, 0f, -112f, 600f, 330f, "", 27, Muted, TextAnchor.UpperLeft, false);
            Text values = Label("Values", window.transform, Top, 0f, -112f, 600f, 330f, "", 27, Color.white, TextAnchor.UpperRight);
            names.lineSpacing = values.lineSpacing = 1.62f;
            for (int i = 1; i < 6; i++)
                Fill("Row", window.transform, new Color(Neon.r, Neon.g, Neon.b, 0.14f), new Color(Neon.r, Neon.g, Neon.b, 0.14f)).rectTransform.At(Top, 0f, -100f - i * 52f, 600f, 2f);
            Button reset = ActionButton("ResetButton", window.transform, "СКИНУТИ ПРОГРЕС", 26, Red, out _);
            ((RectTransform)reset.transform).At(Bottom, 0f, 36f, 600f, 78f);

            Set(strip.gameObject.AddComponent<MenuTopBar>(), "menu", menu, "profileButton", profileButton, "levelText", level, "xpText", xpText, "xpBar", xpBar,
                "creditsText", credits, "crystalsText", crystals, "trophiesText", trophies, "profileWindow", shade.gameObject,
                "profileNames", names, "profileValues", values, "closeButton", close, "resetButton", reset);
            shade.gameObject.SetActive(false);
        }

        private static Text Coin(RectTransform parent, int index, string icon, Color accent)
        {
            RectTransform chip = Node(icon, parent).At(Left, index * 216f + 14f, 0f, 194f, 50f);
            chip.Panel(new Vector4(12f, 0f, 12f, 0f), new Color(0.02f, 0.04f, 0.09f, 0.95f), new Color(0.05f, 0.09f, 0.17f, 0.95f), new Color(accent.r, accent.g, accent.b, 0.5f), 1.5f);
            Picture("Icon", chip, IconStudio.Load(icon)).rectTransform.At(Left, -14f, 1f, 70f, 70f);
            Text text = Label("Value", chip, "0", 27, Color.white, TextAnchor.MiddleRight);
            text.rectTransform.Stretch(56f, 0f, 18f, 0f);
            return text;
        }

        // ---------- Вкладки внизу ----------

        private static MenuTab[] BuildTabs(RectTransform panel)
        {
            TechPanel strip = Fill("Tabs", panel, StripTop, StripBottom);
            layout.Add(strip.rectTransform, Strip(false, TabsWide), Strip(false, TabsTall));
            strip.raycastTarget = true;
            Line(strip.transform, true, new Color(Neon.r, Neon.g, Neon.b, 0.75f));

            string[] names = { "СЮЖЕТ", "КАРТИ", "БІЙ", "КВЕСТИ" }, icons = { "TabStory", "TabCards", "TabBattle", "TabQuests" };
            var tabs = new MenuTab[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                RectTransform rect = Node("Tab_" + icons[i], strip.transform);
                layout.Add(rect, Spot(Bottom, (i - 1.5f) * 252f, 0f, 246f, TabsWide - 2f), Spot(Bottom, (i - 1.5f) * 270f, 0f, 220f, 113f, 1.21f));
                TechPanel tab = rect.Panel(new Vector4(18f, 18f, 0f, 0f), PanelTop, PanelBottom, Neon, 2f);
                Button button = tab.Clickable(SoundId.Tab);
                Image icon = Picture("Icon", rect, IconStudio.Load(icons[i]));
                icon.rectTransform.At(Center, 0f, 17f, 84f, 84f);
                Text label = Label("Label", rect, Bottom, 0f, 7f, 240f, 30f, names[i], 21, Color.white).Outlined(1.5f, 0.6f);

                RectTransform badge = Node("Badge", rect).At(TopRight, -22f, 8f, 42f, 42f);
                Icon("Back", badge, IconShape.Hexagon, Red).rectTransform.Stretch();
                Text count = Label("Count", badge, "1", 21, Color.white);
                count.rectTransform.Stretch(0f, 0f, 0f, 1f);

                badge.gameObject.SetActive(false);

                tabs[i] = rect.gameObject.AddComponent<MenuTab>();
                Set(tabs[i], "button", button, "panel", tab, "label", label, "icon", icon.rectTransform, "lift", 13f, "accent", Neon,
                    "badge", badge.gameObject, "badgeText", count);
            }
            return tabs;
        }

        private static CanvasGroup BuildToast(RectTransform panel, out Text text)
        {
            RectTransform rect = Node("Toast", panel);
            layout.Add(rect, Spot(TopLeft, 494f, -12f, 586f, 80f), Spot(Top, 0f, -272f, 800f, 72f, 1.25f)); // на широкому екрані — вільне місце у верхній смузі
            rect.Panel(new Vector4(16f, 0f, 16f, 0f), new Color(0.10f, 0.24f, 0.42f, 0.98f), new Color(0.05f, 0.11f, 0.22f, 0.98f), new Color(0.65f, 0.93f, 1f), 2f)
                .WithGlow(new Color(Neon.r, Neon.g, Neon.b, 0.35f), 26f);
            text = Fitted("Text", rect, "", 25, 16, Color.white, TextAnchor.MiddleCenter);
            text.rectTransform.Stretch(24f, 4f, 24f, 4f);
            CanvasGroup group = rect.Group();
            group.blocksRaycasts = false;
            group.alpha = 0f;
            return group;
        }

        // ---------- «Бій»: ангар ----------

        private static void BuildHangar(RectTransform view, MainMenu menu, MenuStage stage, RewardWindow rewards, out Button play, out MenuTab[] difficulty, out Text hint)
        {
            // Мех ловить клік сам: невидимий прямокутник поверх нього.
            RectTransform touch = Node("MechTouch", view);
            layout.Add(touch, Spot(Center, 10f, 70f, 620f, 560f), Spot(Center, 0f, 40f, 640f, 760f));
            touch.gameObject.AddComponent<Image>().color = Color.clear;
            Button mechButton = touch.gameObject.AddComponent<Button>();
            mechButton.transition = Selectable.Transition.None;

            // --- Сектор кампанії ---
            TechPanel sector = Card("Sector", view, Spot(TopLeft, 28f, -128f, 424f, 336f), Spot(TopLeft, 22f, -270f, 424f, 336f, 1.05f));
            sector.WithBrackets(new Color(0.75f, 0.96f, 1f));
            Button sectorButton = sector.Clickable();
            RectTransform head = Node("Head", sector.transform).Across(2f, 2f, 2f, 48f);
            head.Panel(new Vector4(20f, 0f, 0f, 0f), HeadTop, HeadBottom, Color.clear, 0f);
            Text sectorTitle = Fitted("Title", head, "СЕКТОР", 22, 13, Color.white, TextAnchor.MiddleCenter);
            sectorTitle.rectTransform.Stretch(20f, 2f, 14f, 2f);
            RectTransform picture = Node("Picture", sector.transform).Across(14f, 60f, 14f, 170f);
            picture.Panel(new Vector4(0f, 0f, 0f, 0f), Color.black, Color.black, new Color(Neon.r, Neon.g, Neon.b, 0.5f), 1.5f);
            Image arena = UiBuilder.Portrait(picture, 2f, 0f);
            arena.sprite = IconStudio.Load("Arena");
            arena.rectTransform.Stretch(0f, -14f, 0f, -14f); // картинка вища за віконце: підлаштовуємо пропорції
            Text chapterTitle = Fitted("Chapter", sector.transform, "", 22, 14, Color.white, TextAnchor.MiddleLeft);
            chapterTitle.rectTransform.Across(18f, 236f, 18f, 30f);
            Text chapterReward = Fitted("Reward", sector.transform, "", 18, 13, new Color(1f, 0.86f, 0.52f), TextAnchor.MiddleLeft, false);
            chapterReward.rectTransform.Across(18f, 266f, 18f, 24f);
            TechBar storyBar = Progress("Progress", sector.transform, StoryCampaign.Chapters.Length, 5f, 7f, new Color(0.10f, 0.50f, 0.95f), new Color(0.40f, 0.92f, 1f));
            storyBar.rectTransform.Across(18f, 300f, 18f, 16f);

            // --- Квести коротко ---
            TechPanel questCard = Card("Quests", view, Spot(TopLeft, 28f, -482f, 424f, 120f), Spot(TopRight, -22f, -270f, 424f, 120f, 1.05f), 18f);
            Button questsButton = questCard.Clickable();
            Picture("Icon", questCard.transform, IconStudio.Load("TabQuests")).rectTransform.At(Left, 8f, 0f, 98f, 98f);
            Label("Title", questCard.transform, TopLeft, 112f, -12f, 280f, 34f, "КВЕСТИ", 27, Color.white, TextAnchor.MiddleLeft);
            Text questsText = Label("State", questCard.transform, TopLeft, 112f, -45f, 290f, 26f, "", 19, Muted, TextAnchor.MiddleLeft, false);
            TechBar questsBar = Progress("Progress", questCard.transform, PlayerProgress.QuestCount, 5f, 7f, new Color(0.05f, 0.45f, 0.36f), new Color(0.20f, 0.82f, 0.52f));
            questsBar.rectTransform.At(BottomLeft, 112f, 18f, 288f, 16f);

            // --- Підпис Меха з виноскою ---
            RectTransform tag = Node("MechTag", view);
            layout.Add(tag, Spot(Center, 340f, 362f, 290f, 74f), Spot(TopRight, -22f, -520f, 290f, 74f, 1.1f));
            tag.Panel(new Vector4(14f, 0f, 14f, 0f), new Color(0.07f, 0.14f, 0.26f, 0.92f), new Color(0.03f, 0.07f, 0.14f, 0.92f), new Color(Neon.r, Neon.g, Neon.b, 0.8f), 1.5f);
            Label("Name", tag, Center, 0f, 14f, 290f, 32f, "МЕХ-01 «РУЙНІВНИК»", 23, Color.white);
            Text mechLevel = Label("Level", tag, Center, 0f, -17f, 290f, 24f, "", 16, Neon);
            RectTransform leader = Fill("Leader", tag, Neon, Neon).rectTransform;
            layout.Add(leader, LeaderPlace(92f), LeaderPlace(100f));
            leader.localRotation = Quaternion.Euler(0f, 0f, 38f);
            Icon("Dot", leader, IconShape.Hexagon, Neon).rectTransform.At(Left, -7f, 0f, 14f, 14f);

            // --- Чотири слоти скринь ---
            var slots = new ChestSlot[PlayerProgress.ChestSlotCount];
            for (int i = 0; i < slots.Length; i++)
            {
                int column = i % 2, row = i / 2;
                slots[i] = BuildChest(view, i, Spot(TopRight, -28f - (1 - column) * 218f, -128f - row * 240f, 206f, 228f), Spot(Bottom, (i - 1.5f) * 262f, 166f, 206f, 228f, 1.21f));
            }

            // --- Складність і головна кнопка ---
            string[] names = { "ЛЕГКИЙ", "ЗВИЧАЙНИЙ", "СКЛАДНИЙ" };
            Color[] colors = { Green, Neon, Red };
            difficulty = new MenuTab[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                RectTransform rect = Node("Difficulty_" + i, view);
                layout.Add(rect, Spot(Bottom, (i - 1) * 176f, 290f, 170f, 48f), Spot(Bottom, (i - 1) * 220f, 690f, 170f, 48f, 1.26f));
                TechPanel tab = rect.Panel(new Vector4(12f, 0f, 12f, 0f), PanelTop, PanelBottom, Neon, 2f);
                Button button = tab.Clickable();
                Text label = Label("Label", rect, names[i], 19, Color.white);
                label.rectTransform.Stretch();
                difficulty[i] = rect.gameObject.AddComponent<MenuTab>();
                Set(difficulty[i], "button", button, "panel", tab, "label", label, "accent", colors[i]);
            }
            hint = Label("DifficultyHint", view, "", 20, new Color(0.85f, 0.92f, 1f), TextAnchor.MiddleCenter, false).Outlined(1.5f);
            layout.Add(hint.rectTransform, Spot(Bottom, 0f, 256f, 760f, 28f), Spot(Bottom, 0f, 644f, 760f, 28f, 1.3f));

            play = ActionButton("PlayButton", view, "БІЙ З ШІ", 58, Gold, out Text playText);
            layout.Add((RectTransform)play.transform, Spot(Bottom, 0f, 132f, 540f, 116f), Spot(Bottom, 0f, 478f, 540f, 116f, 1.28f));
            play.GetComponent<TechPanel>().WithBrackets(new Color(0.70f, 0.97f, 1f)).WithGlow(new Color(1f, 0.68f, 0.18f, 0.42f), 34f);
            playText.rectTransform.Stretch(128f, 4f, 34f, 4f);
            Picture("Icon", play.transform, IconStudio.Load("TabBattle")).rectTransform.At(Left, 26f, 2f, 118f, 118f);

            Set(view.gameObject.AddComponent<MenuHangar>(), "menu", menu, "sectorButton", sectorButton, "sectorTitle", sectorTitle, "chapterTitle", chapterTitle,
                "chapterReward", chapterReward, "storyBar", storyBar, "questsButton", questsButton, "questsText", questsText, "questsBar", questsBar,
                "mechButton", mechButton, "stage", stage, "mechLevel", mechLevel, "chests", slots,
                "chestSprites", ClosedChests,
                "openChestSprites", ChestSprites("ChestStarterOpen", "ChestCyberOpen", "ChestGoldenOpen", "ChestQuantumOpen"), "rewardWindow", rewards);
        }

        /// <summary>Виноска йде від лівого нижнього кута підпису до плеча Меха.</summary>
        private static Place LeaderPlace(float length) => new Place
        {
            anchorMin = BottomLeft, anchorMax = BottomLeft, pivot = Right, position = new Vector2(26f, 0f), size = new Vector2(length, 2f), scale = 1f
        };

        /// <summary>Закриті скрині в порядку ChestKind.</summary>
        public static Sprite[] ClosedChests => ChestSprites("ChestStarter", "ChestCyber", "ChestGolden", "ChestQuantum");

        private static Sprite[] ChestSprites(params string[] names) => names.Select(IconStudio.Load).ToArray();

        private static ChestSlot BuildChest(RectTransform view, int index, Place wide, Place tall)
        {
            TechPanel panel = Card("Chest_" + index, view, wide, tall, 18f);
            Button button = panel.Clickable();
            Icon("Empty", panel.transform, IconShape.Hexagon, new Color(Neon.r, Neon.g, Neon.b, 0.10f)).rectTransform.At(Top, 0f, -22f, 112f, 112f);
            Icon("Plus", panel.transform, IconShape.Plus, new Color(Neon.r, Neon.g, Neon.b, 0.30f)).rectTransform.At(Top, 0f, -56f, 44f, 44f);
            Image icon = Picture("Icon", panel.transform, null);
            icon.rectTransform.At(Top, 0f, 8f, 172f, 172f);
            Text title = Fitted("Title", panel.transform, "", 18, 12, Color.white, TextAnchor.MiddleCenter);
            title.rectTransform.At(Bottom, 0f, 53f, 192f, 26f);
            TechPanel action = Node("Action", panel.transform).At(Bottom, 0f, 11f, 180f, 40f)
                .Panel(new Vector4(10f, 0f, 10f, 0f), new Color(1f, 0.80f, 0.26f), new Color(0.88f, 0.50f, 0.08f), new Color(1f, 0.93f, 0.66f), 1.5f);
            Text text = Label("Label", action.transform, "", 18, Color.white);
            text.rectTransform.Stretch();
            var slot = panel.gameObject.AddComponent<ChestSlot>();
            Set(slot, "button", button, "panel", panel, "icon", icon, "title", title, "action", text, "actionPanel", action);
            return slot;
        }

        // ---------- «Сюжет» ----------

        private static void BuildStory(RectTransform view, MainMenu menu)
        {
            RectTransform list = Node("Chapters", view);
            layout.Add(list, Spot(TopLeft, 60f, -136f, 600f, 800f), Spot(Top, 0f, -282f, 1036f, 620f));
            Text heading = Label("Heading", list, "ОПЕРАЦІЯ «НЕОН»", 38, Color.white, TextAnchor.MiddleLeft);
            heading.rectTransform.Across(4f, 0f, 0f, 50f);
            Text progress = Label("Progress", list, "", 20, Neon, TextAnchor.MiddleRight);
            progress.rectTransform.Across(0f, 6f, 6f, 40f);

            var rows = new ChapterRow[StoryCampaign.Chapters.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                RectTransform rect = Node("Chapter_" + (i + 1), list);
                layout.Add(rect, RowPlace(66f + i * 147f, 135f), RowPlace(60f + i * 112f, 102f));
                TechPanel panel = rect.Panel(new Vector4(18f, 0f, 18f, 0f), PanelTop, PanelBottom, Neon, 2f);
                Button button = panel.Clickable();
                TechIcon badge = Icon("Badge", rect, IconShape.Hexagon, new Color(0.55f, 0.90f, 1f));
                badge.rectTransform.At(Left, 18f, 0f, 74f, 74f);
                Icon("Inner", badge.transform, IconShape.Hexagon, new Color(0.06f, 0.20f, 0.38f)).rectTransform.At(Center, 0f, 0f, 64f, 64f);
                Text number = Label("Number", badge.transform, "1", 34, Color.white);
                number.rectTransform.Stretch(0f, 0f, 0f, 1f);
                Text title = Fitted("Title", rect, "", 26, 16, Color.white, TextAnchor.LowerLeft);
                Middle(title.rectTransform, 110f, 17f, 84f, 40f);
                Text sector = Fitted("Sector", rect, "", 17, 12, Muted, TextAnchor.UpperLeft, false);
                Middle(sector.rectTransform, 110f, -20f, 84f, 28f);
                TechIcon state = Icon("State", rect, IconShape.Lock, Gold);
                state.rectTransform.At(Right, -22f, 0f, 42f, 42f);
                rows[i] = rect.gameObject.AddComponent<ChapterRow>();
                Set(rows[i], "button", button, "panel", panel, "number", number, "title", title, "sector", sector, "state", state);
            }

            // --- Брифінг ---
            TechPanel brief = Card("Briefing", view, Spot(TopRight, -60f, -136f, 1164f, 800f), Spot(Bottom, 0f, 164f, 1036f, 840f), 34f);
            brief.WithBrackets(new Color(0.75f, 0.96f, 1f));
            brief.raycastTarget = true;
            RectTransform cover = Node("Cover", brief.transform).Across(3f, 3f, 3f, 300f);
            Image arena = UiBuilder.Portrait(cover, 0f, 32f);
            arena.sprite = IconStudio.Load("Arena");
            arena.color = new Color(0.72f, 0.78f, 0.90f);
            arena.rectTransform.Stretch(0f, -130f, 0f, -130f);
            RectTransform shade = Fill("Shade", cover, new Color(0.03f, 0.06f, 0.12f, 0f), new Color(0.03f, 0.06f, 0.12f, 1f)).rectTransform.Stretch(0f, 0f, 0f, 90f);
            Line(cover, false, new Color(Neon.r, Neon.g, Neon.b, 0.55f));
            Text sectorText = Fitted("Sector", brief.transform, "", 24, 15, Neon, TextAnchor.LowerLeft);
            sectorText.rectTransform.Across(40f, 186f, 40f, 34f);
            Text titleText = Fitted("Title", brief.transform, "", 50, 28, Color.white, TextAnchor.MiddleLeft).Outlined();
            titleText.rectTransform.Across(38f, 222f, 40f, 68f);
            Text enemy = Fitted("Enemy", brief.transform, "", 25, 16, new Color(1f, 0.60f, 0.56f), TextAnchor.MiddleLeft);
            enemy.rectTransform.Across(40f, 320f, 40f, 36f);
            Text text = Fitted("Story", brief.transform, "", 28, 18, new Color(0.88f, 0.93f, 1f), TextAnchor.UpperLeft, false);
            text.rectTransform.Across(40f, 368f, 40f, 150f);
            text.lineSpacing = 1.12f;

            RectTransform goal = Node("Goal", brief.transform).Across(40f, 536f, 40f, 58f);
            goal.Panel(new Vector4(14f, 0f, 14f, 0f), new Color(0.08f, 0.15f, 0.27f, 0.95f), Plate, new Color(Neon.r, Neon.g, Neon.b, 0.30f), 1.5f);
            Icon("Icon", goal, IconShape.Swords, Gold).rectTransform.At(Left, 16f, 0f, 36f, 36f);
            Label("Caption", goal, Left, 64f, 0f, 90f, 40f, "МЕТА", 20, Gold, TextAnchor.MiddleLeft);
            Text goalText = Fitted("Text", goal, "", 24, 15, Color.white, TextAnchor.MiddleLeft, false);
            goalText.rectTransform.Stretch(150f, 4f, 20f, 4f);

            RectTransform prize = Node("Prize", brief.transform).At(BottomRight, -36f, 28f, 520f, 148f);
            Image chest = Picture("Chest", prize, null);
            chest.rectTransform.At(Right, 6f, 4f, 190f, 190f);
            Label("Caption", prize, TopRight, -188f, -18f, 330f, 32f, "НАГОРОДА", 20, Gold, TextAnchor.MiddleRight);
            Text rewardText = Label("Text", prize, TopRight, -188f, -50f, 330f, 70f, "", 25, Color.white, TextAnchor.UpperRight);
            rewardText.lineSpacing = 1.15f;

            Button start = ActionButton("StartMission", brief.transform, "ПОЧАТИ МІСІЮ", 36, Gold, out Text startText);
            ((RectTransform)start.transform).At(BottomLeft, 40f, 46f, 440f, 100f);

            Set(view.gameObject.AddComponent<MenuStory>(), "menu", menu, "chapters", rows, "progressText", progress, "sectorText", sectorText, "titleText", titleText,
                "enemyText", enemy, "storyText", text, "goalText", goalText, "rewardText", rewardText, "rewardChest", chest,
                "chestSprites", ChestSprites("ChestCyber", "ChestGolden", "ChestQuantum"), "startButton", start, "startText", startText);
        }

        /// <summary>Рядок списку на всю ширину: y — від верху, висота h.</summary>
        private static Place RowPlace(float y, float h) => new Place
        {
            anchorMin = TopLeft, anchorMax = TopRight, pivot = Top, position = new Vector2(0f, -y), size = new Vector2(0f, h), scale = 1f
        };

        // ---------- «Карти» ----------

        private const float TileWidth = 296f, TileHeight = 736f;

        private static void BuildCards(RectTransform view, MainMenu menu, List<CardData> cards)
        {
            RectTransform head = Node("Heading", view);
            layout.Add(head, Spot(Top, 0f, -122f, 1840f, 50f), Hidden);
            Text heading = Label("Title", head, "КОЛОДА", 38, Color.white, TextAnchor.MiddleLeft);
            heading.rectTransform.Stretch(4f, 0f, 0f, 0f);
            Text rule = Label("Rule", head, "Кожен рівень додає карті +5 % до HP і шкоди", 21, Muted, TextAnchor.MiddleRight, false);
            rule.rectTransform.Stretch(0f, 0f, 4f, 0f);

            var tiles = new CardTile[cards.Count];
            for (int i = 0; i < tiles.Length; i++)
            {
                // Місце задає обгортка: сама картка підстрибує після покращення.
                RectTransform place = Node("Place_" + i, view);
                layout.Add(place, Spot(Top, (i - 2.5f) * 309f, -186f, TileWidth, TileHeight), Spot(Top, (i % 3 - 1) * 348f, -272f - i / 3 * 752f, TileWidth, TileHeight, 1.005f));
                tiles[i] = BuildTile(place, cards[i]);
            }
            Set(view.gameObject.AddComponent<MenuCards>(), "menu", menu, "tiles", tiles);
        }

        private static CardTile BuildTile(RectTransform place, CardData card)
        {
            RectTransform rect = Node("Tile", place).Stretch();
            TechPanel body = rect.Panel(new Vector4(22f, 0f, 22f, 0f), PanelTop, PanelBottom, new Color(0.55f, 0.78f, 1f, 0.75f), 2f);
            body.raycastTarget = true;
            RectTransform window = Node("Picture", rect).Across(6f, 6f, 6f, 364f);
            Image portrait = UiBuilder.Portrait(window, 0f, 18f);
            Fill("Shade", window, new Color(0.03f, 0.05f, 0.11f, 0f), new Color(0.03f, 0.05f, 0.11f, 0.95f)).rectTransform.At(Bottom, 0f, 0f, TileWidth - 12f, 110f);
            Text name = Fitted("Name", window, card.displayName, 29, 17, Color.white, TextAnchor.LowerCenter).Outlined();
            name.rectTransform.At(Bottom, 0f, 8f, TileWidth - 32f, 44f);

            RectTransform chip = Node("Level", rect).At(TopRight, -6f, -6f, 132f, 34f);
            chip.Panel(new Vector4(0f, 0f, 0f, 16f), new Color(0.05f, 0.09f, 0.18f, 0.94f), new Color(0.03f, 0.05f, 0.11f, 0.94f), Color.clear, 0f);
            Text level = Label("Text", chip, "РІВЕНЬ 1", 18, Gold);
            level.rectTransform.Stretch(12f, 0f, 4f, 0f);

            TechIcon cost = Icon("Cost", rect, IconShape.Hexagon, new Color(0.93f, 0.82f, 1f));
            cost.rectTransform.At(TopLeft, -14f, 16f, 78f, 78f);
            Icon("Inner", cost.transform, IconShape.Hexagon, new Color(0.42f, 0.17f, 0.84f)).rectTransform.At(Center, 0f, 0f, 67f, 67f);
            Text costText = Label("Value", cost.transform, card.cost.ToString(), 39, Color.white).Outlined(1.5f, 0.7f);
            costText.rectTransform.Stretch(0f, 0f, 0f, 1f);

            // --- Таблиця параметрів ---
            for (int i = 0; i < 4; i += 2)
                Fill("Row", rect, new Color(0.35f, 0.60f, 0.95f, 0.13f), new Color(0.35f, 0.60f, 0.95f, 0.13f)).rectTransform.Across(8f, 378f + i * 34f, 8f, 34f);
            Text names = Label("StatNames", rect, "", 19, Muted, TextAnchor.UpperLeft, false);
            names.rectTransform.Across(22f, 383f, 0f, 140f);
            Text values = Label("StatValues", rect, "", 19, Color.white, TextAnchor.UpperRight);
            values.rectTransform.Across(0f, 383f, 22f, 140f);
            names.lineSpacing = values.lineSpacing = 1.51f;

            Text description = Fitted("Description", rect, card.description, 19, 13, new Color(0.80f, 0.87f, 0.96f), TextAnchor.MiddleCenter, false);
            description.rectTransform.Across(18f, 524f, 18f, 104f);

            TechPanel upgrade = Node("Upgrade", rect).At(Bottom, 0f, 18f, TileWidth - 36f, 78f)
                .Panel(new Vector4(14f, 14f, 14f, 14f), Gold, new Color(0.86f, 0.48f, 0.08f), new Color(1f, 0.93f, 0.66f), 2f);
            Button button = upgrade.Clickable();
            Label("Caption", upgrade.transform, Top, 0f, -7f, 240f, 26f, "ПОКРАЩИТИ", 19, new Color(0.10f, 0.08f, 0.10f, 0.85f));
            Text price = Label("Price", upgrade.transform, Bottom, 16f, 5f, 200f, 40f, "100", 31, Color.white);
            Picture("Battery", upgrade.transform, IconStudio.Load("Battery")).rectTransform.At(Left, 8f, 0f, 74f, 74f);

            TechPanel flash = Node("Flash", rect).Stretch().Panel(new Vector4(22f, 0f, 22f, 0f), Color.white, Color.white, Color.clear, 0f);
            flash.color = Color.clear;

            CardTile tile = rect.gameObject.AddComponent<CardTile>();
            Set(tile, "card", card, "button", button, "buttonPanel", upgrade, "portrait", portrait, "levelText", level, "nameText", name, "costText", costText,
                "statNames", names, "statValues", values, "description", description, "priceText", price, "flash", flash);
            return tile;
        }

        // ---------- «Квести» ----------

        private static void BuildQuests(RectTransform view, MainMenu menu)
        {
            RectTransform list = Node("Quests", view);
            layout.Add(list, Spot(Top, 0f, -136f, 1240f, 790f), Spot(Top, 0f, -290f, 1036f, 1100f));
            Text heading = Label("Heading", list, "ЗАВДАННЯ КОМАНДИРА", 38, Color.white, TextAnchor.MiddleLeft);
            heading.rectTransform.Across(4f, 0f, 0f, 50f);

            var rows = new QuestRow[PlayerProgress.QuestCount];
            string[] icons = { "TabBattle", "Trophy", "EnemyTower" };
            for (int i = 0; i < rows.Length; i++) rows[i] = BuildQuest(list, "Quest_" + i, icons[i], 72f + i * 164f, 72f + i * 196f);
            Text gift = Label("GiftHeading", list, "ПОСТАЧАННЯ", 28, Muted, TextAnchor.MiddleLeft);
            layout.Add(gift.rectTransform, RowPlace(570f, 40f), RowPlace(676f, 40f));
            QuestRow supply = BuildQuest(list, "Supply", "ChestStarter", 620f, 730f);
            Set(view.gameObject.AddComponent<MenuQuests>(), "menu", menu, "rows", rows, "supply", supply);
        }

        private static QuestRow BuildQuest(RectTransform list, string name, string icon, float wideY, float tallY)
        {
            RectTransform rect = Node(name, list);
            layout.Add(rect, RowPlace(wideY, 150f), RowPlace(tallY, 180f));
            TechPanel panel = rect.Panel(new Vector4(22f, 0f, 22f, 0f), PanelTop, PanelBottom, Neon, 2f);
            Picture("Icon", rect, IconStudio.Load(icon)).rectTransform.At(Left, 18f, 0f, 116f, 116f);

            // Текст і смужка — посередині висоти рядка, тягнуться на всю вільну ширину.
            Text title = Fitted("Title", rect, "", 30, 18, Color.white, TextAnchor.MiddleLeft);
            Middle(title.rectTransform, 152f, 42f, 470f, 40f);
            Text description = Fitted("Description", rect, "", 21, 14, Muted, TextAnchor.MiddleLeft, false);
            Middle(description.rectTransform, 152f, 8f, 470f, 30f);
            TechBar bar = Progress("Progress", rect, 1, 0f, 8f, new Color(0.05f, 0.45f, 0.36f), new Color(0.20f, 0.82f, 0.52f));
            Middle(bar.rectTransform, 152f, -34f, 490f, 26f);
            Text progress = Label("Value", bar.transform, "0 / 1", 18, Color.white).Outlined(1.2f, 0.8f);
            progress.rectTransform.Stretch(0f, 0f, 0f, 1f);

            Picture("Battery", rect, IconStudio.Load("Battery")).rectTransform.At(Right, -384f, 14f, 62f, 62f);
            Text credits = Label("Credits", rect, Right, -262f, 16f, 124f, 40f, "+100", 30, Color.white, TextAnchor.MiddleLeft);
            Text xp = Label("Xp", rect, Right, -262f, -28f, 176f, 28f, "", 19, Neon, TextAnchor.MiddleCenter, false);

            TechPanel plate = Node("Claim", rect).At(Right, -22f, 0f, 224f, 82f)
                .Panel(new Vector4(14f, 14f, 14f, 14f), Gold, new Color(0.86f, 0.48f, 0.08f), new Color(1f, 0.93f, 0.66f, 0.7f), 2f);
            Button button = plate.Clickable();
            Text action = Label("Label", plate.transform, "", 25, Color.white);
            action.rectTransform.Stretch();

            QuestRow row = rect.gameObject.AddComponent<QuestRow>();
            Set(row, "button", button, "panel", panel, "buttonPanel", plate, "title", title, "description", description, "bar", bar, "progress", progress,
                "credits", credits, "xp", xp, "action", action);
            return row;
        }

        /// <summary>Смуга посередині рядка: відступи з боків, y — зсув від середини, висота h.</summary>
        private static void Middle(RectTransform rect, float left, float y, float right, float h)
        {
            rect.anchorMin = Left;
            rect.anchorMax = Right;
            rect.pivot = Center;
            rect.sizeDelta = new Vector2(-left - right, h);
            rect.anchoredPosition = new Vector2((left - right) * 0.5f, y);
        }

        // ---------- Відкриття скрині ----------

        private static RewardWindow BuildRewardWindow(RectTransform root)
        {
            RectTransform dim = WindowBuilder.Dim("Panel", root);
            dim.GetComponent<Image>().color = new Color(0.015f, 0.03f, 0.07f, 0.88f);
            CanvasGroup group = dim.Group();
            RectTransform stage = Node("Stage", dim);
            layout.Add(stage, Spot(Center, 0f, 0f, 1000f, 1000f), Spot(Center, 0f, 0f, 1000f, 1000f, 1.06f));

            UiGlow rays = Node("Rays", stage).At(Center, 0f, 110f, 1200f, 1200f).gameObject.AddComponent<UiGlow>();
            rays.SetRays(14);
            rays.color = new Color(1f, 0.82f, 0.42f, 0.55f);
            UiGlow glow = Node("Glow", stage).At(Center, 0f, 110f, 760f, 760f).gameObject.AddComponent<UiGlow>();
            glow.color = new Color(1f, 0.74f, 0.32f, 0.55f);
            Image chest = Picture("Chest", stage, null);
            chest.rectTransform.At(Center, 0f, -108f, 420f, 420f);
            chest.rectTransform.pivot = Bottom; // стоїть на місці й росте вгору, коли відкривається
            UiGlow flash = Node("Flash", stage).At(Center, 0f, 110f, 1700f, 1700f).gameObject.AddComponent<UiGlow>();
            flash.color = new Color(1f, 0.97f, 0.86f, 0f);
            rays.raycastTarget = glow.raycastTarget = flash.raycastTarget = false;

            Text title = Label("Title", stage, Center, 0f, 428f, 1000f, 70f, "", 54, Color.white).Outlined(3f);
            var tiles = new RectTransform[3];
            var amounts = new Object[3];
            string[] icons = { "Battery", "Xp", "Crystal" }, captions = { "комірки", "досвід", "кристали" };
            for (int i = 0; i < 3; i++)
            {
                tiles[i] = WindowBuilder.RewardTile(stage, icons[i], captions[i], out amounts[i]);
                tiles[i].anchoredPosition = new Vector2((i - 1) * 204f, -196f);
            }
            Button close = ActionButton("ClaimButton", stage, "ЗАБРАТИ", 38, Gold, out _);
            ((RectTransform)close.transform).At(Center, 0f, -350f, 420f, 96f);

            RewardWindow window = root.gameObject.AddComponent<RewardWindow>();
            Set(window, "group", group, "chest", chest, "flash", flash, "rays", rays.rectTransform, "title", title, "rewards", tiles, "amounts", amounts, "closeButton", close);
            dim.gameObject.SetActive(false);
            return window;
        }
    }
}
