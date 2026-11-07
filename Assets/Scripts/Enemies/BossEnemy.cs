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
            for (int i = -1; i <= 1; i++)
            {
                SpriteFactory.Create("Crown", transform, Shape.Diamond, new Color(1f, 0.85f, 0.2f), 0.25f, SortingOrder.Enemy + 1)
                    .transform.localPosition = new Vector3(i * 0.2f, 0.5f, 0f);
            }
        }
    }
}
