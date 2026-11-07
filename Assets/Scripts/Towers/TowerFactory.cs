using System;
using UnityEngine;

namespace TowerDefense
{
    /// <summary>Фабрика башен: по типу создаёт объект нужного класса-наследника Tower.</summary>
    public static class TowerFactory
    {
        public static Tower Create(TowerType type, Vector2Int cell, Transform parent, IEnemyRegistry enemies)
        {
            var go = new GameObject(type + " Tower");
            go.transform.SetParent(parent, false);

            Tower tower;
            switch (type)
            {
                case TowerType.Arrow: tower = go.AddComponent<ArrowTower>(); break;
                case TowerType.Cannon: tower = go.AddComponent<CannonTower>(); break;
                case TowerType.Frost: tower = go.AddComponent<FrostTower>(); break;
                case TowerType.Sniper: tower = go.AddComponent<SniperTower>(); break;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, "Неизвестный тип башни");
            }

            tower.Init(TowerCatalog.Get(type), cell, enemies);
            return tower;
        }
    }
}
