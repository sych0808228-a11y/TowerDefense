using System;
using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Главный класс игры. Создаёт уровень, связывает системы между собой через события
    /// и управляет состояниями игрового цикла (меню, игра, пауза, победа, поражение).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public const int StartGold = 150;
        public const float BaseHealth = 20f;
        public const int RepairCost = 35;
        public const float RepairAmount = 5f;
        public const int OverdriveCost = 45;
        public const float OverdriveDuration = 10f;
        public const float OverdriveCooldown = 25f;
        private const string BestWaveKey = "BestWave";

        // Сколько места (в клетках) камера оставляет над и под картой — там рисуется интерфейс.
        private const float TopMargin = 0.9f;
        private const float BottomMargin = 2.0f;
        private const float RightSidebarMargin = 3.4f;

        private static readonly Rect ViewArea = Rect.MinMaxRect(
            -2.6f, -0.5f - BottomMargin,
            LevelMap.Width - 0.4f + RightSidebarMargin, LevelMap.Height - 0.5f + TopMargin);

        /// <summary>Единственный экземпляр (паттерн Singleton) — к нему обращаются эффекты и снаряды.</summary>
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; }
        public Economy Economy { get; private set; }
        public LevelMap Map { get; private set; }
        public PlayerBase PlayerBase { get; private set; }
        public WaveSpawner Waves { get; private set; }
        public BuildController Builder { get; private set; }
        public Transform LevelRoot { get; private set; }
        public Camera Camera { get; private set; }
        public int EnemiesKilled { get; private set; }
        public float OverdriveTime { get; private set; }
        public float OverdriveCooldownTime { get; private set; }
        public bool IsOverdriveActive => OverdriveTime > 0f;
        public float GameSpeed { get; private set; } = 1f;
        public int BestWave => PlayerPrefs.GetInt(BestWaveKey, 0);
        public MapTheme SelectedMap { get; private set; } = MapTheme.Forest;
        public event Action<string> NoticeRequested;

        /// <summary>
        /// Точка входа. Unity сама вызывает этот метод после загрузки любой сцены,
        /// поэтому в редакторе ничего настраивать не нужно — достаточно нажать Play.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnStartup()
        {
            if (Instance == null) new GameObject("Game").AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Application.targetFrameRate = 60;
            // Всегда запускаем сборку в полноэкранном окне без системной рамки.
            // PlayerPrefs Unity может помнить старый оконный режим, поэтому задаём его явно.
            if (!Application.isBatchMode)
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            SetupCamera();
            gameObject.AddComponent<GameUI>();
            CreateLevel();
            SetState(GameState.MainMenu);
        }

        private void Update()
        {
            if (State != GameState.Playing) return;
            if (OverdriveTime > 0f) OverdriveTime = Mathf.Max(0f, OverdriveTime - Time.deltaTime);
            if (OverdriveCooldownTime > 0f) OverdriveCooldownTime = Mathf.Max(0f, OverdriveCooldownTime - Time.deltaTime);
            Tower.FireRateMultiplier = IsOverdriveActive ? 1.75f : 1f;
        }

        private void LateUpdate() => FitCamera();

        // ---------- Управление игровым циклом (вызывается из интерфейса) ----------

        public void StartGame()
        {
            CreateLevel();
            SetState(GameState.Playing);
        }

        public void GoToMainMenu()
        {
            CreateLevel();
            SetState(GameState.MainMenu);
        }

        public void SelectMap(MapTheme theme)
        {
            if (State == GameState.MainMenu) SelectedMap = theme;
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Playing);
        }

        public void ToggleSpeed()
        {
            GameSpeed = GameSpeed > 1f ? 1f : 2f;
            if (State == GameState.Playing) Time.timeScale = GameSpeed;
        }

        public bool TryRepairBase()
        {
            if (State != GameState.Playing || PlayerBase.Health >= PlayerBase.MaxHealth || !Economy.TrySpend(RepairCost)) return false;
            PlayerBase.Repair(RepairAmount);
            return true;
        }

        public bool TryActivateOverdrive()
        {
            if (State != GameState.Playing || OverdriveCooldownTime > 0f || !Economy.TrySpend(OverdriveCost)) return false;
            OverdriveTime = OverdriveDuration;
            OverdriveCooldownTime = OverdriveCooldown;
            Tower.FireRateMultiplier = 1.75f;
            return true;
        }

        private void SetState(GameState state)
        {
            State = state;
            // timeScale = 0 «замораживает» всё, что зависит от Time.deltaTime: врагов, башни, снаряды, таймеры волн.
            Time.timeScale = state == GameState.Playing ? GameSpeed : 0f;
        }

        private void EndGame(bool victory)
        {
            if (State != GameState.Playing && State != GameState.Paused) return;

            Builder.Cancel();
            SetState(victory ? GameState.Victory : GameState.Defeat);
        }

        // ---------- Создание уровня ----------

        /// <summary>Удаляет старый уровень (если был) и собирает новый с нуля. Так работает и рестарт.</summary>
        private void CreateLevel()
        {
            if (LevelRoot != null) Destroy(LevelRoot.gameObject);
            LevelRoot = new GameObject("Level").transform;
            EnemiesKilled = 0;
            OverdriveTime = 0f;
            OverdriveCooldownTime = 0f;
            Tower.FireRateMultiplier = 1f;

            Map = new LevelMap(SelectedMap);
            Map.BuildVisuals(LevelRoot);

            Economy = new Economy(StartGold);

            var baseObject = new GameObject("Player Base");
            baseObject.transform.SetParent(LevelRoot, false);
            baseObject.transform.position = LevelMap.CellToWorld(Map.BaseCell);
            PlayerBase = baseObject.AddComponent<PlayerBase>();
            PlayerBase.Init(BaseHealth);
            PlayerBase.Destroyed += () => EndGame(false);

            Waves = LevelRoot.gameObject.AddComponent<WaveSpawner>();
            Waves.Init(WaveConfig.CreateWaves(), Map.Waypoints, LevelRoot);
            Waves.EnemyKilled += OnEnemyKilled;
            Waves.EnemyReachedBase += enemy => PlayerBase.TakeDamage(enemy.DamageToBase);
            Waves.WaveCleared += OnWaveCleared;
            Waves.EarlyWaveCalled += bonus => Economy.Earn(bonus);
            Waves.AllWavesCleared += () => EndGame(true);

            Builder = new BuildController(Map, Economy, Waves, LevelRoot);
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            Economy.Earn(enemy.Reward);
            EnemiesKilled++;
        }

        private void OnWaveCleared(int waveNumber)
        {
            bool flawless = Waves.LastWaveLeaks == 0;
            int reward = WaveBonus(waveNumber, flawless);
            Economy.Earn(reward);
            NoticeRequested?.Invoke(flawless
                ? $"ИДЕАЛЬНАЯ ЗАЩИТА! Волна {waveNumber} · +{reward} золота"
                : $"Волна {waveNumber} отражена · +{reward} золота");

            if (waveNumber > BestWave)
            {
                PlayerPrefs.SetInt(BestWaveKey, waveNumber);
                PlayerPrefs.Save();
            }
        }

        public static int WaveBonus(int waveNumber, bool flawless = false) =>
            15 + 5 * waveNumber + (flawless ? 10 : 0);

        // ---------- Камера ----------

        private void SetupCamera()
        {
            Camera = Camera.main;
            if (Camera == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                Camera = cameraObject.AddComponent<Camera>();
            }

            Camera.orthographic = true;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.12f, 0.14f, 0.18f);
            FitCamera();
        }

        /// <summary>Подбирает масштаб камеры так, чтобы карта и панели помещались при любом размере окна.</summary>
        private void FitCamera()
        {
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            Camera.orthographicSize = Mathf.Max(ViewArea.height / 2f, ViewArea.width / (2f * aspect));
            Camera.transform.position = new Vector3(ViewArea.center.x, ViewArea.center.y, -10f);
        }
    }
}
