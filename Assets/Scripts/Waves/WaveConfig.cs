using System.Collections.Generic;

namespace TowerDefense
{
    /// <summary>Описание всех 10 волн уровня. Баланс настраивается здесь.</summary>
    public static class WaveConfig
    {
        public const float PauseBetweenGroups = 1.5f;

        public static List<Wave> CreateWaves()
        {
            return new List<Wave>
            {
                new Wave(Health(1), Group(EnemyType.Basic, 8, 1.1f)),
                new Wave(Health(2), Group(EnemyType.Basic, 12, 0.9f)),
                new Wave(Health(3), Group(EnemyType.Basic, 6, 1.0f), Group(EnemyType.Fast, 6, 0.6f)),
                new Wave(Health(4), Group(EnemyType.Fast, 14, 0.45f)),
                new Wave(Health(5), Group(EnemyType.Basic, 8, 0.8f), Group(EnemyType.Armored, 4, 1.6f)),
                new Wave(Health(6), Group(EnemyType.Armored, 6, 1.4f), Group(EnemyType.Fast, 10, 0.4f)),
                new Wave(Health(7), Group(EnemyType.Basic, 18, 0.45f), Group(EnemyType.Armored, 5, 1.2f)),
                new Wave(Health(8), Group(EnemyType.Fast, 16, 0.35f), Group(EnemyType.Armored, 8, 1.0f)),
                new Wave(Health(9), Group(EnemyType.Armored, 10, 0.9f), Group(EnemyType.Basic, 15, 0.4f), Group(EnemyType.Fast, 15, 0.3f)),
                new Wave(Health(10), Group(EnemyType.Armored, 6, 1.2f), Group(EnemyType.Boss, 1, 1f), Group(EnemyType.Fast, 12, 0.4f)),
            };
        }

        /// <summary>Каждая следующая волна на 18% крепче первой.</summary>
        private static float Health(int waveNumber) => 1f + 0.18f * (waveNumber - 1);

        private static SpawnGroup Group(EnemyType type, int count, float interval) => new SpawnGroup(type, count, interval);
    }
}
