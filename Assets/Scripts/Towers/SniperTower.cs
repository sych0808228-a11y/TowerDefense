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

        protected override Transform BuildHead()
        {
            Transform head = base.BuildHead();

            var scope = SpriteFactory.Create("Scope", head, Shape.RoundedSquare, new Color(0.12f, 0.16f, 0.18f), 1f, SortingOrder.TowerHead + 4);
            scope.transform.localPosition = new Vector3(0.12f, 0.14f, 0f);
            scope.transform.localScale = new Vector3(0.34f, 0.1f, 1f);

            var lens = SpriteFactory.Create("Scope Lens", head, Shape.Circle, new Color(0.65f, 1f, 0.8f), 0.13f, SortingOrder.TowerHead + 5);
            lens.transform.localPosition = new Vector3(0.3f, 0.14f, 0f);

            var muzzle = SpriteFactory.Create("Silencer", head, Shape.RoundedSquare, new Color(0.08f, 0.1f, 0.12f), 1f, SortingOrder.TowerHead + 3);
            muzzle.transform.localPosition = new Vector3(0.66f, 0f, 0f);
            muzzle.transform.localScale = new Vector3(0.24f, 0.12f, 1f);
            return head;
        }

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
