using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public enum MapTheme
    {
        Forest,
        AutumnRuins,
        FrozenValley
    }

    /// <summary>
    /// Карта уровня: сетка клеток, дорога врагов и клетки, занятые башнями.
    /// Обычный C#-класс: он хранит данные и один раз рисует тайлы, Update ему не нужен.
    /// Центр клетки (x, y) находится в мировой точке (x, y), одна клетка = одна единица Unity.
    /// </summary>
    public class LevelMap
    {
        public const int Width = 18;
        public const int Height = 10;
        // Полный видимый мир камеры, включая поля слева от портала и справа под интерфейсом.
        private const float BackgroundWidth = 25f;
        private static readonly Vector3 BackgroundCenter = new Vector3(9.2f, 3.95f, 0f);

        // Повороты дороги в координатах клеток. Между соседними точками дорога идёт по прямой.
        private static readonly Vector2Int[] ForestPath =
        {
            new Vector2Int(0, 8), new Vector2Int(3, 8), new Vector2Int(3, 1), new Vector2Int(8, 1),
            new Vector2Int(8, 8), new Vector2Int(12, 8), new Vector2Int(12, 2), new Vector2Int(15, 2),
            new Vector2Int(15, 6), new Vector2Int(17, 6)
        };
        private static readonly Vector2Int[] AutumnPath =
        {
            new Vector2Int(0, 7), new Vector2Int(4, 7), new Vector2Int(4, 3), new Vector2Int(2, 3),
            new Vector2Int(2, 1), new Vector2Int(10, 1), new Vector2Int(10, 5), new Vector2Int(14, 5),
            new Vector2Int(14, 8), new Vector2Int(17, 8)
        };
        private static readonly Vector2Int[] FrozenPath =
        {
            new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(3, 8), new Vector2Int(8, 8),
            new Vector2Int(8, 2), new Vector2Int(13, 2), new Vector2Int(13, 6), new Vector2Int(17, 6)
        };

        private static readonly Vector2Int[] ForestBuildSites =
        {
            new Vector2Int(1, 6), new Vector2Int(1, 3), new Vector2Int(2, 0), new Vector2Int(5, 5),
            new Vector2Int(5, 2), new Vector2Int(6, 7), new Vector2Int(10, 6), new Vector2Int(10, 2),
            new Vector2Int(13, 5), new Vector2Int(14, 0), new Vector2Int(16, 4), new Vector2Int(16, 8)
        };
        private static readonly Vector2Int[] AutumnBuildSites =
        {
            new Vector2Int(1, 5), new Vector2Int(1, 1), new Vector2Int(3, 5), new Vector2Int(5, 7),
            new Vector2Int(6, 3), new Vector2Int(6, 0), new Vector2Int(9, 7), new Vector2Int(11, 3),
            new Vector2Int(12, 7), new Vector2Int(13, 2), new Vector2Int(15, 5), new Vector2Int(16, 7)
        };
        private static readonly Vector2Int[] FrozenBuildSites =
        {
            new Vector2Int(1, 3), new Vector2Int(1, 7), new Vector2Int(4, 6), new Vector2Int(5, 9),
            new Vector2Int(6, 3), new Vector2Int(7, 1), new Vector2Int(9, 5), new Vector2Int(10, 1),
            new Vector2Int(11, 4), new Vector2Int(12, 7), new Vector2Int(14, 4), new Vector2Int(15, 8)
        };

        private static readonly Color GrassLight = new Color(0.31f, 0.53f, 0.25f);
        private static readonly Color GrassDark = new Color(0.27f, 0.47f, 0.22f);
        private static readonly Color Road = new Color(0.67f, 0.51f, 0.30f);

        private readonly bool[,] isPath = new bool[Width, Height];
        private readonly bool[,] isBuildSite = new bool[Width, Height];
        private readonly Tower[,] towers = new Tower[Width, Height];
        private readonly List<Vector3> waypoints = new List<Vector3>();
        private static Sprite roadTextureSprite;
        private readonly Vector2Int[] pathCorners;
        private readonly Vector2Int[] buildSites;
        public MapTheme Theme { get; }

        /// <summary>Точки маршрута врагов в мировых координатах: от портала до замка.</summary>
        public IReadOnlyList<Vector3> Waypoints => waypoints;
        public Vector2Int BaseCell => pathCorners[pathCorners.Length - 1];
        public Vector2Int SpawnCell => new Vector2Int(-1, pathCorners[0].y);
        public IReadOnlyList<Vector2Int> BuildSites => buildSites;

        public LevelMap(MapTheme theme = MapTheme.Forest)
        {
            Theme = theme;
            pathCorners = GetPath(theme);
            buildSites = GetBuildSites(theme);
            // Первый waypoint совпадает с центром портала: враг не приезжает из-за границы карты,
            // а материализуется внутри портала и оттуда выходит на дорогу.
            waypoints.Add(CellToWorld(SpawnCell) + Vector3.left * 0.25f);
            for (int i = 0; i < pathCorners.Length; i++)
            {
                waypoints.Add(CellToWorld(pathCorners[i]));
                if (i > 0) MarkPath(pathCorners[i - 1], pathCorners[i]);
            }
            foreach (Vector2Int site in buildSites) isBuildSite[site.x, site.y] = true;
        }

        private static Vector2Int[] GetPath(MapTheme theme)
        {
            switch (theme)
            {
                case MapTheme.AutumnRuins: return AutumnPath;
                case MapTheme.FrozenValley: return FrozenPath;
                default: return ForestPath;
            }
        }

        private static Vector2Int[] GetBuildSites(MapTheme theme)
        {
            switch (theme)
            {
                case MapTheme.AutumnRuins: return AutumnBuildSites;
                case MapTheme.FrozenValley: return FrozenBuildSites;
                default: return ForestBuildSites;
            }
        }

        public static string GetDisplayName(MapTheme theme)
        {
            switch (theme)
            {
                case MapTheme.AutumnRuins: return "ОСЕННИЕ РУИНЫ";
                case MapTheme.FrozenValley: return "ЛЕДЯНАЯ ДОЛИНА";
                default: return "ИЗУМРУДНЫЙ ЛЕС";
            }
        }

        public static Vector3 CellToWorld(Vector2Int cell) => new Vector3(cell.x, cell.y, 0f);

        public static Vector2Int WorldToCell(Vector3 world) =>
            new Vector2Int(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.y));

        public bool IsInside(Vector2Int cell) =>
            cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;

        public bool CanBuild(Vector2Int cell) =>
            IsInside(cell) && isBuildSite[cell.x, cell.y] && !isPath[cell.x, cell.y] && towers[cell.x, cell.y] == null;

        public bool IsBuildSite(Vector2Int cell) => IsInside(cell) && isBuildSite[cell.x, cell.y];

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

            var random = new System.Random(7); // фиксированное зерно — декорации всегда на одних местах
            bool hasArtTerrain = BuildArtTerrain(root);
            if (!hasArtTerrain)
            {
                var meadow = SpriteFactory.Create("Continuous Meadow", root, Shape.RoundedSquare, GrassDark, 1f, SortingOrder.Ground);
                meadow.transform.localPosition = BackgroundCenter;
                meadow.transform.localScale = new Vector3(BackgroundWidth, BackgroundWidth / (16f / 9f), 1f);
            }

            // Дорога начинается у портала. Пространство до края экрана закрывает цельный
            // фон ландшафта, а не искусственная заплатка из дорожного тайла.
            DrawRoadSegment(root, SpawnCell, pathCorners[0]);
            for (int i = 1; i < pathCorners.Length; i++) DrawRoadSegment(root, pathCorners[i - 1], pathCorners[i]);
            foreach (Vector2Int site in buildSites) DrawBuildSite(root, site);

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (isPath[x, y])
                    {
                        if (random.NextDouble() < 0.25) AddRoadStone(root, cell, random);
                    }
                    if (!hasArtTerrain && !isPath[x, y] && random.NextDouble() < 0.15) AddDecoration(root, cell, random);
                }
            }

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

        private bool BuildArtTerrain(Transform parent)
        {
            string resource = Theme == MapTheme.AutumnRuins ? "Map/autumn-ruins" :
                Theme == MapTheme.FrozenValley ? "Map/frozen-valley" : "Map/forest-clearing";
            Texture2D texture = Resources.Load<Texture2D>(resource);
            if (texture == null) return false;

            var terrainObject = new GameObject("Painted Forest Terrain");
            terrainObject.transform.SetParent(parent, false);
            terrainObject.transform.localPosition = BackgroundCenter;

            var renderer = terrainObject.AddComponent<SpriteRenderer>();
            // Изображения карт имеют формат 16:9. Этот размер немного превышает
            // максимальную область камеры, поэтому фон закрывает её целиком без полос.
            float pixelsPerUnit = texture.width / BackgroundWidth;
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            renderer.sortingOrder = SortingOrder.Ground;
            return true;
        }

        private void DrawRoadSegment(Transform parent, Vector2Int from, Vector2Int to)
        {
            Vector3 a = CellToWorld(from);
            Vector3 b = CellToWorld(to);
            Vector3 center = (a + b) * 0.5f;
            bool horizontal = from.y == to.y;
            float length = Vector2Int.Distance(from, to) + 1.05f;

            // На снегу коричневая грунтовая текстура выглядит чужеродно, поэтому ледяная
            // карта использует собственную светлую дорожку с мягкими круглыми стыками.
            Sprite texturedRoad = Theme == MapTheme.FrozenValley ? null : GetRoadTextureSprite();
            if (texturedRoad != null)
            {
                var roadObject = new GameObject("Painted Dirt Road");
                roadObject.transform.SetParent(parent, false);
                roadObject.transform.localPosition = center + Vector3.up * 0.025f;
                var renderer = roadObject.AddComponent<SpriteRenderer>();
                renderer.sprite = texturedRoad;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.size = horizontal ? new Vector2(length, 0.94f) : new Vector2(0.94f, length);
                renderer.sortingOrder = SortingOrder.Ground + 1;
                renderer.color = GetRoadTint();
            }
            else
            {
                Color roadColor = Theme == MapTheme.FrozenValley ? new Color(0.73f, 0.84f, 0.91f) : Road;
                var road = SpriteFactory.Create("Road", parent, Shape.RoundedSquare, roadColor, 1f, SortingOrder.Ground + 1);
                road.transform.localPosition = center + Vector3.up * 0.025f;
                road.transform.localScale = horizontal ? new Vector3(length, 0.94f, 1f) : new Vector3(0.94f, length, 1f);
            }
        }

        private Color GetRoadTint()
        {
            if (Theme == MapTheme.FrozenValley) return new Color(0.72f, 0.84f, 0.94f);
            if (Theme == MapTheme.AutumnRuins) return new Color(0.96f, 0.78f, 0.58f);
            return new Color(0.90f, 0.86f, 0.74f);
        }

        private void DrawBuildSite(Transform parent, Vector2Int cell)
        {
            Color stone = Theme == MapTheme.FrozenValley ? new Color(0.48f, 0.62f, 0.70f, 0.88f) :
                Theme == MapTheme.AutumnRuins ? new Color(0.38f, 0.27f, 0.18f, 0.88f) :
                new Color(0.28f, 0.34f, 0.27f, 0.88f);
            var pad = SpriteFactory.Create("Build Site", parent, Shape.Hexagon, stone, 0.82f, SortingOrder.Ground + 2);
            pad.transform.localPosition = CellToWorld(cell);
            SpriteFactory.Create("Build Site Center", pad.transform, Shape.Circle,
                new Color(0.12f, 0.16f, 0.14f, 0.5f), 0.52f, SortingOrder.Ground + 3);

            var horizontal = SpriteFactory.Create("Build Plus H", pad.transform, Shape.RoundedSquare,
                new Color(0.82f, 0.78f, 0.58f, 0.8f), 1f, SortingOrder.Ground + 4);
            horizontal.transform.localScale = new Vector3(0.32f, 0.07f, 1f);
            var vertical = SpriteFactory.Create("Build Plus V", pad.transform, Shape.RoundedSquare,
                new Color(0.82f, 0.78f, 0.58f, 0.8f), 1f, SortingOrder.Ground + 4);
            vertical.transform.localScale = new Vector3(0.07f, 0.32f, 1f);
        }

        private static Sprite GetRoadTextureSprite()
        {
            if (roadTextureSprite != null) return roadTextureSprite;
            Texture2D texture = Resources.Load<Texture2D>("Map/dirt-road");
            if (texture == null) return null;
            texture.wrapMode = TextureWrapMode.Repeat;
            roadTextureSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width, 0u, SpriteMeshType.FullRect);
            return roadTextureSprite;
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
