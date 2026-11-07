using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Фабрика врагов (паттерн «Фабрика»): по типу создаёт объект нужного класса.
    /// Остальной код получает просто Enemy и не знает, какой именно наследник создан.
    /// </summary>
    public static class EnemyFactory
    {
        public static Enemy Create(EnemyType type, Transform parent, IReadOnlyList<Vector3> path, float healthMultiplier)
        {
            var go = new GameObject(type + " Enemy");
            go.transform.SetParent(parent, false);

            Enemy enemy;
            switch (type)
            {
                case EnemyType.Basic: enemy = go.AddComponent<BasicEnemy>(); break;
                case EnemyType.Fast: enemy = go.AddComponent<FastEnemy>(); break;
                case EnemyType.Armored: enemy = go.AddComponent<ArmoredEnemy>(); break;
                case EnemyType.Boss: enemy = go.AddComponent<BossEnemy>(); break;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, "Неизвестный тип врага");
            }

            enemy.Init(path, healthMultiplier);
            return enemy;
        }
    }
}
