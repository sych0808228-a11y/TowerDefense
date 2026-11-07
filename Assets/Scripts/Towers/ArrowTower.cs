namespace TowerDefense
{
    /// <summary>Лучник: выпускает самонаводящиеся стрелы.</summary>
    public class ArrowTower : Tower
    {
        private const float ArrowSpeed = 9f;

        protected override void Attack(Enemy target)
        {
            Projectile.Launch<Arrow>(MuzzlePosition, target, Damage, ArrowSpeed, Enemies);
        }
    }
}
