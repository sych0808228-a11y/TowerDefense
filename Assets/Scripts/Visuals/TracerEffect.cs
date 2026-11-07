using UnityEngine;

namespace TowerDefense
{
    /// <summary>Тонкая линия выстрела снайпера от дула до цели. Анимация — та, что в базовом классе (просто тает).</summary>
    public class TracerEffect : Effect
    {
        public static void Spawn(Vector3 from, Vector3 to, Color color, float width)
        {
            Vector3 direction = to - from;
            SpriteRenderer renderer = CreateRenderer("Tracer", (from + to) / 2f, Shape.Square);
            renderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            renderer.transform.localScale = new Vector3(direction.magnitude, width, 1f);

            var effect = renderer.gameObject.AddComponent<TracerEffect>();
            effect.Setup(renderer, color, 0.15f);
        }
    }
}
