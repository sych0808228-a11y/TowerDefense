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
            SpriteFactory.Create("Armor", transform, Shape.Ring, new Color(0.25f, 0.27f, 0.32f), Stats.Size * 1.1f, SortingOrder.Enemy + 1);
        }
    }
}
