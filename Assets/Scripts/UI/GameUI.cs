using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Весь интерфейс игры: главное меню, верхняя панель, магазин башен, пауза, экраны победы и поражения.
    /// Сделан на IMGUI (метод OnGUI): интерфейс целиком описан кодом, в редакторе ничего настраивать не нужно.
    /// Здесь же читается ввод — мышь и клавиатура — через Event.current.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        // Интерфейс рисуется в «виртуальных» пикселях экрана высотой 1080 и масштабируется под реальное окно.
        private const float ReferenceHeight = 1080f;
        private const float TopBarHeight = 82f;
        private const float BottomPanelHeight = 176f;
        private const float AbilityPanelWidth = 250f;

        private const string GoldColor = "#FFD54A";

        private GameManager game;
        private float scale;
        private float screenWidth;
        private Vector2 mouseVirtual;
        private float playButtonHover;
        private float exitButtonHover;

        private bool stylesReady;
        private GUIStyle panelStyle;
        private GUIStyle labelStyle;
        private GUIStyle centeredLabelStyle;
        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;
        private GUIStyle cardStyle;
        private GUIStyle smallStyle;
        private GUIStyle badgeStyle;
        private GUIStyle menuPanelStyle;
        private GUIStyle menuButtonStyle;
        private Texture2D menuBackground;
        private float noticeUntil;
        private string noticeText;
        private Color noticeColor;

        private void Awake()
        {
            game = GetComponent<GameManager>();
            menuBackground = Resources.Load<Texture2D>("UI/menu-background");
        }

        private void OnGUI()
        {
            InitStyles();

            // Позицию мыши берём до масштабирования — она нужна в настоящих пикселях экрана.
            GUI.matrix = Matrix4x4.identity;
            Vector2 mouseScreen = Event.current.mousePosition;

            scale = Screen.height / ReferenceHeight;
            screenWidth = Screen.width / scale;
            mouseVirtual = mouseScreen / Mathf.Max(0.001f, scale);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            switch (game.State)
            {
                case GameState.MainMenu:
                    DrawMainMenu();
                    break;
                case GameState.Playing:
                    DrawHud(true);
                    DrawNotice();
                    HandleWorldInput(mouseScreen);
                    break;
                case GameState.Paused:
                    DrawHud(false);
                    DrawPauseMenu();
                    break;
                case GameState.Victory:
                case GameState.Defeat:
                    DrawHud(false);
                    DrawEndScreen(game.State == GameState.Victory);
                    break;
            }

            if (game.State != GameState.Playing && Event.current.type == EventType.Repaint)
                game.Builder.UpdatePreview(null);

            HandleKeyboard();
        }

        // ---------- Ввод ----------

        private void HandleWorldInput(Vector2 mouseScreen)
        {
            Event e = Event.current;
            float virtualY = mouseScreen.y / scale;
            bool overUi = virtualY < TopBarHeight || virtualY > ReferenceHeight - BottomPanelHeight;
            Vector3? world = overUi ? (Vector3?)null : ScreenToWorld(mouseScreen);

            if (e.type == EventType.Repaint) game.Builder.UpdatePreview(world);

            // Если кнопка интерфейса уже обработала клик, событие «использовано» и сюда не дойдёт.
            if (e.type == EventType.MouseDown && world.HasValue)
            {
                if (e.button == 0) game.Builder.HandleClick(world.Value);
                else if (e.button == 1) game.Builder.Cancel();
                e.Use();
            }
        }

        private Vector3 ScreenToWorld(Vector2 guiPosition)
        {
            // В GUI ось Y идёт сверху вниз, а в экранных координатах Unity — снизу вверх.
            var screenPoint = new Vector3(guiPosition.x, Screen.height - guiPosition.y, 0f);
            Vector3 world = game.Camera.ScreenToWorldPoint(screenPoint);
            world.z = 0f;
            return world;
        }

        private void HandleKeyboard()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown || e.keyCode == KeyCode.None) return;

            KeyCode key = e.keyCode;
            switch (game.State)
            {
                case GameState.MainMenu:
                    if (key == KeyCode.Return || key == KeyCode.KeypadEnter) game.StartGame();
                    break;

                case GameState.Playing:
                    int towerIndex = key - KeyCode.Alpha1;
                    if (towerIndex >= 0 && towerIndex < TowerCatalog.All.Count)
                        game.Builder.SelectBuildType(TowerCatalog.All[towerIndex].Type);
                    else if (key == KeyCode.Escape)
                    {
                        if (game.Builder.HasSelection) game.Builder.Cancel();
                        else game.TogglePause();
                    }
                    else if (key == KeyCode.Space) game.Waves.CallNextWave();
                    else if (key == KeyCode.P) game.TogglePause();
                    else if (key == KeyCode.F) game.ToggleSpeed();
                    else if (key == KeyCode.U) game.Builder.UpgradeSelected();
                    else if (key == KeyCode.Delete) game.Builder.SellSelected();
                    else if (key == KeyCode.R) TryRepair();
                    else if (key == KeyCode.Q) TryOverdrive();
                    break;

                case GameState.Paused:
                    if (key == KeyCode.Escape || key == KeyCode.P) game.TogglePause();
                    break;
            }
            e.Use();
        }

        // ---------- Игровой интерфейс ----------

        private void DrawHud(bool interactive)
        {
            DrawTopBar(interactive);
            DrawBottomPanel(interactive);
            DrawAbilityPanel(interactive);
            GUI.enabled = true;
        }

        private void DrawTopBar(bool interactive)
        {
            GUI.Box(new Rect(0f, 0f, screenWidth, TopBarHeight), GUIContent.none, panelStyle);

            WaveSpawner waves = game.Waves;
            DrawStatCard(new Rect(16f, 10f, 205f, 60f), "ЗОЛОТО", game.Economy.Gold.ToString(), new Color(1f, .78f, .2f));
            DrawStatCard(new Rect(231f, 10f, 220f, 60f), "КРЕПОСТЬ", $"{Mathf.CeilToInt(game.PlayerBase.Health)} / {GameManager.BaseHealth:0}", new Color(1f, .34f, .31f));
            DrawStatCard(new Rect(461f, 10f, 190f, 60f), "ВОЛНА", $"{waves.CurrentWave} / {waves.TotalWaves}", new Color(.45f, .75f, 1f));
            DrawStatCard(new Rect(661f, 10f, 175f, 60f), "ВРАГИ", waves.ActiveEnemies.Count.ToString(), new Color(.75f, .5f, 1f));

            float waveProgress = waves.TotalWaves > 0 ? (float)waves.WavesCleared / waves.TotalWaves : 0f;
            DrawProgressBar(new Rect(16f, 74f, 820f, 5f), waveProgress, new Color(.36f, .76f, 1f));

            GUI.enabled = interactive;
            float x = screenWidth - 20f;

            x -= 150f;
            if (GUI.Button(new Rect(x, 15f, 150f, 52f), "Ⅱ  ПАУЗА\n<size=16>[P]</size>", buttonStyle)) game.TogglePause();

            x -= 190f;
            string speedText = game.GameSpeed > 1f ? "Скорость x2 [F]" : "Скорость x1 [F]";
            if (GUI.Button(new Rect(x, 15f, 180f, 52f), speedText, buttonStyle)) game.ToggleSpeed();

            x -= 330f;
            var waveRect = new Rect(x, 15f, 320f, 52f);
            if (waves.CanCallNextWave)
            {
                int earlyBonus = WaveSpawner.CalculateEarlyCallBonus(waves.Countdown);
                string text = $"Волна {waves.CurrentWave + 1} через {Mathf.CeilToInt(waves.Countdown)} с  (+{earlyBonus} зол.) [Space]";
                if (GUI.Button(waveRect, text, buttonStyle)) waves.CallNextWave();
            }
            else
            {
                string text = waves.Phase == WavePhase.Spawning ? "Идёт волна..." : "Добейте врагов!";
                GUI.Label(waveRect, text, centeredLabelStyle);
            }
            GUI.enabled = true;
        }

        private void DrawBottomPanel(bool interactive)
        {
            float top = ReferenceHeight - BottomPanelHeight;
            GUI.Box(new Rect(0f, top, screenWidth, BottomPanelHeight), GUIContent.none, panelStyle);

            BuildController builder = game.Builder;
            float x = 20f;
            for (int i = 0; i < TowerCatalog.All.Count; i++)
            {
                TowerInfo info = TowerCatalog.All[i];
                var rect = new Rect(x, top + 18f, 190f, 140f);

                GUI.enabled = interactive && game.Economy.CanAfford(info.Cost);
                GUI.backgroundColor = builder.SelectedBuildType == info.Type ? new Color(0.5f, 1f, 0.5f) : Color.white;
                string text = $"<b>{info.Name}</b>\n<size=18>{ShortRole(info.Type)}</size>\n<color={GoldColor}>{info.Cost} зол.</color>  <size=17>[{i + 1}]</size>";
                if (GUI.Button(rect, text, buttonStyle)) builder.SelectBuildType(info.Type);
                GUI.backgroundColor = Color.white;

                DrawColorSwatch(new Rect(rect.x + 12f, rect.y + 12f, 9f, rect.height - 24f), info.Color);
                x += 200f;
            }

            GUI.enabled = interactive;
            var infoRect = new Rect(x + 20f, top + 10f, screenWidth - x - 40f, BottomPanelHeight - 20f);
            if (builder.SelectedTower != null)
                DrawTowerInfo(builder.SelectedTower, infoRect, interactive);
            else if (builder.SelectedBuildType.HasValue)
                DrawBuildInfo(TowerCatalog.Get(builder.SelectedBuildType.Value), infoRect);
            else
                GUI.Label(infoRect,
                    "Выберите башню (клавиши 1–4) и кликните по траве.\n" +
                    "Клик по построенной башне — улучшить [U] или продать [Del].\n" +
                    "ПКМ / Esc — отмена.", labelStyle);
            GUI.enabled = true;
        }

        private void DrawAbilityPanel(bool interactive)
        {
            float y = TopBarHeight + 18f;
            float x = screenWidth - AbilityPanelWidth - 14f;
            GUI.Box(new Rect(x, y, AbilityPanelWidth, 270f), GUIContent.none, cardStyle);
            GUI.Label(new Rect(x + 15f, y + 12f, AbilityPanelWidth - 30f, 30f), "СПОСОБНОСТИ", badgeStyle);

            GUI.enabled = interactive && game.PlayerBase.Health < game.PlayerBase.MaxHealth && game.Economy.CanAfford(GameManager.RepairCost);
            if (GUI.Button(new Rect(x + 15f, y + 52f, AbilityPanelWidth - 30f, 82f),
                $"<b>РЕМОНТ</b>  [R]\n<size=17>+{GameManager.RepairAmount:0} HP · <color={GoldColor}>{GameManager.RepairCost} зол.</color></size>", buttonStyle)) TryRepair();

            bool ready = game.OverdriveCooldownTime <= 0f;
            GUI.enabled = interactive && ready && game.Economy.CanAfford(GameManager.OverdriveCost);
            string status = game.IsOverdriveActive ? $"ЕЩЁ {game.OverdriveTime:0.0} С" : ready ? $"{GameManager.OverdriveCost} зол." : $"ОТКАТ {game.OverdriveCooldownTime:0.0} С";
            if (GUI.Button(new Rect(x + 15f, y + 145f, AbilityPanelWidth - 30f, 92f),
                $"<b>ФОРСАЖ</b>  [Q]\n<size=17>Скорость атак +75%\n<color={GoldColor}>{status}</color></size>", buttonStyle)) TryOverdrive();
            GUI.enabled = true;
            float cooldownProgress = game.IsOverdriveActive ? game.OverdriveTime / GameManager.OverdriveDuration :
                (ready ? 1f : 1f - game.OverdriveCooldownTime / GameManager.OverdriveCooldown);
            DrawProgressBar(new Rect(x + 15f, y + 246f, AbilityPanelWidth - 30f, 8f), cooldownProgress,
                game.IsOverdriveActive ? new Color(1f, .75f, .15f) : new Color(.25f, .7f, 1f));
        }

        private void TryRepair()
        {
            if (game.TryRepairBase()) ShowNotice($"Крепость восстановлена: +{GameManager.RepairAmount:0} HP", new Color(.35f, 1f, .55f));
            else ShowNotice("Ремонт сейчас недоступен", new Color(1f, .45f, .35f));
        }

        private void TryOverdrive()
        {
            if (game.TryActivateOverdrive()) ShowNotice("ФОРСАЖ: башни атакуют на 75% быстрее!", new Color(1f, .78f, .2f));
            else ShowNotice("Форсаж ещё не готов или не хватает золота", new Color(1f, .45f, .35f));
        }

        private void ShowNotice(string text, Color color)
        {
            noticeText = text;
            noticeColor = color;
            noticeUntil = Time.unscaledTime + 2.5f;
        }

        private void DrawNotice()
        {
            if (Time.unscaledTime >= noticeUntil || string.IsNullOrEmpty(noticeText)) return;
            float remaining = noticeUntil - Time.unscaledTime;
            float alpha = Mathf.Clamp01(remaining * 2f);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            var rect = new Rect((screenWidth - 620f) / 2f, 100f, 620f, 58f);
            GUI.Box(rect, GUIContent.none, cardStyle);
            Color oldContent = GUI.contentColor;
            GUI.contentColor = noticeColor;
            GUI.Label(rect, noticeText, centeredLabelStyle);
            GUI.contentColor = oldContent;
            GUI.color = old;
        }

        private void DrawStatCard(Rect rect, string caption, string value, Color accent)
        {
            GUI.Box(rect, GUIContent.none, cardStyle);
            Color old = GUI.color;
            GUI.color = accent;
            GUI.DrawTexture(new Rect(rect.x, rect.y, 6f, rect.height), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(rect.x + 17f, rect.y + 5f, rect.width - 22f, 20f), caption, smallStyle);
            GUI.Label(new Rect(rect.x + 17f, rect.y + 23f, rect.width - 22f, 32f), value, labelStyle);
        }

        private static void DrawProgressBar(Rect rect, float value, Color color)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, .55f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(value), rect.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static string ShortRole(TowerType type)
        {
            switch (type)
            {
                case TowerType.Arrow: return "быстрая · одиночная";
                case TowerType.Cannon: return "взрыв · по площади";
                case TowerType.Frost: return "контроль · замедление";
                default: return "дальний бой · крит";
            }
        }

        private void DrawBuildInfo(TowerInfo info, Rect area)
        {
            string text =
                $"<b>{info.Name}</b> — {info.Description}\n" +
                $"Урон: {info.Damage:0.#}   Радиус: {info.Range:0.#}   Выстрел раз в {info.FireInterval:0.##} с\n" +
                "Кликните по свободной клетке травы, чтобы построить. ПКМ — отмена.";
            GUI.Label(area, text, labelStyle);
        }

        private void DrawTowerInfo(Tower tower, Rect area, bool interactive)
        {
            const float buttonWidth = 200f;
            string text =
                $"<b>{tower.Info.Name}</b>  (уровень {tower.Level}/{Tower.MaxLevel})\n" +
                $"Урон: {tower.Damage:0.#}   Радиус: {tower.Range:0.#}   Выстрел раз в {tower.FireInterval:0.##} с\n" +
                tower.ExtraInfo;
            GUI.Label(new Rect(area.x, area.y, area.width - 2f * buttonWidth - 40f, area.height), text, labelStyle);

            float buttonX = area.xMax - 2f * buttonWidth - 20f;
            var upgradeRect = new Rect(buttonX, area.y + 15f, buttonWidth, 100f);
            if (tower.CanUpgrade)
            {
                GUI.enabled = interactive && game.Economy.CanAfford(tower.UpgradeCost);
                if (GUI.Button(upgradeRect, $"Улучшить [U]\n<color={GoldColor}>{tower.UpgradeCost} зол.</color>", buttonStyle))
                    game.Builder.UpgradeSelected();
            }
            else
            {
                GUI.Label(upgradeRect, "Максимальный\nуровень", centeredLabelStyle);
            }

            GUI.enabled = interactive;
            var sellRect = new Rect(buttonX + buttonWidth + 20f, area.y + 15f, buttonWidth, 100f);
            if (GUI.Button(sellRect, $"Продать [Del]\n<color={GoldColor}>+{tower.SellPrice} зол.</color>", buttonStyle))
                game.Builder.SellSelected();
        }

        private static void DrawColorSwatch(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        // ---------- Экраны поверх игры ----------

        private void DrawMainMenu()
        {
            DrawMenuBackground();
            DrawDimOverlay(0.22f);
            Rect panel = CenteredRect(900f, 760f);
            float breathe = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.8f);
            titleStyle.normal.textColor = Color.Lerp(new Color(1f, 0.70f, 0.22f), new Color(1f, 0.91f, 0.52f), breathe);

            GUILayout.BeginArea(panel, menuPanelStyle);
            GUILayout.Space(20f);
            GUILayout.Label("REALM GUARD", titleStyle);
            GUILayout.Label("ПОСЛЕДНИЙ РУБЕЖ КОРОЛЕВСТВА", badgeStyle);
            GUILayout.Label("Защитите крепость от десяти волн тьмы", centeredLabelStyle);
            GUILayout.Space(20f);
            GUILayout.Label(
                "• Стройте башни на траве за золото.\n" +
                "• За каждого врага — золото, за пройденную волну — бонус.\n" +
                "• Комбо: пушка раскалывает замороженных врагов и наносит +50% урона.\n" +
                "• Вызовите волну раньше и получите золото за оставшиеся секунды.\n" +
                "• Ремонтируйте крепость [R] и включайте форсаж башен [Q].\n" +
                "• Переживите 10 волн — победа. Замок разрушен — поражение.\n\n" +
                "<b>Управление:</b> ЛКМ — построить / выбрать башню, ПКМ или Esc — отмена,\n" +
                "1–4 — башни, Space — волна раньше, U — улучшить, Del — продать,\n" +
                "P — пауза, F — ускорение x2.", labelStyle);
            GUILayout.Space(15f);
            GUILayout.Label($"Рекорд: пройдено волн — {game.BestWave} из 10", centeredLabelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Space(150f);
            GUILayout.EndArea();

            const float menuButtonHeight = 62f;
            const float menuButtonGap = 18f;
            const float menuBottomMargin = 16f;
            float exitY = panel.yMax - menuBottomMargin - menuButtonHeight;
            float playY = exitY - menuButtonGap - menuButtonHeight;
            var playRect = new Rect(panel.x + 30f, playY, panel.width - 60f, menuButtonHeight);
            var exitRect = new Rect(panel.x + 30f, exitY, panel.width - 60f, menuButtonHeight);
            if (DrawAnimatedMenuButton(playRect, "НАЧАТЬ ИГРУ", "ENTER", ref playButtonHover)) game.StartGame();
            if (DrawAnimatedMenuButton(exitRect, "ВЫХОД", string.Empty, ref exitButtonHover)) QuitGame();
        }

        private bool DrawAnimatedMenuButton(Rect rect, string text, string keyHint, ref float hoverAmount)
        {
            bool hovered = rect.Contains(mouseVirtual);
            if (Event.current.type == EventType.Repaint)
                hoverAmount = Mathf.MoveTowards(hoverAmount, hovered ? 1f : 0f, Time.unscaledDeltaTime * 7f);

            float lift = 4f * hoverAmount;
            float grow = 5f * hoverAmount;
            Rect animated = new Rect(rect.x - grow, rect.y - grow - lift, rect.width + grow * 2f, rect.height + grow * 2f);

            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(animated.x + 7f, animated.y + 9f, animated.width, animated.height), Texture2D.whiteTexture);
            if (hoverAmount > 0f)
            {
                float pulse = 0.20f + 0.10f * Mathf.Sin(Time.unscaledTime * 5f);
                GUI.color = new Color(1f, 0.72f, 0.20f, hoverAmount * pulse);
                GUI.DrawTexture(new Rect(animated.x - 5f, animated.y - 5f, animated.width + 10f, animated.height + 10f), Texture2D.whiteTexture);
            }
            GUI.color = old;

            bool clicked = GUI.Button(animated, text, menuButtonStyle);
            if (!string.IsNullOrEmpty(keyHint))
            {
                var hint = new Rect(animated.xMax - 112f, animated.y + (animated.height - 32f) * 0.5f, 86f, 32f);
                GUI.Label(hint, keyHint, badgeStyle);
            }

            if (hoverAmount > 0.02f)
            {
                float shineX = Mathf.Lerp(animated.x + 20f, animated.xMax - 20f, Mathf.Repeat(Time.unscaledTime * 0.45f, 1f));
                GUI.color = new Color(1f, 0.91f, 0.55f, hoverAmount * 0.33f);
                GUI.DrawTexture(new Rect(shineX, animated.y + 4f, 3f, animated.height - 8f), Texture2D.whiteTexture);
                GUI.color = old;
            }
            return clicked;
        }

        private void DrawMenuBackground()
        {
            if (menuBackground == null) return;
            float sourceAspect = (float)menuBackground.width / menuBackground.height;
            float targetAspect = screenWidth / ReferenceHeight;
            Rect rect;
            if (sourceAspect > targetAspect)
            {
                float width = ReferenceHeight * sourceAspect;
                rect = new Rect((screenWidth - width) * 0.5f, 0f, width, ReferenceHeight);
            }
            else
            {
                float height = screenWidth / sourceAspect;
                rect = new Rect(0f, (ReferenceHeight - height) * 0.5f, screenWidth, height);
            }
            GUI.DrawTexture(rect, menuBackground, ScaleMode.StretchToFill);
        }

        private void DrawPauseMenu()
        {
            DrawDimOverlay(0.5f);
            GUILayout.BeginArea(CenteredRect(520f, 420f), panelStyle);
            GUILayout.Space(20f);
            GUILayout.Label("Пауза", titleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("ПРОДОЛЖИТЬ   [ESC]", menuButtonStyle, GUILayout.Height(65f))) game.TogglePause();
            GUILayout.Space(10f);
            if (GUILayout.Button("НАЧАТЬ ЗАНОВО", menuButtonStyle, GUILayout.Height(65f))) game.StartGame();
            GUILayout.Space(10f);
            if (GUILayout.Button("В ГЛАВНОЕ МЕНЮ", menuButtonStyle, GUILayout.Height(65f))) game.GoToMainMenu();
            GUILayout.Space(10f);
            GUILayout.EndArea();
        }

        private void DrawEndScreen(bool victory)
        {
            DrawDimOverlay(0.6f);
            GUILayout.BeginArea(CenteredRect(620f, 560f), panelStyle);
            GUILayout.Space(20f);
            string title = victory ? "<color=#7CFC7C>ПОБЕДА!</color>" : "<color=#FF6B6B>ПОРАЖЕНИЕ</color>";
            GUILayout.Label(title, titleStyle);
            GUILayout.Label(victory ? "Замок выстоял все волны!" : "Враги разрушили замок.", centeredLabelStyle);
            GUILayout.Space(20f);
            GUILayout.Label(
                $"Пройдено волн: {game.Waves.WavesCleared} из {game.Waves.TotalWaves}\n" +
                $"Убито врагов: {game.EnemiesKilled}\n" +
                $"Заработано золота: {game.Economy.TotalEarned}\n" +
                $"Здоровье замка: {Mathf.CeilToInt(game.PlayerBase.Health)}/{GameManager.BaseHealth}",
                centeredLabelStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("ИГРАТЬ СНОВА", menuButtonStyle, GUILayout.Height(65f))) game.StartGame();
            GUILayout.Space(10f);
            if (GUILayout.Button("В ГЛАВНОЕ МЕНЮ", menuButtonStyle, GUILayout.Height(65f))) game.GoToMainMenu();
            GUILayout.Space(10f);
            GUILayout.EndArea();
        }

        private void DrawDimOverlay(float alpha)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, ReferenceHeight), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private Rect CenteredRect(float width, float height) =>
            new Rect((screenWidth - width) / 2f, (ReferenceHeight - height) / 2f, width, height);

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Стили ----------

        private void InitStyles()
        {
            if (stylesReady) return;

            panelStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(30, 30, 20, 20), border = new RectOffset(3, 3, 3, 3) };
            panelStyle.normal.background = MakeFramedTexture(new Color(0.055f, 0.075f, 0.085f, 0.96f), new Color(0.31f, 0.40f, 0.38f, 1f));

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                richText = true,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft
            };
            labelStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f);

            centeredLabelStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter };

            titleStyle = new GUIStyle(centeredLabelStyle) { fontSize = 68, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(1f, 0.82f, 0.35f);

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 24,
                richText = true,
                alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(3, 3, 3, 3),
                padding = new RectOffset(12, 12, 8, 8)
            };
            buttonStyle.normal.background = MakeFramedTexture(new Color(0.14f, 0.19f, 0.22f), new Color(0.27f, 0.37f, 0.39f));
            buttonStyle.hover.background = MakeFramedTexture(new Color(0.20f, 0.29f, 0.31f), new Color(0.83f, 0.65f, 0.26f));
            buttonStyle.active.background = MakeFramedTexture(new Color(0.10f, 0.15f, 0.17f), new Color(1f, 0.77f, 0.26f));
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;

            cardStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 8, 8) };
            cardStyle.normal.background = MakeTexture(new Color(.075f, .09f, .125f, .97f));

            smallStyle = new GUIStyle(labelStyle) { fontSize = 14, fontStyle = FontStyle.Bold };
            smallStyle.normal.textColor = new Color(.58f, .65f, .75f);
            badgeStyle = new GUIStyle(centeredLabelStyle) { fontSize = 17, fontStyle = FontStyle.Bold };
            badgeStyle.normal.textColor = new Color(.58f, .78f, 1f);

            menuPanelStyle = new GUIStyle(panelStyle) { padding = new RectOffset(42, 42, 28, 28) };
            menuPanelStyle.normal.background = MakeFramedTexture(new Color(0.035f, 0.055f, 0.055f, 0.92f), new Color(0.78f, 0.59f, 0.22f, 1f));
            menuButtonStyle = new GUIStyle(buttonStyle) { fontSize = 27, fontStyle = FontStyle.Bold };
            menuButtonStyle.normal.background = MakeFramedTexture(new Color(0.20f, 0.28f, 0.25f), new Color(0.72f, 0.53f, 0.20f));
            menuButtonStyle.hover.background = MakeFramedTexture(new Color(0.29f, 0.40f, 0.32f), new Color(1f, 0.80f, 0.30f));
            menuButtonStyle.hover.textColor = new Color(1f, 0.90f, 0.52f);

            stylesReady = true;
        }

        private static Texture2D MakeTexture(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static Texture2D MakeFramedTexture(Color fill, Color border)
        {
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                Color color = edge < 2 ? border : fill;
                if (edge == 2) color = Color.Lerp(border, fill, 0.55f);
                texture.SetPixel(x, y, color);
            }
            texture.Apply();
            return texture;
        }
    }
}
