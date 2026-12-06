using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Бронированный враг. Переопределяет TakeDamage: броня поглощает часть каждого удара.
    /// Поэтому против него слабы частые слабые выстрелы (лучник) и сильны мощные (пушка, снайпер).
    /// </summary>
    public class ArmoredEnemy : Enemy
    {
        public const float Armor = 5f;

        private static readonly EnemyStats ArmoredStats =
            new EnemyStats("Латник", maxHealth: 110f, speed: 0.95f, reward: 12, damageToBase: 2, new Color(0.55f, 0.6f, 0.7f), size: 0.7f);

        protected override EnemyStats Stats => ArmoredStats;

        public override void TakeDamage(float amount)
        {
            // Минимум 1 урона проходит всегда
            base.TakeDamage(Mathf.Max(1f, amount - Armor));
        }

        protected override void BuildVisual()
        {
            base.BuildVisual();
            Color metal = new Color(0.25f, 0.28f, 0.34f);
            SpriteFactory.Create("Armor", transform, Shape.Ring, metal, Stats.Size * 1.12f, SortingOrder.Enemy + 1);

            var helmet = SpriteFactory.Create("Helmet", transform, Shape.Hexagon, new Color(0.38f, 0.43f, 0.52f), 0.62f, SortingOrder.Enemy + 1);
            helmet.transform.localPosition = new Vector3(0f, 0.17f, 0f);
            helmet.transform.localScale = new Vector3(0.62f, 0.34f, 1f);

            var visor = SpriteFactory.Create("Visor", transform, Shape.Square, metal, 1f, SortingOrder.Enemy + 4);
            visor.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            visor.transform.localScale = new Vector3(0.52f, 0.055f, 1f);

            var shield = SpriteFactory.Create("Shield", transform, Shape.Hexagon, new Color(0.3f, 0.35f, 0.43f), 0.35f, SortingOrder.Enemy + 2);
            shield.transform.localPosition = new Vector3(-0.36f, -0.08f, 0f);
            SpriteFactory.Create("Shield Boss", shield.transform, Shape.Star, new Color(0.85f, 0.72f, 0.25f), 0.45f, SortingOrder.Enemy + 3);
        }
    }
}
