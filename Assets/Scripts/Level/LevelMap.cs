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

        private static readonly Color GrassLight = new Color(0.31f, 0.53f, 0.25f);
        private static readonly Color GrassDark = new Color(0.27f, 0.47f, 0.22f);
        private static readonly Color Road = new Color(0.67f, 0.51f, 0.30f);
        private static readonly Color RoadEdge = new Color(0.35f, 0.28f, 0.17f);

        private readonly bool[,] isPath = new bool[Width, Height];
        private readonly Tower[,] towers = new Tower[Width, Height];
        private readonly List<Vector3> waypoints = new List<Vector3>();

        /// <summary>Точки маршрута врагов в мировых координатах: от портала до замка.</summary>
        public IReadOnlyList<Vector3> Waypoints => waypoints;
        public Vector2Int BaseCell => PathCorners[PathCorners.Length - 1];
        public Vector2Int SpawnCell => new Vector2Int(-1, PathCorners[0].y);

        public LevelMap()
        {
            // Первый waypoint совпадает с центром портала: враг не приезжает из-за границы карты,
            // а материализуется внутри портала и оттуда выходит на дорогу.
            waypoints.Add(CellToWorld(SpawnCell) + Vector3.left * 0.25f);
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

            // Земля выступает за игровое поле, поэтому портал находится в мире, а не в чёрной пустоте.
            var frame = SpriteFactory.Create("Forest Ground", root, Shape.RoundedSquare, new Color(0.10f, 0.20f, 0.13f), 1f, SortingOrder.Background);
            frame.transform.localPosition = new Vector3((Width - 2) / 2f, (Height - 1) / 2f, 0f);
            frame.transform.localScale = new Vector3(Width + 3.2f, Height + 1.2f, 1f);

            var random = new System.Random(7); // фиксированное зерно — декорации всегда на одних местах
            var meadow = SpriteFactory.Create("Continuous Meadow", root, Shape.RoundedSquare, GrassDark, 1f, SortingOrder.Ground);
            meadow.transform.localPosition = new Vector3((Width - 1) / 2f, (Height - 1) / 2f, 0f);
            meadow.transform.localScale = new Vector3(Width, Height, 1f);

            DrawRoadSegment(root, SpawnCell, PathCorners[0]);
            for (int i = 1; i < PathCorners.Length; i++) DrawRoadSegment(root, PathCorners[i - 1], PathCorners[i]);

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (isPath[x, y])
                    {
                        if (random.NextDouble() < 0.25) AddRoadStone(root, cell, random);
                    }
                    if (!isPath[x, y] && random.NextDouble() < 0.15) AddDecoration(root, cell, random);
                }
            }

            // Каменная площадка и продолжение дороги у входа в мир.
            for (int x = -2; x <= -1; x++)
            {
                var ground = SpriteFactory.Create("Portal ground", root, Shape.Hexagon, new Color(0.22f, 0.29f, 0.23f), 1.25f, SortingOrder.Ground);
                ground.transform.localPosition = new Vector3(x, SpawnCell.y, 0f);
            }
            var outsideEdge = SpriteFactory.Create("Road Outside Edge", root, Shape.RoundedSquare, RoadEdge, 1.08f, SortingOrder.Ground);
            outsideEdge.transform.localPosition = CellToWorld(SpawnCell);
            SpriteFactory.Create("Road Outside", root, Shape.RoundedSquare, Road, 0.94f, SortingOrder.Ground + 1)
                .transform.localPosition = CellToWorld(SpawnCell);

            var portalBase = SpriteFactory.Create("Portal Stone Base", root, Shape.Hexagon, new Color(0.18f, 0.16f, 0.22f), 1.28f, SortingOrder.Decoration);
            portalBase.transform.localPosition = CellToWorld(SpawnCell) + Vector3.left * 0.25f;
            SpriteFactory.Create("Portal Rune", portalBase.transform, Shape.Ring, new Color(0.72f, 0.43f, 1f, 0.7f), 0.8f, SortingOrder.Decoration + 1);
            var portal = SpriteFactory.Create("Portal", root, Shape.Diamond, new Color(0.66f, 0.28f, 1f), 0.9f, SortingOrder.Decoration + 2);
            portal.transform.localPosition = CellToWorld(SpawnCell) + Vector3.left * 0.25f;
            portal.gameObject.AddComponent<Spinner>().DegreesPerSecond = 60f;
            SpriteFactory.Create("Portal Core", portal.transform, Shape.Circle, new Color(0.12f, 0.03f, 0.22f), 0.5f, SortingOrder.Decoration + 3);
            for (int i = 0; i < 5; i++)
            {
                var crystal = SpriteFactory.Create("Portal Crystal", root, Shape.Diamond, new Color(0.58f, 0.25f, 0.95f), 0.22f, SortingOrder.Decoration + 1);
                float angle = i * Mathf.PI * 2f / 5f;
                crystal.transform.localPosition = portalBase.transform.localPosition + new Vector3(Mathf.Cos(angle) * 0.62f, Mathf.Sin(angle) * 0.5f, 0f);
            }
        }

        private static void DrawRoadSegment(Transform parent, Vector2Int from, Vector2Int to)
        {
            Vector3 a = CellToWorld(from);
            Vector3 b = CellToWorld(to);
            Vector3 center = (a + b) * 0.5f;
            bool horizontal = from.y == to.y;
            float length = Vector2Int.Distance(from, to) + 1.05f;

            var shadow = SpriteFactory.Create("Road shadow", parent, Shape.RoundedSquare, new Color(0.08f, 0.11f, 0.08f, 0.42f), 1f, SortingOrder.Ground);
            shadow.transform.localPosition = center + new Vector3(0.07f, -0.10f, 0f);
            shadow.transform.localScale = horizontal ? new Vector3(length, 1.34f, 1f) : new Vector3(1.34f, length, 1f);

            var edge = SpriteFactory.Create("Road bank", parent, Shape.RoundedSquare, RoadEdge, 1f, SortingOrder.Ground + 1);
            edge.transform.localPosition = center;
            edge.transform.localScale = horizontal ? new Vector3(length, 1.22f, 1f) : new Vector3(1.22f, length, 1f);

            var road = SpriteFactory.Create("Road", parent, Shape.RoundedSquare, Road, 1f, SortingOrder.Ground + 2);
            road.transform.localPosition = center + Vector3.up * 0.025f;
            road.transform.localScale = horizontal ? new Vector3(length, 0.94f, 1f) : new Vector3(0.94f, length, 1f);
        }

        private static void AddRoadStone(Transform parent, Vector2Int cell, System.Random random)
        {
            var stone = SpriteFactory.Create("Road pebble", parent, Shape.Circle, new Color(0.42f, 0.33f, 0.21f, 0.55f), 0.08f, SortingOrder.Ground + 2);
            stone.transform.localPosition = CellToWorld(cell) + new Vector3((float)random.NextDouble() * 0.5f - 0.25f, (float)random.NextDouble() * 0.5f - 0.25f, 0f);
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
