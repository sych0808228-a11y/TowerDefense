namespace TowerDefense
{
    /// <summary>Порядок отрисовки спрайтов: чем больше число, тем «выше» объект.</summary>
    public static class SortingOrder
    {
        public const int Background = -1;
        public const int Ground = 0;
        public const int Decoration = 1;
        public const int RangePreview = 2;
        public const int Base = 4;
        public const int Enemy = 6;
        public const int Tower = 6;
        public const int TowerHead = 8;
        public const int Projectile = 12;
        public const int Effect = 13;
        public const int HealthBar = 14;
        public const int Ghost = 16;
    }
}
