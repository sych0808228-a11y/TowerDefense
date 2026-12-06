using UnityEngine;

namespace TowerDefense
{
    public enum TargetPriority
    {
        First,
        Last,
        Strongest
    }

    /// <summary>
    /// Абстрактная башня. Общий алгоритм («шаблонный метод») записан в Update:
    /// перезарядка → найти цель → повернуться → атаковать.
    /// Наследники ОБЯЗАНЫ реализовать Attack и МОГУТ переопределить FindTarget, BuildHead и т.д.
    /// </summary>
    public abstract class Tower : MonoBehaviour
    {
        public const int MaxLevel = 3;
        public static float FireRateMultiplier { get; set; } = 1f;

        private static readonly Color PlatformColor = new Color(0.35f, 0.33f, 0.32f);
        private static readonly Color PipColor = new Color(1f, 0.85f, 0.2f);

        public TowerInfo Info { get; private set; }
        public int Level { get; private set; } = 1;
        public Vector2Int Cell { get; private set; }
        public int TotalSpent { get; private set; }
        public TargetPriority Priority { get; private set; }

        // Характеристики растут с уровнем
        public float Damage => Info.Damage * (1f + 0.5f * (Level - 1));
        public float Range => Info.Range + 0.35f * (Level - 1);
        public float FireInterval => Info.FireInterval * (1f - 0.1f * (Level - 1)) / Mathf.Max(0.1f, FireRateMultiplier);

        public bool CanUpgrade => Level < MaxLevel;
        public int UpgradeCost => Mathf.RoundToInt(Info.Cost * 0.8f * Level);
        public int SellPrice => TotalSpent / 2;

        /// <summary>Дополнительная строка для панели информации. Наследники описывают свою особенность.</summary>
        public virtual string ExtraInfo => $"Приоритет: {PriorityName}";
        public string PriorityName => Priority == TargetPriority.First ? "первый" :
            Priority == TargetPriority.Last ? "последний" : "самый сильный";

        protected IEnemyRegistry Enemies { get; private set; }

        /// <summary>Поворачивающаяся часть башни (может отсутствовать — тогда null).</summary>
        protected Transform Head { get; private set; }

        protected virtual float BarrelLength => 0.45f;
        protected virtual float BarrelWidth => 0.14f;
        protected virtual TargetPriority DefaultPriority => TargetPriority.First;

        protected Vector3 MuzzlePosition =>
            Head != null ? Head.position + Head.right * BarrelLength : transform.position;

        private float cooldown;
        private Transform levelPips;

        public void Init(TowerInfo info, Vector2Int cell, IEnemyRegistry enemies)
        {
            Info = info;
            Cell = cell;
            Enemies = enemies;
            TotalSpent = info.Cost;
            Priority = DefaultPriority;
            transform.position = LevelMap.CellToWorld(cell);

            BuildPlatform();
            Head = BuildHead();
            RefreshLevelPips();
        }

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;

            Enemy target = FindTarget();
            if (target == null) return;

            AimAt(target.transform.position);
            if (cooldown <= 0f)
            {
                Attack(target);
                cooldown = FireInterval;
            }
        }

        /// <summary>По умолчанию выбираем врага в радиусе, который дальше всех прошёл по дороге.</summary>
        protected virtual Enemy FindTarget()
        {
            Enemy best = null;
            foreach (Enemy enemy in Enemies.GetEnemiesInRadius(transform.position, Range))
            {
                if (best == null)
                {
                    best = enemy;
                    continue;
                }

                if (Priority == TargetPriority.First && enemy.DistanceTravelled > best.DistanceTravelled) best = enemy;
                else if (Priority == TargetPriority.Last && enemy.DistanceTravelled < best.DistanceTravelled) best = enemy;
                else if (Priority == TargetPriority.Strongest && enemy.Health > best.Health) best = enemy;
            }
            return best;
        }

        public void CycleTargetPriority()
        {
            Priority = (TargetPriority)(((int)Priority + 1) % 3);
        }

        /// <summary>Как именно башня атакует — у каждого наследника по-своему.</summary>
        protected abstract void Attack(Enemy target);

        protected virtual void AimAt(Vector3 point)
        {
            if (Head == null) return;

            Vector3 direction = point - Head.position;
            Head.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        /// <summary>Повышает уровень. Золото списывает вызывающий код (BuildController), башня только запоминает сумму.</summary>
        public void Upgrade()
        {
            if (!CanUpgrade) return;

            TotalSpent += UpgradeCost;
            Level++;
            RefreshLevelPips();
        }

        // ---------- Внешний вид ----------

        private void BuildPlatform()
        {
            SpriteFactory.Create("Shadow", transform, Shape.Hexagon, new Color(0f, 0f, 0f, 0.3f), 0.96f, SortingOrder.Tower - 2)
                .transform.localPosition = new Vector3(0.06f, -0.08f, 0f);
            SpriteFactory.Create("Platform Rim", transform, Shape.Hexagon, new Color(0.16f, 0.16f, 0.18f), 0.94f, SortingOrder.Tower - 1);
            SpriteFactory.Create("Platform", transform, Shape.Hexagon, PlatformColor, 0.82f, SortingOrder.Tower);
            SpriteFactory.Create("Metal Ring", transform, Shape.Ring, new Color(0.58f, 0.54f, 0.45f), 0.66f, SortingOrder.Tower + 1);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f;
                var bolt = SpriteFactory.Create("Bolt", transform, Shape.Circle, new Color(0.82f, 0.76f, 0.58f), 0.07f, SortingOrder.Tower + 2);
                bolt.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.34f;
            }
        }

        /// <summary>Создаёт верхнюю часть башни: ствол и «голову» цвета башни. Возвращает то, что будет поворачиваться.</summary>
        protected virtual Transform BuildHead()
        {
            var head = new GameObject("Head").transform;
            head.SetParent(transform, false);

            var barrelOutline = SpriteFactory.Create("Barrel Outline", head, Shape.RoundedSquare, new Color(0.1f, 0.1f, 0.12f), 1f, SortingOrder.TowerHead);
            barrelOutline.transform.localScale = new Vector3(BarrelLength + 0.06f, BarrelWidth + 0.07f, 1f);
            barrelOutline.transform.localPosition = new Vector3(BarrelLength / 2f, 0f, 0f);

            var barrel = SpriteFactory.Create("Barrel", head, Shape.RoundedSquare, SpriteFactory.Darken(Info.Color, 0.6f), 1f, SortingOrder.TowerHead + 1);
            barrel.transform.localScale = new Vector3(BarrelLength, BarrelWidth, 1f);
            barrel.transform.localPosition = new Vector3(BarrelLength / 2f, 0f, 0f);

            SpriteFactory.Create("Top Outline", head, Shape.Circle, new Color(0.1f, 0.1f, 0.12f), 0.58f, SortingOrder.TowerHead + 1);
            SpriteFactory.Create("Top", head, Shape.Circle, Info.Color, 0.5f, SortingOrder.TowerHead + 2);
            var shine = SpriteFactory.Create("Top Shine", head, Shape.Circle, new Color(1f, 1f, 1f, 0.32f), 0.13f, SortingOrder.TowerHead + 3);
            shine.transform.localPosition = new Vector3(-0.12f, 0.13f, 0f);
            return head;
        }

        /// <summary>Жёлтые точки внизу башни показывают её уровень.</summary>
        private void RefreshLevelPips()
        {
            if (levelPips != null) Destroy(levelPips.gameObject);

            levelPips = new GameObject("Level Pips").transform;
            levelPips.SetParent(transform, false);
            for (int i = 0; i < Level; i++)
            {
                SpriteFactory.Create("Pip", levelPips, Shape.Circle, PipColor, 0.13f, SortingOrder.TowerHead + 2)
                    .transform.localPosition = new Vector3((i - (Level - 1) / 2f) * 0.17f, -0.32f, 0f);
            }
        }
    }
}
