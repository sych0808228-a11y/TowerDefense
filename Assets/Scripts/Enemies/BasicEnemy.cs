using UnityEngine;

namespace TowerDefense
{
    /// <summary>Обычный враг: средняя скорость и здоровье. Только задаёт характеристики.</summary>
    public class BasicEnemy : Enemy
    {
        private static readonly EnemyStats BasicStats =
            new EnemyStats("Гоблин", maxHealth: 40f, speed: 1.4f, reward: 5, damageToBase: 1, new Color(0.85f, 0.35f, 0.3f), size: 0.55f);

        protected override EnemyStats Stats => BasicStats;
    }
}
