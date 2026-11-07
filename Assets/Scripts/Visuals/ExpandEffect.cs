using UnityEngine;

namespace TowerDefense
{
    /// <summary>Круг или кольцо, которое расширяется и тает (взрыв, морозная волна, смерть врага).</summary>
    public class ExpandEffect : Effect
    {
        private float fromSize;
        private float toSize;

        public static void Spawn(Vector3 position, Shape shape, Color color, float fromSize, float toSize, float lifetime)
        {
            SpriteRenderer renderer = CreateRenderer("Expand Effect", position, shape);
            var effect = renderer.gameObject.AddComponent<ExpandEffect>();
            effect.fromSize = fromSize;
            effect.toSize = toSize;
            effect.Setup(renderer, color, lifetime);
        }

        protected override void Animate(float t)
        {
            base.Animate(t);
            float easeOut = 1f - (1f - t) * (1f - t);
            float size = Mathf.Lerp(fromSize, toSize, easeOut);
            transform.localScale = new Vector3(size, size, 1f);
        }
    }
}
