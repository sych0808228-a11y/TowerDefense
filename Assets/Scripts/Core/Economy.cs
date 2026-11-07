using System;

namespace TowerDefense
{
    /// <summary>
    /// Кошелёк игрока. Пример инкапсуляции: золото нельзя изменить напрямую (private set),
    /// только через методы, которые проверяют правила (нельзя уйти в минус).
    /// Обычный C#-класс, не MonoBehaviour: ему не нужны Update и объект на сцене.
    /// </summary>
    public class Economy
    {
        public int Gold { get; private set; }
        public int TotalEarned { get; private set; }

        public Economy(int startGold)
        {
            Gold = startGold;
        }

        public bool CanAfford(int cost) => Gold >= cost;

        /// <summary>Списывает золото, если его хватает. Возвращает true, если покупка удалась.</summary>
        public bool TrySpend(int cost)
        {
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost), "Цена не может быть отрицательной");
            if (!CanAfford(cost)) return false;

            Gold -= cost;
            return true;
        }

        public void Earn(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
            TotalEarned += amount;
        }
    }
}
