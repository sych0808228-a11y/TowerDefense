namespace TowerDefense
{
    /// <summary>Пушка: стреляет ядрами, которые взрываются и наносят урон по площади.</summary>
    public class CannonTower : Tower
    {
        private const float BallSpeed = 6f;

        public float SplashRadius => 1.0f + 0.15f * (Level - 1);

        public override string ExtraInfo => $"Радиус взрыва: {SplashRadius:0.##}";

        protected override float BarrelLength => 0.4f;
        protected override float BarrelWidth => 0.24f;

        protected override void Attack(Enemy target)
        {
            CannonBall ball = Projectile.Launch<CannonBall>(MuzzlePosition, target, Damage, BallSpeed, Enemies);
            ball.SplashRadius = SplashRadius;
        }
    }
}
