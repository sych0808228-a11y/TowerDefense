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
        private int shotsFired;

        public override string ExtraInfo => Level >= 3
            ? $"Каждый третий выстрел критический ×1.75 · приоритет: {PriorityName}"
            : $"Бронебойный выстрел · приоритет: {PriorityName}";

        protected override float BarrelLength => 0.7f;
        protected override float BarrelWidth => 0.08f;
        protected override TargetPriority DefaultPriority => TargetPriority.Strongest;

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

        protected override void Attack(Enemy target)
        {
            shotsFired++;
            bool critical = Level >= 3 && shotsFired % 3 == 0;
            Effect.SpawnTracer(MuzzlePosition, target.transform.position, TracerColor);
            target.TakeDamage(Damage * (critical ? 1.75f : 1f));
            if (critical) Effect.SpawnBurst(target.transform.position, new Color(1f, 0.92f, 0.45f), 0.65f);
        }
    }
}
