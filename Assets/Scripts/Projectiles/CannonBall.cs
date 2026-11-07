using UnityEngine;

namespace TowerDefense
{
    /// <summary>Ядро: летит в точку (не самонаводится) и взрывается, задевая всех врагов в радиусе.</summary>
    public class CannonBall : Projectile
    {
        public float SplashRadius { get; set; } = 1f;

        protected override bool IsHoming => false;

        protected override void BuildVisual()
        {
            SpriteFactory.Create("Ball", transform, Shape.Circle, new Color(0.15f, 0.15f, 0.17f), 0.24f, SortingOrder.Projectile);
        }

        protected override void OnHit(Vector3 point)
        {
            foreach (Enemy enemy in Enemies.GetEnemiesInRadius(point, SplashRadius))
            {
                enemy.TakeDamage(Damage);
            }
            Effect.SpawnExplosion(point, SplashRadius);
        }
    }
}
