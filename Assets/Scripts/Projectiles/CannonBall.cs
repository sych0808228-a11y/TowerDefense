using UnityEngine;

namespace TowerDefense
{
    /// <summary>Ядро: летит в точку (не самонаводится) и взрывается, задевая всех врагов в радиусе.</summary>
    public class CannonBall : Projectile
    {
        public const float FrozenDamageMultiplier = 1.5f;

        public float SplashRadius { get; set; } = 1f;
        public bool AppliesConcussion { get; set; }

        protected override bool IsHoming => false;

        protected override void BuildVisual()
        {
            SpriteFactory.Create("Ball Outline", transform, Shape.Circle, new Color(0.04f, 0.04f, 0.05f), 0.29f, SortingOrder.Projectile);
            SpriteFactory.Create("Ball", transform, Shape.Circle, new Color(0.18f, 0.19f, 0.22f), 0.24f, SortingOrder.Projectile + 1);
            var shine = SpriteFactory.Create("Ball Shine", transform, Shape.Circle, new Color(1f, 1f, 1f, 0.45f), 0.07f, SortingOrder.Projectile + 2);
            shine.transform.localPosition = new Vector3(-0.06f, 0.06f, 0f);
        }

        protected override void OnHit(Vector3 point)
        {
            foreach (Enemy enemy in Enemies.GetEnemiesInRadius(point, SplashRadius))
            {
                bool shatter = enemy.IsSlowed;
                enemy.TakeDamage(CalculateDamage(Damage, shatter));
                if (AppliesConcussion) enemy.ApplySlow(0.72f, 0.9f);
                if (shatter) Effect.SpawnIceShatter(enemy.transform.position, 0.55f);
            }
            Effect.SpawnExplosion(point, SplashRadius);
        }

        /// <summary>Чистая функция вынесена отдельно, чтобы механику легко было покрыть тестом.</summary>
        public static float CalculateDamage(float baseDamage, bool targetIsSlowed) =>
            baseDamage * (targetIsSlowed ? FrozenDamageMultiplier : 1f);
    }
}
