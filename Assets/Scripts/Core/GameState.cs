namespace TowerDefense
{
    /// <summary>Состояния игрового цикла: меню → игра (⇄ пауза) → победа / поражение → снова игра или меню.</summary>
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Victory,
        Defeat
    }
}
