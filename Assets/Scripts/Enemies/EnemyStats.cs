using UnityEngine;

namespace TowerDefense
{
    public enum EnemyType
    {
        Basic,
        Fast,
        Armored,
        Boss
    }

    /// <summary>Неизменяемый набор характеристик одного вида врагов.</summary>
    public sealed class EnemyStats
    {
        public string Name { get; }
        public float MaxHealth { get; }
        public float Speed { get; }         // клеток в секунду
        public int Reward { get; }          // золото за убийство
        public int DamageToBase { get; }    // урон замку, если враг дошёл
        public Color Color { get; }
        public float Size { get; }

        public EnemyStats(string name, float maxHealth, float speed, int reward, int damageToBase, Color color, float size)
        {
            Name = name;
            MaxHealth = maxHealth;
            Speed = speed;
            Reward = reward;
            DamageToBase = damageToBase;
            Color = color;
            Size = size;
        }
    }
}
