using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Логика строительства: выбор башни в магазине, «призрак» под курсором, постройка,
    /// выбор построенной башни, улучшение и продажа. Сам ввод (мышь, клавиши) читает GameUI.
    /// </summary>
    public class BuildController
    {
        private static readonly Color ValidColor = new Color(0.4f, 1f, 0.4f, 0.55f);
        private static readonly Color InvalidColor = new Color(1f, 0.3f, 0.3f, 0.55f);
        private static readonly Color SelectedColor = new Color(1f, 1f, 1f, 0.55f);

        private readonly LevelMap map;
        private readonly Economy economy;
        private readonly IEnemyRegistry enemies;
        private readonly Transform towerParent;

        private readonly SpriteRenderer ghost;
        private readonly Transform rangeRoot;
        private readonly SpriteRenderer rangeFill;
        private readonly SpriteRenderer rangeRing;
        private readonly Transform selectionPulse;

        /// <summary>Какую башню игрок собирается построить (null — ничего не выбрано). TowerType? — «nullable» тип.</summary>
        public TowerType? SelectedBuildType { get; private set; }

        /// <summary>Уже построенная башня, выбранная кликом.</summary>
        public Tower SelectedTower { get; private set; }

        public BuildController(LevelMap map, Economy economy, IEnemyRegistry enemies, Transform parent)
        {
            this.map = map;
            this.economy = economy;
            this.enemies = enemies;
            towerParent = parent;

            ghost = SpriteFactory.Create("Build Ghost", parent, Shape.RoundedSquare, ValidColor, 0.86f, SortingOrder.Ghost);

            rangeRoot = new GameObject("Range Preview").transform;
            rangeRoot.SetParent(parent, false);
            rangeFill = SpriteFactory.Create("Fill", rangeRoot, Shape.Circle, Color.white, 1f, SortingOrder.RangePreview);
            rangeRing = SpriteFactory.Create("Ring", rangeRoot, Shape.Ring, Color.white, 1f, SortingOrder.RangePreview);

            selectionPulse = new GameObject("Selection Pulse").transform;
            selectionPulse.SetParent(parent, false);
            SpriteFactory.Create("Outer Glow", selectionPulse, Shape.Ring, new Color(1f, 0.86f, 0.25f, 0.9f), 1.15f, SortingOrder.RangePreview + 1);

            ghost.gameObject.SetActive(false);
            rangeRoot.gameObject.SetActive(false);
            selectionPulse.gameObject.SetActive(false);
        }

        /// <summary>Выбрать башню в магазине. Повторный выбор той же башни отменяет его.</summary>
        public void SelectBuildType(TowerType type)
        {
            SelectedTower = null;
            SelectedBuildType = SelectedBuildType == type ? (TowerType?)null : type;
        }

        public bool HasSelection => SelectedBuildType.HasValue || SelectedTower != null;

        public void Cancel()
        {
            SelectedBuildType = null;
            SelectedTower = null;
        }

        /// <summary>Обновляет подсказки на карте. mouseWorld = null, если курсор над интерфейсом.</summary>
        public void UpdatePreview(Vector3? mouseWorld)
        {
            ghost.gameObject.SetActive(false);
            rangeRoot.gameObject.SetActive(false);
            selectionPulse.gameObject.SetActive(false);

            if (SelectedTower != null)
            {
                ShowRange(SelectedTower.transform.position, SelectedTower.Range, SelectedColor);
                selectionPulse.gameObject.SetActive(true);
                selectionPulse.position = SelectedTower.transform.position;
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.08f;
                selectionPulse.localScale = Vector3.one * pulse;
                return;
            }

            if (!SelectedBuildType.HasValue || !mouseWorld.HasValue) return;

            Vector2Int cell = LevelMap.WorldToCell(mouseWorld.Value);
            if (!map.IsInside(cell)) return;

            TowerInfo info = TowerCatalog.Get(SelectedBuildType.Value);
            bool canBuild = map.CanBuild(cell) && economy.CanAfford(info.Cost);
            Color color = canBuild ? ValidColor : InvalidColor;

            ghost.gameObject.SetActive(true);
            ghost.transform.position = LevelMap.CellToWorld(cell);
            ghost.color = color;
            ShowRange(ghost.transform.position, info.Range, color);
        }

        private void ShowRange(Vector3 center, float range, Color color)
        {
            rangeRoot.gameObject.SetActive(true);
            rangeRoot.position = center;
            rangeRoot.localScale = new Vector3(range * 2f, range * 2f, 1f);
            rangeFill.color = new Color(color.r, color.g, color.b, 0.12f);
            rangeRing.color = new Color(color.r, color.g, color.b, 0.7f);
        }

        /// <summary>Клик левой кнопкой по карте.</summary>
        public void HandleClick(Vector3 world)
        {
            Vector2Int cell = LevelMap.WorldToCell(world);

            // Клик по башне всегда выбирает её — даже в режиме строительства
            Tower clickedTower = map.GetTower(cell);
            if (clickedTower != null)
            {
                SelectedBuildType = null;
                SelectedTower = clickedTower;
                return;
            }

            if (SelectedBuildType.HasValue) TryBuild(SelectedBuildType.Value, cell);
            else SelectedTower = null;
        }

        private void TryBuild(TowerType type, Vector2Int cell)
        {
            TowerInfo info = TowerCatalog.Get(type);
            if (!map.CanBuild(cell)) return;
            if (!economy.TrySpend(info.Cost)) return;

            Tower tower = TowerFactory.Create(type, cell, towerParent, enemies);
            map.SetTower(cell, tower);
            // Постройка одноразовая: после установки игрок снова выбирает башню в магазине.
            SelectedBuildType = null;
            SelectedTower = tower;
        }

        public void UpgradeSelected()
        {
            if (SelectedTower == null || !SelectedTower.CanUpgrade) return;
            if (economy.TrySpend(SelectedTower.UpgradeCost)) SelectedTower.Upgrade();
        }

        public void CycleSelectedTargetPriority()
        {
            if (SelectedTower != null) SelectedTower.CycleTargetPriority();
        }

        public void SellSelected()
        {
            if (SelectedTower == null) return;

            economy.Earn(SelectedTower.SellPrice);
            map.SetTower(SelectedTower.Cell, null);
            Object.Destroy(SelectedTower.gameObject);
            SelectedTower = null;
        }
    }
}
