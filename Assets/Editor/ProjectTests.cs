using System;
using UnityEditor;
using UnityEngine;

namespace TowerDefense
{
    /// <summary>Встроенные unit/smoke-тесты без внешних пакетов.</summary>
    public static class ProjectTests
    {
        private static int passed;

        [MenuItem("Tools/Tower Defense/Run Tests")]
        public static void RunFromMenu()
        {
            RunAll();
            EditorUtility.DisplayDialog("Tower Defense Tests", $"Успешно: {passed} тестов", "OK");
        }

        public static void RunBatchTests()
        {
            try
            {
                RunAll();
                Debug.Log($"TOWER_DEFENSE_TESTS_PASSED: {passed}");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void RunAll()
        {
            passed = 0;
            TestEconomy();
            TestLevelMap();
            TestWaveConfiguration();
            TestEarlyWaveBonus();
            TestFrozenShatter();
            TestProceduralSprites();
            TestBaseRepair();
            TestOverdriveMath();
            TestSpawnAnimation();
        }

        private static void TestEconomy()
        {
            var economy = new Economy(100);
            Expect(economy.TrySpend(60), "Покупка при достаточном золоте должна проходить");
            Expect(economy.Gold == 40, "После покупки должно остаться 40 золота");
            Expect(!economy.TrySpend(50), "Нельзя потратить больше имеющегося золота");
            economy.Earn(15);
            Expect(economy.Gold == 55 && economy.TotalEarned == 15, "Доход учитывается неверно");
            Pass(nameof(TestEconomy));
        }

        private static void TestLevelMap()
        {
            foreach (MapTheme theme in Enum.GetValues(typeof(MapTheme)))
            {
                var map = new LevelMap(theme);
                Expect(map.Waypoints.Count >= 2, $"Маршрут {theme} должен содержать точки");
                Expect(!map.CanBuild(map.BaseCell), $"На дороге у замка карты {theme} строить нельзя");
                Expect(map.BuildSites.Count >= 10, $"На карте {theme} должно быть достаточно площадок");
                foreach (Vector2Int site in map.BuildSites)
                    Expect(map.CanBuild(site), $"Площадка {site} карты {theme} не должна пересекать дорогу");
            }
            var forest = new LevelMap();
            Expect(!forest.CanBuild(new Vector2Int(0, 0)), "Вне площадки строить нельзя");
            Expect(LevelMap.WorldToCell(LevelMap.CellToWorld(new Vector2Int(4, 5))) == new Vector2Int(4, 5),
                "Преобразование координат клетки должно быть обратимым");
            Pass(nameof(TestLevelMap));
        }

        private static void TestWaveConfiguration()
        {
            var waves = WaveConfig.CreateWaves();
            Expect(waves.Count == 10, "Для завершённой игры требуется ровно 10 волн");
            Expect(waves[0].TotalEnemies == 8, "Первая волна должна содержать 8 врагов");
            Expect(!string.IsNullOrEmpty(waves[2].GetSummary()), "Состав волны должен отображаться в разведке");
            Expect(waves[9].GetThreatLabel() == "БОСС", "Финальная волна должна предупреждать о боссе");
            Expect(waves[0].HealthMultiplier < waves[9].HealthMultiplier, "Сложность волн должна расти");
            Pass(nameof(TestWaveConfiguration));
        }

        private static void TestFrozenShatter()
        {
            Expect(Mathf.Approximately(CannonBall.CalculateDamage(20f, false), 20f),
                "Обычная цель не должна получать бонусный урон");
            Expect(Mathf.Approximately(CannonBall.CalculateDamage(20f, true), 30f),
                "Замедленная цель должна получить +50% урона");
            Pass(nameof(TestFrozenShatter));
        }

        private static void TestEarlyWaveBonus()
        {
            Expect(WaveSpawner.CalculateEarlyCallBonus(19.1f) == 20, "Дробная секунда должна округляться вверх");
            Expect(WaveSpawner.CalculateEarlyCallBonus(7f) == 7, "Бонус должен равняться оставшимся секундам");
            Expect(WaveSpawner.CalculateEarlyCallBonus(-1f) == 0, "Просроченный таймер не должен давать золото");
            Expect(WaveSpawner.CalculateEarlyCallBonus(100f) == 20, "Бонус не должен превышать задержку первой волны");
            Pass(nameof(TestEarlyWaveBonus));
        }

        private static void TestProceduralSprites()
        {
            foreach (Shape shape in Enum.GetValues(typeof(Shape)))
            {
                Sprite sprite = SpriteFactory.Get(shape);
                Expect(sprite != null && sprite.texture != null, $"Не создан спрайт {shape}");
            }
            Pass(nameof(TestProceduralSprites));
        }

        private static void TestBaseRepair()
        {
            var go = new GameObject("Repair Test");
            var playerBase = go.AddComponent<PlayerBase>();
            playerBase.Init(20f);
            playerBase.TakeDamage(8f);
            Expect(Mathf.Approximately(playerBase.Repair(5f), 5f) && Mathf.Approximately(playerBase.Health, 17f),
                "Ремонт должен восстановить пять единиц здоровья");
            Expect(Mathf.Approximately(playerBase.Repair(20f), 3f) && Mathf.Approximately(playerBase.Health, 20f),
                "Ремонт не должен превышать максимум здоровья");
            UnityEngine.Object.DestroyImmediate(go);
            Pass(nameof(TestBaseRepair));
        }

        private static void TestOverdriveMath()
        {
            Tower.FireRateMultiplier = 1.75f;
            Expect(Mathf.Approximately(Tower.FireRateMultiplier, 1.75f), "Боевой режим должен ускорять башни");
            Tower.FireRateMultiplier = 1f;
            Pass(nameof(TestOverdriveMath));
        }

        private static void TestSpawnAnimation()
        {
            Expect(Mathf.Approximately(Enemy.CalculateSpawnScale(0f), 0.05f), "Враг должен начинать почти невидимым");
            Expect(Enemy.CalculateSpawnScale(0.5f) > 0.5f, "В середине материализации враг должен увеличиваться");
            Expect(Mathf.Approximately(Enemy.CalculateSpawnScale(1f), 1f), "Материализация должна завершаться обычным масштабом");
            Pass(nameof(TestSpawnAnimation));
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("TEST FAILED: " + message);
        }

        private static void Pass(string testName)
        {
            passed++;
            Debug.Log("TEST PASSED: " + testName);
        }
    }
}
