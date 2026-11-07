namespace TowerDefense
{
    /// <summary>
    /// Всё, что может получать урон: враги и замок игрока.
    /// Код, который наносит урон, не знает конкретный класс цели — только этот интерфейс.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount);
    }
}
