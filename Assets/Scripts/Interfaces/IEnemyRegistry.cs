using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// «Справочник» живых врагов. Башни и снаряды зависят от этого интерфейса,
    /// а не от конкретного класса WaveSpawner (принцип инверсии зависимостей).
    /// </summary>
    public interface IEnemyRegistry
    {
        IReadOnlyList<Enemy> ActiveEnemies { get; }

        /// <summary>Возвращает НОВЫЙ список живых врагов в радиусе — его можно спокойно менять и перебирать.</summary>
        List<Enemy> GetEnemiesInRadius(Vector3 center, float radius);
    }
}
