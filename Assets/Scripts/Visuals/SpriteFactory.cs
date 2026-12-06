using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    public enum Shape
    {
        Square,
        RoundedSquare,
        Circle,
        Ring,
        Diamond,
        Triangle,
        Hexagon,
        Star
    }

    /// <summary>
    /// Рисует простые белые фигуры прямо из кода — проекту не нужны файлы картинок.
    /// Цвет задаётся через SpriteRenderer.color, поэтому одного белого круга хватает на все круглые объекты.
    /// Готовые спрайты кэшируются в словаре и создаются только один раз.
    /// </summary>
    public static class SpriteFactory
    {
        private const int Size = 64;
        private static readonly Dictionary<Shape, Sprite> cache = new Dictionary<Shape, Sprite>();

        public static Sprite Get(Shape shape)
        {
            if (cache.TryGetValue(shape, out Sprite sprite) && sprite != null) return sprite;

            sprite = CreateSprite(shape);
            cache[shape] = sprite;
            return sprite;
        }

        /// <summary>Создаёт дочерний объект со спрайтом. size — размер в клетках (1 = одна клетка).</summary>
        public static SpriteRenderer Create(string name, Transform parent, Shape shape, Color color, float size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size, size, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Get(shape);
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        public static Color Darken(Color color, float factor) =>
            new Color(color.r * factor, color.g * factor, color.b * factor, color.a);

        private static Sprite CreateSprite(Shape shape)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[Size * Size];
            float radius = Size / 2f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    byte alpha = (byte)(Alpha(shape, dx, dy, radius) * 255f);
                    pixels[y * Size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        /// <summary>Прозрачность пикселя (0..1) для каждой фигуры. Плавный край даёт сглаживание.</summary>
        private static float Alpha(Shape shape, float dx, float dy, float radius)
        {
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            switch (shape)
            {
                case Shape.Circle:
                    return Mathf.Clamp01(radius - distance);

                case Shape.Ring:
                    const float thickness = 3f;
                    return Mathf.Min(Mathf.Clamp01(radius - distance), Mathf.Clamp01(distance - (radius - thickness)));

                case Shape.RoundedSquare:
                    const float corner = 10f;
                    float qx = Mathf.Max(Mathf.Abs(dx) - (radius - corner), 0f);
                    float qy = Mathf.Max(Mathf.Abs(dy) - (radius - corner), 0f);
                    return Mathf.Clamp01(corner - Mathf.Sqrt(qx * qx + qy * qy));

                case Shape.Diamond:
                    return Mathf.Clamp01((radius - (Mathf.Abs(dx) + Mathf.Abs(dy))) * 0.7f);

                case Shape.Triangle:
                    // Равнобедренный треугольник, направленный вверх.
                    float triangleHalfWidth = (radius - dy) * 0.58f;
                    float triangleEdge = Mathf.Min(dy + radius, triangleHalfWidth - Mathf.Abs(dx));
                    return Mathf.Clamp01(triangleEdge);

                case Shape.Hexagon:
                    // Signed-distance приближение правильного шестиугольника.
                    float hx = Mathf.Abs(dx);
                    float hy = Mathf.Abs(dy);
                    float hexDistance = Mathf.Max(hx * 0.8660254f + hy * 0.5f, hy);
                    return Mathf.Clamp01(radius - hexDistance);

                case Shape.Star:
                    float angle = Mathf.Atan2(dy, dx);
                    float starRadius = radius * (0.62f + 0.38f * Mathf.Abs(Mathf.Cos(angle * 5f)));
                    return Mathf.Clamp01(starRadius - distance);

                default:
                    return 1f;
            }
        }
    }
}
