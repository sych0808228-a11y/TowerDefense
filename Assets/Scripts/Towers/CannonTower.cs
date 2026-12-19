using UnityEngine;

namespace TowerDefense
{
    /// <summary>Пушка: стреляет ядрами, которые взрываются и наносят урон по площади.</summary>
    public class CannonTower : Tower
    {
        private const float BallSpeed = 6f;

        public float SplashRadius => 1.0f + 0.15f * (Level - 1);

        public override string ExtraInfo => Level >= 3
            ? $"Радиус {SplashRadius:0.##} · контузия · ледяной раскол +50%"
            : $"Радиус взрыва: {SplashRadius:0.##} · ледяной раскол +50%";

        protected override float BarrelLength => 0.4f;
        protected override float BarrelWidth => 0.24f;

        protected override Transform BuildHead()
        {
            Transform head = base.BuildHead();
            Color iron = new Color(0.16f, 0.17f, 0.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                var wheel = SpriteFactory.Create("Cannon Wheel", head, Shape.Ring, iron, 0.28f, SortingOrder.TowerHead + 3);
                wheel.transform.localPosition = new Vector3(0.04f, side * 0.24f, 0f);
            }
            var muzzle = SpriteFactory.Create("Wide Muzzle", head, Shape.RoundedSquare, iron, 1f, SortingOrder.TowerHead + 3);
            muzzle.transform.localPosition = new Vector3(BarrelLength, 0f, 0f);
            muzzle.transform.localScale = new Vector3(0.12f, 0.32f, 1f);
            return head;
        }

        protected override void Attack(Enemy target)
        {
            CannonBall ball = Projectile.Launch<CannonBall>(MuzzlePosition, target, Damage, BallSpeed, Enemies);
            ball.SplashRadius = SplashRadius;
            ball.AppliesConcussion = Level >= 3;
        }
    }
}
