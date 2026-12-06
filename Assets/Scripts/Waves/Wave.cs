using System.Collections.Generic;

namespace TowerDefense
{
    /// <summary>Группа одинаковых врагов внутри волны: «8 гоблинов, по одному каждые 1.1 с».</summary>
    public sealed class SpawnGroup
    {
        public EnemyType Type { get; }
        public int Count { get; }
        public float Interval { get; }

        public SpawnGroup(EnemyType type, int count, float interval)
        {
            Type = type;
            Count = count;
            Interval = interval;
        }
    }

    /// <summary>Одна волна: несколько групп подряд + множитель здоровья (поздние волны крепче).</summary>
    public sealed class Wave
    {
        public float HealthMultiplier { get; }
        public IReadOnlyList<SpawnGroup> Groups { get; }
        public int TotalEnemies
        {
            get
            {
                int total = 0;
                foreach (SpawnGroup group in Groups) total += group.Count;
                return total;
            }
        }

        public Wave(float healthMultiplier, params SpawnGroup[] groups)
        {
            HealthMultiplier = healthMultiplier;
            Groups = groups;
        }

        public string GetSummary()
        {
            string result = string.Empty;
            foreach (SpawnGroup group in Groups)
            {
                if (result.Length > 0) result += " + ";
                string name = group.Type == EnemyType.Basic ? "обычных" :
                    group.Type == EnemyType.Fast ? "быстрых" :
                    group.Type == EnemyType.Armored ? "бронированных" : "босс";
                result += $"{group.Count} {name}";
            }
            return result;
        }
    }
}
