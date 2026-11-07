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
            // «Ушки», чтобы бегуна было легко отличить
            for (int side = -1; side <= 1; side += 2)
            {
                SpriteFactory.Create("Ear", transform, Shape.Diamond, SpriteFactory.Darken(Stats.Color, 0.8f), 0.2f, SortingOrder.Enemy - 1)
                    .transform.localPosition = new Vector3(side * 0.15f, 0.2f, 0f);
            }
        }
    }
}
