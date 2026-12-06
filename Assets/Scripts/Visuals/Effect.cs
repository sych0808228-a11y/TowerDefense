using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Базовый класс визуальных эффектов: живёт заданное время, плавно исчезает и удаляется.
    /// Наследники меняют только то, КАК эффект анимируется (метод Animate).
    /// </summary>
    public abstract class Effect : MonoBehaviour
    {
        protected SpriteRenderer Sprite { get; private set; }
        private Color startColor;
        private float lifetime;
        private float age;

        protected void Setup(SpriteRenderer sprite, Color color, float lifetime)
        {
            Sprite = sprite;
            startColor = color;
            this.lifetime = lifetime;
            Animate(0f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            Animate(Mathf.Clamp01(age / lifetime));
            if (age >= lifetime) Destroy(gameObject);
        }

        /// <param name="t">Прогресс жизни эффекта от 0 до 1.</param>
        protected virtual void Animate(float t)
        {
            Color color = startColor;
            color.a = startColor.a * (1f - t);
            Sprite.color = color;
        }

        protected static SpriteRenderer CreateRenderer(string name, Vector3 position, Shape shape)
        {
            var go = new GameObject(name);
            go.transform.SetParent(GameManager.Instance.LevelRoot, false);
            go.transform.position = position;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.Get(shape);
            renderer.sortingOrder = SortingOrder.Effect;
            return renderer;
        }

        // Готовые эффекты — чтобы остальному коду не нужно было знать про конкретные классы.
        public static void SpawnExplosion(Vector3 position, float radius) =>
            ExpandEffect.Spawn(position, Shape.Circle, new Color(1f, 0.6f, 0.2f, 0.8f), 0.2f, radius * 2f, 0.35f);

        public static void SpawnFrostPulse(Vector3 position, float radius) =>
            ExpandEffect.Spawn(position, Shape.Ring, new Color(0.6f, 0.9f, 1f, 0.9f), 0.3f, radius * 2f, 0.5f);

        public static void SpawnIceShatter(Vector3 position, float size) =>
            ExpandEffect.Spawn(position, Shape.Star, new Color(0.65f, 0.95f, 1f, 0.95f), size * 0.25f, size, 0.28f);

        public static void SpawnBurst(Vector3 position, Color color, float size) =>
            ExpandEffect.Spawn(position, Shape.Circle, color, size, size * 1.8f, 0.25f);

        public static void SpawnTracer(Vector3 from, Vector3 to, Color color) =>
            TracerEffect.Spawn(from, to, color, 0.07f);
    }
}
