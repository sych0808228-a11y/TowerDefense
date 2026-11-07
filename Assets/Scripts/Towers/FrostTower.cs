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

        public float SlowDuration => 1.5f + 0.25f * (Level - 1);

        public override string ExtraInfo => $"Замедление {(1f - SlowFactor) * 100f:0}% на {SlowDuration:0.##} с, бьёт всех в радиусе";

        protected override void Attack(Enemy target)
        {
            foreach (Enemy enemy in Enemies.GetEnemiesInRadius(transform.position, Range))
            {
                enemy.ApplySlow(SlowFactor, SlowDuration);
                enemy.TakeDamage(Damage);
            }
            Effect.SpawnFrostPulse(transform.position, Range);
        }

        protected override Transform BuildHead()
        {
            var crystal = SpriteFactory.Create("Crystal", transform, Shape.Diamond, Info.Color, 0.6f, SortingOrder.TowerHead);
            SpriteFactory.Create("Crystal Core", crystal.transform, Shape.Diamond, Color.white, 0.45f, SortingOrder.TowerHead + 1);
            crystal.gameObject.AddComponent<Spinner>().DegreesPerSecond = 45f;
            return null;
        }
    }
}
