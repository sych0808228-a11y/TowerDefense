using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Босс последней волны. Переопределяет сразу несколько методов:
    /// Update — регенерирует здоровье, ApplySlow — наполовину устойчив к замедлению, BuildVisual — корона.
    /// </summary>
    public class BossEnemy : Enemy
    {
        private const float RegenPerSecond = 0.006f; // 0.6% от максимума в секунду
        private const float SlowResistance = 0.5f;

        private static readonly EnemyStats BossStats =
            new EnemyStats("Тролль-вожак", maxHealth: 900f, speed: 0.6f, reward: 150, damageToBase: 10, new Color(0.6f, 0.3f, 0.8f), size: 1.1f);

        protected override EnemyStats Stats => BossStats;

        protected override void Update()
        {
            base.Update();
            if (IsAlive) Health = Mathf.Min(MaxHealth, Health + MaxHealth * RegenPerSecond * Time.deltaTime);
        }

        public override void ApplySlow(float factor, float duration)
        {
            // Замедление 50% превращается в 25%, и длится вдвое меньше
            base.ApplySlow(Mathf.Lerp(1f, factor, SlowResistance), duration * SlowResistance);
        }

        protected override void BuildVisual()
        {
            base.BuildVisual();
            Color horn = new Color(0.92f, 0.82f, 0.6f);
            for (int side = -1; side <= 1; side += 2)
            {
                var hornPiece = SpriteFactory.Create("Horn", transform, Shape.Triangle, horn, 0.36f, SortingOrder.Enemy - 1);
                hornPiece.transform.localPosition = new Vector3(side * 0.42f, 0.36f, 0f);
                hornPiece.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 35f);
            }

            var crown = SpriteFactory.Create("Crown", transform, Shape.Star, new Color(1f, 0.78f, 0.12f), 0.52f, SortingOrder.Enemy + 4);
            crown.transform.localPosition = new Vector3(0f, 0.52f, 0f);

            SpriteFactory.Create("Crown Jewel", crown.transform, Shape.Diamond, new Color(0.95f, 0.18f, 0.3f), 0.32f, SortingOrder.Enemy + 5);

            for (int side = -1; side <= 1; side += 2)
            {
                var brow = SpriteFactory.Create("Angry Brow", transform, Shape.Square, new Color(0.18f, 0.08f, 0.2f), 1f, SortingOrder.Enemy + 4);
                brow.transform.localPosition = new Vector3(side * 0.2f, 0.18f, 0f);
                brow.transform.localScale = new Vector3(0.24f, 0.055f, 1f);
                brow.transform.localRotation = Quaternion.Euler(0f, 0f, side * 18f);
            }
        }
    }
}
