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
        private const float TopBarHeight = 64f;
        private const float BottomPanelHeight = 150f;

        private const string GoldColor = "#FFD54A";

        private GameManager game;
        private float scale;
        private float screenWidth;

        private bool stylesReady;
        private GUIStyle panelStyle;
        private GUIStyle labelStyle;
        private GUIStyle centeredLabelStyle;
        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;

        private void Awake()
        {
            game = GetComponent<GameManager>();
        }

        private void OnGUI()
        {
            InitStyles();

            // Позицию мыши берём до масштабирования — она нужна в настоящих пикселях экрана.
            GUI.matrix = Matrix4x4.identity;
            Vector2 mouseScreen = Event.current.mousePosition;

            scale = Screen.height / ReferenceHeight;
            screenWidth = Screen.width / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            switch (game.State)
            {
                case GameState.MainMenu:
                    DrawMainMenu();
                    break;
                case GameState.Playing:
                    DrawHud(true);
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
            GUI.enabled = true;
        }

        private void DrawTopBar(bool interactive)
        {
            GUI.Box(new Rect(0f, 0f, screenWidth, TopBarHeight), GUIContent.none, panelStyle);

            WaveSpawner waves = game.Waves;
            string stats =
                $"<color={GoldColor}>Золото: {game.Economy.Gold}</color>      " +
                $"<color=#FF8A80>Замок: {Mathf.CeilToInt(game.PlayerBase.Health)}/{GameManager.BaseHealth}</color>      " +
                $"Волна: {waves.CurrentWave}/{waves.TotalWaves}      Врагов: {waves.ActiveEnemies.Count}";
            GUI.Label(new Rect(20f, 0f, screenWidth - 700f, TopBarHeight), stats, labelStyle);

            GUI.enabled = interactive;
            float x = screenWidth - 20f;

            x -= 160f;
            if (GUI.Button(new Rect(x, 10f, 160f, 44f), "Пауза [P]", buttonStyle)) game.TogglePause();

            x -= 190f;
            string speedText = game.GameSpeed > 1f ? "Скорость x2 [F]" : "Скорость x1 [F]";
            if (GUI.Button(new Rect(x, 10f, 180f, 44f), speedText, buttonStyle)) game.ToggleSpeed();

            x -= 330f;
            var waveRect = new Rect(x, 10f, 320f, 44f);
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
                var rect = new Rect(x, top + 15f, 190f, 120f);

                GUI.enabled = interactive && game.Economy.CanAfford(info.Cost);
                GUI.backgroundColor = builder.SelectedBuildType == info.Type ? new Color(0.5f, 1f, 0.5f) : Color.white;
                string text = $"{info.Name}\n<color={GoldColor}>{info.Cost} зол.</color>\n[{i + 1}]";
                if (GUI.Button(rect, text, buttonStyle)) builder.SelectBuildType(info.Type);
                GUI.backgroundColor = Color.white;

                DrawColorSwatch(new Rect(rect.x + 12f, rect.y + 12f, 18f, 18f), info.Color);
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
            DrawDimOverlay(0.55f);
            GUILayout.BeginArea(CenteredRect(980f, 700f), panelStyle);
            GUILayout.Space(20f);
            GUILayout.Label("TOWER DEFENSE", titleStyle);
            GUILayout.Label("Защитите замок от 10 волн врагов", centeredLabelStyle);
            GUILayout.Space(20f);
            GUILayout.Label(
                "• Стройте башни на траве за золото.\n" +
                "• За каждого врага — золото, за пройденную волну — бонус.\n" +
                "• Комбо: пушка раскалывает замороженных врагов и наносит +50% урона.\n" +
                "• Вызовите волну раньше и получите золото за оставшиеся секунды.\n" +
                "• Переживите 10 волн — победа. Замок разрушен — поражение.\n\n" +
                "<b>Управление:</b> ЛКМ — построить / выбрать башню, ПКМ или Esc — отмена,\n" +
                "1–4 — башни, Space — волна раньше, U — улучшить, Del — продать,\n" +
                "P — пауза, F — ускорение x2.", labelStyle);
            GUILayout.Space(15f);
            GUILayout.Label($"Рекорд: пройдено волн — {game.BestWave} из 10", centeredLabelStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Играть [Enter]", buttonStyle, GUILayout.Height(70f))) game.StartGame();
            GUILayout.Space(10f);
            if (GUILayout.Button("Выход", buttonStyle, GUILayout.Height(60f))) QuitGame();
            GUILayout.Space(10f);
            GUILayout.EndArea();
        }

        private void DrawPauseMenu()
        {
            DrawDimOverlay(0.5f);
            GUILayout.BeginArea(CenteredRect(520f, 420f), panelStyle);
            GUILayout.Space(20f);
            GUILayout.Label("Пауза", titleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Продолжить [Esc]", buttonStyle, GUILayout.Height(65f))) game.TogglePause();
            GUILayout.Space(10f);
            if (GUILayout.Button("Начать заново", buttonStyle, GUILayout.Height(65f))) game.StartGame();
            GUILayout.Space(10f);
            if (GUILayout.Button("В главное меню", buttonStyle, GUILayout.Height(65f))) game.GoToMainMenu();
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
            if (GUILayout.Button("Играть снова", buttonStyle, GUILayout.Height(65f))) game.StartGame();
            GUILayout.Space(10f);
            if (GUILayout.Button("В главное меню", buttonStyle, GUILayout.Height(65f))) game.GoToMainMenu();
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

            panelStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(30, 30, 20, 20) };
            panelStyle.normal.background = MakeTexture(new Color(0.1f, 0.11f, 0.14f, 0.94f));

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                richText = true,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft
            };
            labelStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f);

            centeredLabelStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter };

            titleStyle = new GUIStyle(centeredLabelStyle) { fontSize = 64, fontStyle = FontStyle.Bold };

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 24,
                richText = true,
                alignment = TextAnchor.MiddleCenter
            };
            buttonStyle.normal.background = MakeTexture(new Color(0.24f, 0.27f, 0.34f));
            buttonStyle.hover.background = MakeTexture(new Color(0.32f, 0.36f, 0.46f));
            buttonStyle.active.background = MakeTexture(new Color(0.18f, 0.2f, 0.26f));
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;

            stylesReady = true;
        }

        private static Texture2D MakeTexture(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
