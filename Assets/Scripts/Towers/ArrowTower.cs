using UnityEngine;

namespace TowerDefense
{
    /// <summary>Лучник: выпускает самонаводящиеся стрелы.</summary>
    public class ArrowTower : Tower
    {
        private const float ArrowSpeed = 9f;

        public override string ExtraInfo => Level >= 3
            ? $"Двойной залп · приоритет: {PriorityName}"
            : $"Быстрая одиночная атака · приоритет: {PriorityName}";

        protected override Transform BuildHead()
        {
            Transform head = base.BuildHead();
            Color wood = new Color(0.45f, 0.24f, 0.1f);
            for (int side = -1; side <= 1; side += 2)
            {
                var bowLimb = SpriteFactory.Create("Bow Limb", head, Shape.RoundedSquare, wood, 1f, SortingOrder.TowerHead + 3);
                bowLimb.transform.localPosition = new Vector3(0.28f, side * 0.16f, 0f);
                bowLimb.transform.localScale = new Vector3(0.08f, 0.28f, 1f);
                bowLimb.transform.localRotation = Quaternion.Euler(0f, 0f, side * 18f);
            }
            SpriteFactory.Create("Arrow Badge", head, Shape.Triangle, new Color(1f, 0.86f, 0.38f), 0.18f, SortingOrder.TowerHead + 4)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            return head;
        }

        protected override void Attack(Enemy target)
        {
            Projectile.Launch<Arrow>(MuzzlePosition, target, Damage, ArrowSpeed, Enemies);
            if (Level < 3) return;

            foreach (Enemy second in Enemies.GetEnemiesInRadius(transform.position, Range))
            {
                if (second == target) continue;
                Projectile.Launch<Arrow>(MuzzlePosition, second, Damage * 0.65f, ArrowSpeed, Enemies);
                break;
            }
        }
    }
}
