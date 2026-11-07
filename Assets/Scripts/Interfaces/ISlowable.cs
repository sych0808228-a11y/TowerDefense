namespace TowerDefense
{
    /// <summary>Всё, что можно замедлить (использует морозная башня).</summary>
    public interface ISlowable
    {
        /// <param name="factor">Множитель скорости: 0.5 — в два раза медленнее.</param>
        /// <param name="duration">Сколько секунд действует замедление.</param>
        void ApplySlow(float factor, float duration);
    }
}
