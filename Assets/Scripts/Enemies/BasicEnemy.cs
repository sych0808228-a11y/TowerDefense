using UnityEngine;

namespace TowerDefense
{
    /// <summary>Обычный враг: средняя скорость и здоровье. Только задаёт характеристики.</summary>
    public class BasicEnemy : Enemy
    {
        private static readonly EnemyStats BasicStats =
            new EnemyStats("Гоблин", maxHealth: 40f, speed: 1.4f, reward: 5, damageToBase: 1, new Color(0.85f, 0.35f, 0.3f), size: 0.55f);

        protected override EnemyStats Stats => BasicStats;

        protected override void BuildVisual()
        {
            base.BuildVisual();
            Color dark = SpriteFactory.Darken(Stats.Color, 0.55f);
            for (int side = -1; side <= 1; side += 2)
            {
                var ear = SpriteFactory.Create("Goblin Ear", transform, Shape.Triangle, dark, 0.24f, SortingOrder.Enemy - 1);
                ear.transform.localPosition = new Vector3(side * 0.27f, 0.08f, 0f);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 90f);
            }

            var tooth = SpriteFactory.Create("Tooth", transform, Shape.Triangle, Color.white, 0.09f, SortingOrder.Enemy + 3);
            tooth.transform.localPosition = new Vector3(0.08f, -0.14f, 0f);
            tooth.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
        }
    }
}
