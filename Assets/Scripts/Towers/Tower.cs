using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Абстрактная башня. Общий алгоритм («шаблонный метод») записан в Update:
    /// перезарядка → найти цель → повернуться → атаковать.
    /// Наследники ОБЯЗАНЫ реализовать Attack и МОГУТ переопределить FindTarget, BuildHead и т.д.
    /// </summary>
    public abstract class Tower : MonoBehaviour
    {
        public const int MaxLevel = 3;

        private static readonly Color PlatformColor = new Color(0.35f, 0.33f, 0.32f);
        private static readonly Color PipColor = new Color(1f, 0.85f, 0.2f);

        public TowerInfo Info { get; private set; }
        public int Level { get; private set; } = 1;
        public Vector2Int Cell { get; private set; }
        public int TotalSpent { get; private set; }

        // Характеристики растут с уровнем
        public float Damage => Info.Damage * (1f + 0.5f * (Level - 1));
        public float Range => Info.Range + 0.35f * (Level - 1);
        public float FireInterval => Info.FireInterval * (1f - 0.1f * (Level - 1));

        public bool CanUpgrade => Level < MaxLevel;
        public int UpgradeCost => Mathf.RoundToInt(Info.Cost * 0.8f * Level);
        public int SellPrice => TotalSpent / 2;

        /// <summary>Дополнительная строка для панели информации. Наследники описывают свою особенность.</summary>
        public virtual string ExtraInfo => "Цель: враг, ближайший к замку";

        protected IEnemyRegistry Enemies { get; private set; }

        /// <summary>Поворачивающаяся часть башни (может отсутствовать — тогда null).</summary>
        protected Transform Head { get; private set; }

        protected virtual float BarrelLength => 0.45f;
        protected virtual float BarrelWidth => 0.14f;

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
                if (best == null || enemy.DistanceTravelled > best.DistanceTravelled) best = enemy;
            }
            return best;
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
            SpriteFactory.Create("Shadow", transform, Shape.RoundedSquare, new Color(0f, 0f, 0f, 0.25f), 0.9f, SortingOrder.Tower - 1)
                .transform.localPosition = new Vector3(0.05f, -0.06f, 0f);
            SpriteFactory.Create("Platform", transform, Shape.RoundedSquare, PlatformColor, 0.86f, SortingOrder.Tower);
        }

        /// <summary>Создаёт верхнюю часть башни: ствол и «голову» цвета башни. Возвращает то, что будет поворачиваться.</summary>
        protected virtual Transform BuildHead()
        {
            var head = new GameObject("Head").transform;
            head.SetParent(transform, false);

            var barrel = SpriteFactory.Create("Barrel", head, Shape.Square, SpriteFactory.Darken(Info.Color, 0.6f), 1f, SortingOrder.TowerHead);
            barrel.transform.localScale = new Vector3(BarrelLength, BarrelWidth, 1f);
            barrel.transform.localPosition = new Vector3(BarrelLength / 2f, 0f, 0f);

            SpriteFactory.Create("Top", head, Shape.Circle, Info.Color, 0.5f, SortingOrder.TowerHead + 1);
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
