using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LostSalvage
{
    // 화면 구성은 UI Toolkit, 색상과 배치는 LevelZeroUI.uss에서 관리한다.
    public sealed class LevelZeroInterface : MonoBehaviour
    {
        private BackroomsLevelZero game;
        private UIDocument document;
        private PanelSettings panel;
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private VisualElement chargingGlow;
        private float chargingStarted = float.NegativeInfinity;
        private Font bodyFont;
        private Font displayFont;
        private VisualElement root;
        private VisualElement menu;
        private VisualElement mainMenu;
        private VisualElement guideScreen;
        private Label guideGoal;
        private VisualElement hud;
        private VisualElement controls;
        private VisualElement torchIndicator;
        private VisualElement staminaFill;
        private VisualElement batteryFill;
        private VisualElement transition;
        private VisualElement clearScreen;
        private Label clearDay;
        private VisualElement gameOverScreen;
        private Label gameOverReason;
        private VisualElement damageOverlay;
        private readonly VisualElement[] damageLayers = new VisualElement[3];
        private float displayedDamage;
        private Label eyebrow;
        private Label footerLocation;
        private Label description;
        private Label torchStatus;
        private Label firstHint;
        private Label locationNumber;
        private Label locationTitle;
        private Label locationSubtitle;
        private Label doorPrompt;
        private Label dayLabel;
        private Label inventoryLabel;
        private Label transitionLabel;
        private Button controlsButton;
        private Button easyDifficultyButton;
        private Button hardDifficultyButton;
        private bool controlsOpen;

        public void Initialize(BackroomsLevelZero owner)
        {
            game = owner;
            CreateDocument();
            CreateMenu();
            CreateMainMenu();
            CreateChargingGlow();
            CreateDamageOverlay();
            CreateHud();
            CreateGuide();
            CreateTransition();
            CreateClearScreen();
            gameOverScreen = AddContainer(root, "game-over-screen");
            gameOverScreen.name = "game-over-screen";
            AddLabel(gameOverScreen, "GAME OVER", "game-over-title");
            gameOverReason = AddLabel(gameOverScreen, "", "game-over-reason");
            gameOverReason.name = "game-over-reason";
            root.RegisterCallback<GeometryChangedEvent>(OnScreenSizeChanged);
            Refresh();
        }

        private void CreateDocument()
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.name = "Level 0 UI";
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("LevelZeroTheme");
            document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.sortingOrder = 10;
            root = document.rootVisualElement;
            root.name = "level-zero-interface";
            root.AddToClassList("level-zero");
            root.styleSheets.Add(Resources.Load<StyleSheet>("LevelZeroUI"));
            bodyFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Segoe UI" }, 20);
            displayFont = Font.CreateDynamicFontFromOSFont("Segoe UI", 112);
            root.style.unityFontDefinition = FontDefinition.FromFont(bodyFont);
            root.pickingMode = PickingMode.Ignore;
        }

        private void CreateMenu()
        {
            menu = AddContainer(root, "menu");
            menu.name = "menu";
            CreateMenuBackground();
            VisualElement brand = AddContainer(menu, "brand");
            AddLabel(brand, "L O S T   S A L V A G E", "brand-name");
            VisualElement body = AddContainer(menu, "menu-body");
            eyebrow = AddLabel(body, "THE BACKROOMS   /   SHELTER", "eyebrow");
            Label menuTitle = AddLabel(body, "PAUSED", "display-title");
            menuTitle.style.unityFontDefinition = FontDefinition.FromFont(displayFont);
            AddLabel(body, "잠시 머무르기", "subtitle");
            description = AddLabel(body, "고장 난 엘리베이터를 수리하고 백룸을 탈출하세요.", "description");
            Button start = AddButton(body, "", "primary-action", StartOrResume);
            start.name = "enter-button";
            AddLabel(start, "계속하기", "primary-label");
            AddLabel(start, "→", "primary-arrow");
            VisualElement links = AddContainer(body, "menu-links");
            controlsButton = AddButton(links, "조작법", "text-action", ToggleControls);
            controlsButton.name = "controls-button";
            CreateControls(body);
            VisualElement footer = AddContainer(menu, "menu-footer");
            footerLocation = AddLabel(footer, "S  /  안전실", "footer-copy");
            AddLabel(footer, "천천히 둘러보세요.", "footer-note");
        }

        private void CreateMainMenu()
        {
            mainMenu = AddContainer(root, "main-menu");
            mainMenu.name = "main-menu";
            VisualElement art = AddContainer(mainMenu, "main-art");
            art.name = "main-entrance-photo";
            art.pickingMode = PickingMode.Ignore;
            art.style.backgroundImage = Resources.Load<Texture2D>("ShelterEntrancePhoto");
            art.style.unityBackgroundImageTintColor = new Color(1f, .94f, .76f);
            VisualElement shade = AddContainer(mainMenu, "main-photo-shade");
            shade.pickingMode = PickingMode.Ignore;
            shade.style.backgroundImage = CreateTexture(128, 128, (u, v) =>
                new Color(.045f, .04f, .022f, Mathf.Lerp(.97f, .12f, Mathf.SmoothStep(0f, 1f, u))));
            VisualElement body = AddContainer(mainMenu, "main-body");
            AddLabel(body, "THE BACKROOMS  /  LEVEL 0", "main-eyebrow");
            Label title = AddLabel(body, "LOST\nSALVAGE", "main-title");
            title.style.unityFontDefinition = FontDefinition.FromFont(displayFont);
            VisualElement difficulty = AddContainer(body, "main-difficulty");
            AddLabel(difficulty, "난이도", "difficulty-heading");
            VisualElement options = AddContainer(difficulty, "difficulty-options");
            easyDifficultyButton = AddButton(options, "쉬움", "difficulty-option",
                () => game.SelectDifficulty(BackroomsLevelZero.Difficulty.Easy));
            easyDifficultyButton.name = "difficulty-easy-button";
            hardDifficultyButton = AddButton(options, "어려움", "difficulty-option",
                () => game.SelectDifficulty(BackroomsLevelZero.Difficulty.Hard));
            hardDifficultyButton.name = "difficulty-hard-button";
            Button start = AddButton(body, "", "main-start", StartOrResume);
            start.name = "main-start-button";
            AddLabel(start, "게임 시작", "main-start-label");
            AddLabel(start, "→", "main-start-arrow");
            AddLabel(mainMenu, "L O S T  S A L V A G E    /    생존 · 탐험", "main-footer");

        }

        private void CreateMenuBackground()
        {
            VisualElement fade = AddContainer(menu, "menu-fade");
            fade.pickingMode = PickingMode.Ignore;
            fade.style.backgroundImage = CreateTexture(256, 1, (u, v) =>
                new Color(.025f, .028f, .022f, Mathf.Lerp(.96f, .05f, Mathf.SmoothStep(0f, 1f, u))));
        }

        private void CreateControls(VisualElement parent)
        {
            controls = AddContainer(parent, "drawer");
            controls.name = "controls-drawer";
            AddControl("W A S D", "이동");
            AddControl("마우스", "둘러보기");
            AddControl("SHIFT", "달리기");
            AddControl("E", "시설·문 이용 / 아이템 줍기");
            AddControl("F", "손전등");
            AddControl("H", "화면 표시 숨기기");
            AddControl("ESC", "일시정지 / 돌아가기");
        }

        private void AddControl(string key, string action)
        {
            VisualElement row = AddContainer(controls, "control-row");
            AddLabel(row, key, "control-key");
            AddLabel(row, action, "control-value");
        }

        private void CreateChargingGlow()
        {
            chargingGlow = AddContainer(root, "charging-glow");
            chargingGlow.name = "charging-glow";
            chargingGlow.pickingMode = PickingMode.Ignore;
            chargingGlow.style.backgroundImage = CreateTexture(128, 128, (u, v) =>
            {
                float horizontal = Mathf.Clamp01(1f - Mathf.Min(u, 1f - u) / .16f);
                float vertical = Mathf.Clamp01(1f - Mathf.Min(v, 1f - v) / .16f);
                float alpha = (1f - (1f - horizontal * horizontal) * (1f - vertical * vertical)) * .48f;
                return new Color(1f, .78f, .12f, alpha);
            });
        }

        public void ShowChargingFeedback()
        {
            chargingStarted = Time.unscaledTime;
        }

        private void CreateDamageOverlay()
        {
            damageOverlay = AddContainer(root, "damage-overlay");
            damageOverlay.name = "damage-overlay";
            damageOverlay.pickingMode = PickingMode.Ignore;
            for (int level = 0; level < 3; level++)
            {
                float width = .16f + level * .10f;
                damageLayers[level] = AddContainer(damageOverlay, "damage-layer");
                damageLayers[level].pickingMode = PickingMode.Ignore;
                damageLayers[level].style.backgroundImage = CreateTexture(128, 128, (u, v) =>
                {
                    float edge = Mathf.Min(u, 1f - u, v, 1f - v);
                    float fade = Mathf.Clamp01(1f - edge / width);
                    // 가장자리만 진하게 남기고 안쪽으로 갈수록 빠르게 투명해진다.
                    float alpha = Mathf.SmoothStep(0f, 1f, fade) * fade * .42f;
                    return new Color(.63f, .075f, .055f, alpha);
                });
            }
        }

        private void CreateHud()
        {
            hud = AddContainer(root, "hud");
            hud.name = "hud";
            hud.pickingMode = PickingMode.Ignore;
            dayLabel = AddLabel(hud, "Day1", "day-label");
            dayLabel.name = "day-label";
            inventoryLabel = AddLabel(hud, "소지 아이템 0 / 15", "inventory-label");
            inventoryLabel.name = "inventory-label";
            VisualElement staminaTrack = AddContainer(hud, "stamina-track");
            staminaTrack.name = "stamina-bar";
            staminaFill = AddContainer(staminaTrack, "stamina-fill");
            staminaFill.name = "stamina-fill";
            VisualElement batteryTrack = AddContainer(hud, "battery-track");
            batteryTrack.name = "battery-bar";
            batteryFill = AddContainer(batteryTrack, "battery-fill");
            batteryFill.name = "battery-fill";
            VisualElement mark = AddContainer(hud, "location-mark");
            locationNumber = AddLabel(mark, "S", "location-number");
            VisualElement location = AddContainer(mark, "location-copy");
            locationTitle = AddLabel(location, "안전실", "location-title");
            locationSubtitle = AddLabel(location, "SHELTER", "location-subtitle");
            AddContainer(hud, "crosshair");
            VisualElement torch = AddContainer(hud, "torch-status");
            torchIndicator = AddContainer(torch, "torch-icon");
            AddContainer(torchIndicator, "torch-head");
            AddContainer(torchIndicator, "torch-body");
            torchStatus = AddLabel(torch, "꺼짐", "torch-copy");
            AddLabel(torch, "F", "keycap");
            firstHint = AddLabel(hud, "WASD  이동     E  시설 이용·줍기     F  손전등     ESC  메뉴", "first-hint");
            doorPrompt = AddLabel(hud, "", "door-prompt");
            doorPrompt.style.whiteSpace = WhiteSpace.Pre;
        }

        private void CreateGuide()
        {
            guideScreen = AddContainer(root, "guide-screen");
            guideScreen.name = "guide-screen";
            VisualElement book = AddContainer(guideScreen, "guide-book");
            VisualElement pages = AddContainer(book, "guide-pages");
            VisualElement left = AddContainer(pages, "guide-page");
            ScrollView preparation = CreateGuideScroll(left);
            AddLabel(preparation.contentContainer, "LEVEL 0  /  FIELD GUIDE", "guide-eyebrow");
            AddLabel(preparation.contentContainer, "생존 지침서", "guide-title");
            AddLabel(preparation.contentContainer, "안전실로 돌아오는 길을 기억하세요.", "guide-intro");
            AddLabel(preparation.contentContainer, "01  탈출 목표", "guide-heading");
            guideGoal = AddLabel(preparation.contentContainer, "", "guide-copy");
            guideGoal.name = "guide-goal";
            AddGuideSection(preparation, "02  기본 조작",
                "W A S D  이동    /    마우스  둘러보기\nSHIFT  달리기    /    F  손전등 켜기·끄기\nE  아이템 줍기·문·시설 이용\nESC  일시정지    /    H  화면 표시 숨기기");
            AddGuideSection(preparation, "03  탐험과 보관",
                "안전실 문을 나가 재료를 찾고, 안전실 문으로 돌아오세요.\n재료는 한 번에 15개까지 소지할 수 있습니다. 10개 이상 들면 달리기가 느려집니다.\n안전실 상자에서 E를 누르면 소지한 재료를 모두 보관합니다.");
            AddLabel(left, "01   /   탐험 준비", "guide-page-number");
            AddContainer(pages, "guide-spine");
            VisualElement right = AddContainer(pages, "guide-page");
            ScrollView survival = CreateGuideScroll(right);
            AddLabel(survival.contentContainer, "STAY ALERT  /  SURVIVAL", "guide-eyebrow");
            AddLabel(survival.contentContainer, "살아남는 방법", "guide-title");
            AddGuideSection(survival, "04  체력과 장비",
                "흰 게이지는 스태미너입니다.\n노란 게이지는 손전등 배터리입니다.\n안전실 충전기에서 E를 눌러 배터리를 충전하세요.");
            AddGuideSection(survival, "05  몬스터 대처",
                "몬스터가 가까이서 당신을 발견하면 추격합니다.\n탐험 시간이 길어지면 몬스터가 점점 늘어납니다.\nHowler는 10초간 추격하고, 잠시 쉰 뒤 다시 활동합니다.\nSmiler는 손전등을 연속 1초 비추면 도망갑니다. 다시 접근할 수 있으니 주의하세요.\n3회 피격하면 들고 있던 재료는 원래 위치로 돌아가고, 안전실에서 다음 날을 시작합니다. 상자 재료는 유지됩니다.");
            AddGuideSection(survival, "06  휴식과 남은 시간",
                "안전실 침대에서 E를 누르면 다음 날이 되고, 체력과 배터리가 모두 회복됩니다. 몬스터도 6마리로 초기화됩니다.\nDay 8이 되면 지쳐 쓰러집니다. Day 7이 끝나기 전에 탈출하세요.");
            AddLabel(right, "02   /   생존 수칙", "guide-page-number");
            Button close = AddButton(book, "책 덮기   ·   ESC", "guide-close", () => game.CloseGuide());
            close.name = "guide-close-button";
        }

        private static ScrollView CreateGuideScroll(VisualElement page)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("guide-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            page.Add(scroll);
            return scroll;
        }

        private static void AddGuideSection(ScrollView page, string title, string text)
        {
            AddLabel(page.contentContainer, title, "guide-heading");
            AddLabel(page.contentContainer, text, "guide-copy");
        }

        private void CreateTransition()
        {
            transition = AddContainer(root, "transition-screen");
            transition.pickingMode = PickingMode.Ignore;
            transitionLabel = AddLabel(transition, "", "transition-label");
        }

        private void StartOrResume()
        {
            controlsOpen = false;
            if (game.HasStarted) game.Enter();
            else game.StartGame();
        }

        private void CreateClearScreen()
        {
            clearScreen = AddContainer(root, "clear-screen");
            clearScreen.name = "clear-screen";
            AddLabel(clearScreen, "GAME CLEAR", "clear-title");
            AddLabel(clearScreen, "탈출에 성공했습니다", "clear-copy");
            clearDay = AddLabel(clearScreen, "", "clear-day");
            Button main = AddButton(clearScreen, "메인 메뉴", "clear-restart", () => game.ReturnToMainMenu());
            main.name = "clear-main-menu-button";
        }

        private void ToggleControls()
        {
            controlsOpen = !controlsOpen;
            RefreshControls();
        }

        private void RefreshControls()
        {
            Show(controls, game.HasStarted && controlsOpen);
            controlsButton.EnableInClassList("selected", controlsOpen);
        }
        public void Refresh()
        {
            if (root == null) return;

            RefreshMenu();
            RefreshHud();
            Show(guideScreen, game.IsGuideOpen);
            string difficulty = game.SelectedDifficulty == BackroomsLevelZero.Difficulty.Easy ? "쉬움" : "어려움";
            guideGoal.text = "현재 난이도: " + difficulty + " / 필요 재료 " + game.RequiredItemCount + "개\n" +
                "상자에 목표 수량을 모은 뒤 엘리베이터에서 E를 눌러 수리하세요. 문이 열리면 안으로 들어가 탈출합니다.";
            displayedDamage = Mathf.MoveTowards(displayedDamage, game.HitCount, Time.unscaledDeltaTime * 4f);
            Show(damageOverlay, game.IsPlaying && game.HasStarted && !game.IsCleared && !game.ShowGameOver && displayedDamage > .001f);
            for (int i = 0; i < damageLayers.Length; i++) damageLayers[i].style.opacity = Mathf.Clamp01(displayedDamage - i);
            Show(gameOverScreen, game.ShowGameOver);
            gameOverReason.text = game.GameOverReason;
            Show(gameOverReason, !string.IsNullOrEmpty(game.GameOverReason));
            Show(clearScreen, game.IsCleared);
            clearDay.text = "Day" + game.Day + "  /  탈출 성공";
            float chargingTime = Time.unscaledTime - chargingStarted;
            bool showCharging = game.IsPlaying && !game.IsTransitioning && chargingTime < 1.2f;
            Show(chargingGlow, showCharging);
            if (showCharging)
            {
                chargingGlow.style.opacity = chargingTime < .18f ?
                    Mathf.SmoothStep(0f, 1f, chargingTime / .18f) :
                    Mathf.SmoothStep(1f, 0f, (chargingTime - .18f) / 1.02f);
            }
            Show(transition, game.IsTransitioning);
            transition.style.opacity = game.TransitionOpacity;
            transitionLabel.text = game.TransitionLabel;
            transitionLabel.style.fontSize = game.IsResting ? 32f : 13f;
        }

        private void RefreshMenu()
        {
            easyDifficultyButton.EnableInClassList("selected", game.SelectedDifficulty == BackroomsLevelZero.Difficulty.Easy);
            hardDifficultyButton.EnableInClassList("selected", game.SelectedDifficulty == BackroomsLevelZero.Difficulty.Hard);
            bool canSelectDifficulty = !game.HasStarted && !game.IsStarting && !game.IsTransitioning;
            easyDifficultyButton.SetEnabled(canSelectDifficulty);
            hardDifficultyButton.SetEnabled(canSelectDifficulty);
            Show(mainMenu, !game.HasStarted && !game.IsCleared && !game.IsGameOver);
            Show(menu, game.HasStarted && !game.IsPlaying && !game.IsGuideOpen && !game.IsCleared && !game.IsGameOver && !game.IsTransitioning);
            eyebrow.text = game.InShelter ? "THE BACKROOMS   /   SHELTER" : "THE BACKROOMS   /   THE LOBBY";
            footerLocation.text = game.InShelter ? "S  /  안전실" : "00  /  끝없는 노란 방";
            description.text = game.InShelter ? "고장 난 엘리베이터를 수리하고 백룸을 탈출하세요." : "같은 문을 찾아 안전실로 돌아가세요.";
            RefreshControls();
        }

        private void RefreshHud()
        {
            dayLabel.text = "Day" + game.Day;
            inventoryLabel.text = "소지 아이템 " + game.Inventory.Count + " / " + PlayerInventory.Capacity;
            Show(hud, game.IsPlaying && game.HudVisible && !game.IsTransitioning);
            staminaFill.style.width = Length.Percent(game.StaminaRatio * 100f);
            batteryFill.style.width = Length.Percent(game.BatteryRatio * 100f);
            torchStatus.text = game.FlashlightOn ? "켜짐" : "꺼짐";
            torchIndicator.EnableInClassList("torch-off", !game.FlashlightOn);
            firstHint.style.opacity = Mathf.Clamp01(8f - game.ExplorationTime);
            locationNumber.text = game.InShelter ? "S" : "00";
            locationTitle.text = game.InShelter ? "안전실" : "LEVEL 0";
            locationSubtitle.text = game.InShelter ? "SHELTER" : "THE LOBBY";
            doorPrompt.text = !game.InShelter && !string.IsNullOrEmpty(game.PickupPrompt) ? game.PickupPrompt : game.DoorPrompt;
            Show(doorPrompt, !string.IsNullOrEmpty(doorPrompt.text));
        }

        private void OnScreenSizeChanged(GeometryChangedEvent change)
        {
            root.EnableInClassList("compact", root.resolvedStyle.width < 1150f);
            root.EnableInClassList("short", root.resolvedStyle.height < 800f);
        }

        private void LateUpdate()
        {
            if (game) Refresh();
        }

        private static VisualElement AddContainer(VisualElement parent, string styleClass)
        {
            VisualElement element = new VisualElement();
            element.AddToClassList(styleClass);
            parent.Add(element);
            return element;
        }

        private static Label AddLabel(VisualElement parent, string text, string styleClass)
        {
            Label label = new Label(text);
            label.AddToClassList(styleClass);
            label.pickingMode = PickingMode.Ignore;
            parent.Add(label);
            return label;
        }

        private static Button AddButton(VisualElement parent, string text, string styleClass, Action onClick)
        {
            Button button = new Button(onClick);
            button.text = text;
            button.AddToClassList(styleClass);
            parent.Add(button);
            return button;
        }

        private static void Show(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // 픽셀 색 계산만 바꿔 같은 생성·해제 절차를 공유한다.
        private Texture2D CreateTexture(int width, int height, Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    texture.SetPixel(x, y, pixel(x / (float)(width - 1), y / (float)Mathf.Max(1, height - 1)));
            texture.Apply();
            textures.Add(texture);
            return texture;
        }

        private void OnDestroy()
        {
            if (document) document.panelSettings = null;
            if (panel) Destroy(panel);
            foreach (Texture2D texture in textures) if (texture) Destroy(texture);
            // UI에 캐시된 동적 폰트는 Unity의 에셋 정리 단계에서 해제한다.
        }
    }
}
