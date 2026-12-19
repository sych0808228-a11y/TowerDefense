using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public enum WavePhase
    {
        Waiting,    // отсчёт до следующей волны
        Spawning,   // враги волны появляются
        Fighting,   // все враги вышли, ждём, пока их добьют
        Finished    // все волны пройдены
    }

    /// <summary>
    /// Запускает волны врагов и хранит список живых врагов (реализует IEnemyRegistry).
    /// Об успехах сообщает событиями — сам он не знает ни про золото, ни про замок.
    /// </summary>
    public class WaveSpawner : MonoBehaviour, IEnemyRegistry
    {
        public const float FirstWaveDelay = 20f;
        public const float DelayBetweenWaves = 10f;

        public event Action<Enemy> EnemyKilled;
        public event Action<Enemy> EnemyReachedBase;
        public event Action<int> WaveCleared;
        public event Action<int> EarlyWaveCalled;
        public event Action AllWavesCleared;

        public WavePhase Phase { get; private set; }
        public int CurrentWave { get; private set; }     // 0 — ещё ни одна не начиналась
        public int WavesCleared { get; private set; }
        public int TotalWaves => waves.Count;
        public float Countdown { get; private set; }
        public bool CanCallNextWave => Phase == WavePhase.Waiting;
        public IReadOnlyList<Enemy> ActiveEnemies => activeEnemies;
        public string NextWaveSummary => CurrentWave < waves.Count ? waves[CurrentWave].GetSummary() : "последняя волна";
        public string NextWaveThreat => CurrentWave < waves.Count ? waves[CurrentWave].GetThreatLabel() : string.Empty;
        public int LastWaveLeaks { get; private set; }

        private readonly List<Enemy> activeEnemies = new List<Enemy>();
        private List<Wave> waves;
        private IReadOnlyList<Vector3> path;
        private Transform enemyParent;
        private int leaksThisWave;

        public void Init(List<Wave> waves, IReadOnlyList<Vector3> path, Transform enemyParent)
        {
            this.waves = waves;
            this.path = path;
            this.enemyParent = enemyParent;
            Phase = WavePhase.Waiting;
            Countdown = FirstWaveDelay;
        }

        private void Update()
        {
            switch (Phase)
            {
                case WavePhase.Waiting:
                    Countdown -= Time.deltaTime;
                    if (Countdown <= 0f) StartNextWave();
                    break;

                case WavePhase.Fighting:
                    if (activeEnemies.Count == 0) FinishWave();
                    break;
            }
        }

        /// <summary>Игрок может не ждать отсчёт и вызвать волну сразу.</summary>
        public void CallNextWave()
        {
            if (!CanCallNextWave) return;

            int bonus = CalculateEarlyCallBonus(Countdown);
            if (bonus > 0) EarlyWaveCalled?.Invoke(bonus);
            StartNextWave();
        }

        /// <summary>Одна оставшаяся секунда ожидания превращается в одну монету.</summary>
        public static int CalculateEarlyCallBonus(float countdown) =>
            Mathf.Clamp(Mathf.CeilToInt(countdown), 0, Mathf.CeilToInt(FirstWaveDelay));

        private void StartNextWave()
        {
            CurrentWave++;
            leaksThisWave = 0;
            Phase = WavePhase.Spawning;
            StartCoroutine(SpawnWave(waves[CurrentWave - 1]));
        }

        /// <summary>
        /// Корутина: метод, который «растягивается» на несколько кадров.
        /// yield return new WaitForSeconds(...) — подождать, не останавливая игру.
        /// </summary>
        private IEnumerator SpawnWave(Wave wave)
        {
            foreach (SpawnGroup group in wave.Groups)
            {
                for (int i = 0; i < group.Count; i++)
                {
                    Spawn(group.Type, wave.HealthMultiplier);
                    yield return new WaitForSeconds(group.Interval);
                }
                yield return new WaitForSeconds(WaveConfig.PauseBetweenGroups);
            }
            Phase = WavePhase.Fighting;
        }

        private void FinishWave()
        {
            LastWaveLeaks = leaksThisWave;
            WavesCleared = CurrentWave;
            WaveCleared?.Invoke(CurrentWave);

            if (CurrentWave >= waves.Count)
            {
                Phase = WavePhase.Finished;
                AllWavesCleared?.Invoke();
            }
            else
            {
                Phase = WavePhase.Waiting;
                Countdown = DelayBetweenWaves;
            }
        }

        private void Spawn(EnemyType type, float healthMultiplier)
        {
            Enemy enemy = EnemyFactory.Create(type, enemyParent, path, healthMultiplier);
            enemy.Killed += OnEnemyKilled;
            enemy.ReachedBase += OnEnemyReachedBase;
            activeEnemies.Add(enemy);
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            activeEnemies.Remove(enemy);
            EnemyKilled?.Invoke(enemy);
        }

        private void OnEnemyReachedBase(Enemy enemy)
        {
            activeEnemies.Remove(enemy);
            leaksThisWave++;
            EnemyReachedBase?.Invoke(enemy);
        }

        public List<Enemy> GetEnemiesInRadius(Vector3 center, float radius)
        {
            var result = new List<Enemy>();
            float radiusSquared = radius * radius; // сравниваем квадраты — не нужно считать корень
            foreach (Enemy enemy in activeEnemies)
            {
                if (enemy != null && enemy.IsAlive && !enemy.IsSpawning && (enemy.transform.position - center).sqrMagnitude <= radiusSquared)
                    result.Add(enemy);
            }
            return result;
        }
    }
}
