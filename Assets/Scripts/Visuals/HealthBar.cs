using UnityEngine;

namespace TowerDefense
{
    /// <summary>Полоска здоровья над врагом. Видна только когда враг ранен.</summary>
    public class HealthBar
    {
        private const float Height = 0.08f;
        private static readonly Color FullColor = new Color(0.3f, 0.9f, 0.3f);
        private static readonly Color EmptyColor = new Color(0.95f, 0.25f, 0.2f);

        private readonly GameObject root;
        private readonly SpriteRenderer fill;
        private readonly float width;

        public HealthBar(Transform parent, float yOffset, float width)
        {
            this.width = width;

            root = new GameObject("Health Bar");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, yOffset, 0f);

            var back = SpriteFactory.Create("Back", root.transform, Shape.Square, new Color(0f, 0f, 0f, 0.7f), 1f, SortingOrder.HealthBar);
            back.transform.localScale = new Vector3(width + 0.04f, Height + 0.04f, 1f);

            fill = SpriteFactory.Create("Fill", root.transform, Shape.Square, FullColor, 1f, SortingOrder.HealthBar + 1);
            SetValue(1f);
        }

        /// <param name="ratio">Доля оставшегося здоровья от 0 до 1.</param>
        public void SetValue(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            root.SetActive(ratio < 0.999f);

            // Спрайт центрирован, поэтому при уменьшении сдвигаем его влево — полоска «тает» справа.
            fill.transform.localScale = new Vector3(width * ratio, Height, 1f);
            fill.transform.localPosition = new Vector3(-width * (1f - ratio) / 2f, 0f, 0f);
            fill.color = Color.Lerp(EmptyColor, FullColor, ratio);
        }
    }
}
