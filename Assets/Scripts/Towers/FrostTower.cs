using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Морозная башня: без снарядов, раз в несколько секунд выпускает волну холода по всем врагам в радиусе.
    /// Переопределяет BuildHead — вместо ствола крутящийся кристалл (и Head = null, поэтому башня не «целится»).
    /// </summary>
    public class FrostTower : Tower
    {
        public const float SlowFactor = 0.5f;
        public float CurrentSlowFactor => Level >= 3 ? 0.35f : SlowFactor;

        public float SlowDuration => 1.5f + 0.25f * (Level - 1);

        public override string ExtraInfo => Level >= 3
            ? $"Глубокая заморозка {(1f - CurrentSlowFactor) * 100f:0}% · все цели в радиусе"
            : $"Замедление {(1f - CurrentSlowFactor) * 100f:0}% на {SlowDuration:0.##} с · все цели";

        protected override void Attack(Enemy target)
        {
            foreach (Enemy enemy in Enemies.GetEnemiesInRadius(transform.position, Range))
            {
                enemy.ApplySlow(CurrentSlowFactor, SlowDuration);
                enemy.TakeDamage(Damage);
            }
            Effect.SpawnFrostPulse(transform.position, Range);
        }

        protected override Transform BuildHead()
        {
            SpriteFactory.Create("Frozen Base", transform, Shape.Star, new Color(0.38f, 0.72f, 0.95f), 0.72f, SortingOrder.TowerHead);
            var crystal = SpriteFactory.Create("Crystal", transform, Shape.Diamond, Info.Color, 0.62f, SortingOrder.TowerHead + 1);
            SpriteFactory.Create("Crystal Core", crystal.transform, Shape.Diamond, Color.white, 0.42f, SortingOrder.TowerHead + 2);

            for (int i = 0; i < 3; i++)
            {
                float angle = i * Mathf.PI * 2f / 3f;
                var shard = SpriteFactory.Create("Orbiting Shard", crystal.transform, Shape.Diamond, new Color(0.7f, 0.95f, 1f), 0.18f, SortingOrder.TowerHead + 2);
                shard.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.52f;
            }
            crystal.gameObject.AddComponent<Spinner>().DegreesPerSecond = 45f;
            return null;
        }
    }
}
