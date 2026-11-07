using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public enum TowerType
    {
        Arrow,
        Cannon,
        Frost,
        Sniper
    }

    /// <summary>Базовые характеристики вида башни (1-й уровень). Нужны и самой башне, и интерфейсу магазина.</summary>
    public sealed class TowerInfo
    {
        public TowerType Type { get; }
        public string Name { get; }
        public string Description { get; }
        public int Cost { get; }
        public float Damage { get; }
        public float Range { get; }
        public float FireInterval { get; }   // секунд между выстрелами
        public Color Color { get; }

        public TowerInfo(TowerType type, string name, string description, int cost, float damage, float range, float fireInterval, Color color)
        {
            Type = type;
            Name = name;
            Description = description;
            Cost = cost;
            Damage = damage;
            Range = range;
            FireInterval = fireInterval;
            Color = color;
        }
    }

    /// <summary>Каталог всех башен. Чтобы поменять баланс, достаточно изменить числа здесь.</summary>
    public static class TowerCatalog
    {
        private static readonly TowerInfo[] Towers =
        {
            new TowerInfo(TowerType.Arrow, "Лучник", "Быстро стреляет стрелами по одной цели. Слаб против брони.",
                cost: 50, damage: 12f, range: 2.6f, fireInterval: 0.7f, new Color(0.95f, 0.75f, 0.3f)),

            new TowerInfo(TowerType.Cannon, "Пушка", "Медленно стреляет ядрами, взрыв задевает всех рядом.",
                cost: 100, damage: 30f, range: 2.8f, fireInterval: 1.6f, new Color(0.85f, 0.3f, 0.25f)),

            new TowerInfo(TowerType.Frost, "Мороз", "Волна холода замедляет всех врагов вокруг и слегка ранит.",
                cost: 80, damage: 4f, range: 2.0f, fireInterval: 1.2f, new Color(0.5f, 0.85f, 1f)),

            new TowerInfo(TowerType.Sniper, "Снайпер", "Огромная дальность и урон, но редкие выстрелы. Бьёт самого живучего.",
                cost: 125, damage: 55f, range: 5.0f, fireInterval: 2.2f, new Color(0.45f, 0.6f, 0.3f)),
        };

        public static IReadOnlyList<TowerInfo> All => Towers;

        public static TowerInfo Get(TowerType type)
        {
            foreach (TowerInfo info in Towers)
            {
                if (info.Type == type) return info;
            }
            throw new ArgumentOutOfRangeException(nameof(type), type, "Башни такого типа нет в каталоге");
        }
    }
}
