using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Карта уровня: сетка клеток, дорога врагов и клетки, занятые башнями.
    /// Обычный C#-класс: он хранит данные и один раз рисует тайлы, Update ему не нужен.
    /// Центр клетки (x, y) находится в мировой точке (x, y), одна клетка = одна единица Unity.
    /// </summary>
    public class LevelMap
    {
        public const int Width = 18;
        public const int Height = 10;

        // Повороты дороги в координатах клеток. Между соседними точками дорога идёт по прямой.
        private static readonly Vector2Int[] PathCorners =
        {
            new Vector2Int(0, 8), new Vector2Int(3, 8), new Vector2Int(3, 1), new Vector2Int(8, 1),
            new Vector2Int(8, 8), new Vector2Int(12, 8), new Vector2Int(12, 2), new Vector2Int(15, 2),
            new Vector2Int(15, 6), new Vector2Int(17, 6)
        };

        private static readonly Color GrassLight = new Color(0.40f, 0.66f, 0.32f);
        private static readonly Color GrassDark = new Color(0.36f, 0.61f, 0.29f);
        private static readonly Color Road = new Color(0.82f, 0.71f, 0.49f);

        private readonly bool[,] isPath = new bool[Width, Height];
        private readonly Tower[,] towers = new Tower[Width, Height];
        private readonly List<Vector3> waypoints = new List<Vector3>();

        /// <summary>Точки маршрута врагов в мировых координатах: от портала до замка.</summary>
        public IReadOnlyList<Vector3> Waypoints => waypoints;
        public Vector2Int BaseCell => PathCorners[PathCorners.Length - 1];
        public Vector2Int SpawnCell => new Vector2Int(-1, PathCorners[0].y);

        public LevelMap()
        {
            // Враги появляются из портала за левым краем карты.
            waypoints.Add(CellToWorld(SpawnCell) + Vector3.left * 0.5f);
            for (int i = 0; i < PathCorners.Length; i++)
            {
                waypoints.Add(CellToWorld(PathCorners[i]));
                if (i > 0) MarkPath(PathCorners[i - 1], PathCorners[i]);
            }
        }

        public static Vector3 CellToWorld(Vector2Int cell) => new Vector3(cell.x, cell.y, 0f);

        public static Vector2Int WorldToCell(Vector3 world) =>
            new Vector2Int(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.y));

        public bool IsInside(Vector2Int cell) =>
            cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;

        public bool CanBuild(Vector2Int cell) =>
            IsInside(cell) && !isPath[cell.x, cell.y] && towers[cell.x, cell.y] == null;

        public Tower GetTower(Vector2Int cell) => IsInside(cell) ? towers[cell.x, cell.y] : null;

        public void SetTower(Vector2Int cell, Tower tower) => towers[cell.x, cell.y] = tower;

        private void MarkPath(Vector2Int from, Vector2Int to)
        {
            // System.Math.Sign возвращает -1, 0 или 1 (Mathf.Sign для нуля вернул бы 1).
            var step = new Vector2Int(System.Math.Sign(to.x - from.x), System.Math.Sign(to.y - from.y));
            for (Vector2Int cell = from; cell != to; cell += step) isPath[cell.x, cell.y] = true;
            isPath[to.x, to.y] = true;
        }

        /// <summary>Рисует траву, дорогу, декорации и портал.</summary>
        public void BuildVisuals(Transform parent)
        {
            var root = new GameObject("Map").transform;
            root.SetParent(parent, false);

            // Тёмная рамка вокруг поля
            var frame = SpriteFactory.Create("Frame", root, Shape.RoundedSquare, new Color(0.08f, 0.09f, 0.12f), 1f, SortingOrder.Background);
            frame.transform.localPosition = new Vector3((Width - 1) / 2f, (Height - 1) / 2f, 0f);
            frame.transform.localScale = new Vector3(Width + 0.5f, Height + 0.5f, 1f);

            var random = new System.Random(7); // фиксированное зерно — декорации всегда на одних местах
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    Color color = isPath[x, y] ? Road : ((x + y) % 2 == 0 ? GrassLight : GrassDark);
                    SpriteFactory.Create($"Tile {x},{y}", root, Shape.Square, color, 1f, SortingOrder.Ground)
                        .transform.localPosition = CellToWorld(cell);

                    if (!isPath[x, y] && random.NextDouble() < 0.15) AddDecoration(root, cell, random);
                }
            }

            // Кусок дороги за краем карты и портал, из которого выходят враги
            SpriteFactory.Create("Road Outside", root, Shape.Square, Road, 1f, SortingOrder.Ground)
                .transform.localPosition = CellToWorld(SpawnCell);

            var portal = SpriteFactory.Create("Portal", root, Shape.Diamond, new Color(0.55f, 0.25f, 0.85f), 0.9f, SortingOrder.Decoration);
            portal.transform.localPosition = CellToWorld(SpawnCell);
            portal.gameObject.AddComponent<Spinner>().DegreesPerSecond = 60f;
            SpriteFactory.Create("Portal Core", portal.transform, Shape.Circle, new Color(0.15f, 0.05f, 0.25f), 0.5f, SortingOrder.Decoration + 1);
        }

        private static void AddDecoration(Transform parent, Vector2Int cell, System.Random random)
        {
            bool flower = random.NextDouble() < 0.5;
            Color color = flower ? new Color(0.95f, 0.9f, 0.5f) : new Color(0.25f, 0.45f, 0.2f);
            float size = flower ? 0.1f : 0.22f;
            var offset = new Vector3((float)random.NextDouble() * 0.6f - 0.3f, (float)random.NextDouble() * 0.6f - 0.3f, 0f);

            SpriteFactory.Create("Decoration", parent, Shape.Circle, color, size, SortingOrder.Decoration)
                .transform.localPosition = CellToWorld(cell) + offset;
        }
    }
}
