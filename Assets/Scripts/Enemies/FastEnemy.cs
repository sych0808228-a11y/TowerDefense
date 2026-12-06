using UnityEngine;

namespace TowerDefense
{
    /// <summary>Быстрый, но хрупкий враг. Опасен тем, что проскакивает мимо медленных башен.</summary>
    public class FastEnemy : Enemy
    {
        private static readonly EnemyStats FastStats =
            new EnemyStats("Бегун", maxHealth: 22f, speed: 2.6f, reward: 4, damageToBase: 1, new Color(0.98f, 0.82f, 0.25f), size: 0.42f);

        protected override EnemyStats Stats => FastStats;

        protected override void BuildVisual()
        {
            base.BuildVisual();
            // Длинные уши, повязка и след скорости отличают бегуна издалека.
            for (int side = -1; side <= 1; side += 2)
            {
                var ear = SpriteFactory.Create("Runner Ear", transform, Shape.Triangle, SpriteFactory.Darken(Stats.Color, 0.65f), 0.3f, SortingOrder.Enemy - 1);
                ear.transform.localPosition = new Vector3(side * 0.13f, 0.24f, 0f);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, side * 10f);
            }

            var band = SpriteFactory.Create("Headband", transform, Shape.Square, new Color(0.9f, 0.15f, 0.2f), 1f, SortingOrder.Enemy + 2);
            band.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            band.transform.localScale = new Vector3(0.43f, 0.055f, 1f);

            for (int i = 0; i < 2; i++)
            {
                var streak = SpriteFactory.Create("Speed Streak", transform, Shape.Square, new Color(1f, 0.92f, 0.45f, 0.65f), 1f, SortingOrder.Enemy - 2);
                streak.transform.localPosition = new Vector3(-0.32f - i * 0.1f, 0.08f - i * 0.15f, 0f);
                streak.transform.localScale = new Vector3(0.22f, 0.035f, 1f);
            }
        }
    }
}
