using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Снайпер: мгновенный выстрел без снаряда. Переопределяет FindTarget —
    /// выбирает не ближайшего к замку врага, а того, у кого больше всего здоровья.
    /// </summary>
    public class SniperTower : Tower
    {
        private static readonly Color TracerColor = new Color(1f, 1f, 0.75f, 0.9f);

        public override string ExtraInfo => "Цель: самый живучий враг в радиусе";

        protected override float BarrelLength => 0.7f;
        protected override float BarrelWidth => 0.08f;

        protected override Enemy FindTarget()
        {
            Enemy best = null;
            foreach (Enemy enemy in Enemies.GetEnemiesInRadius(transform.position, Range))
            {
                if (best == null || enemy.Health > best.Health) best = enemy;
            }
            return best;
        }

        protected override void Attack(Enemy target)
        {
            Effect.SpawnTracer(MuzzlePosition, target.transform.position, TracerColor);
            target.TakeDamage(Damage);
        }
    }
}
