# Tower Defense — экзаменационный проект по ООП

## Изюминка: ледяной раскол

Морозная и пушечная башни образуют комбо: ядро наносит замедленному врагу на 50% больше урона и показывает голубую вспышку. Механика поощряет смешивать типы башен, а в коде демонстрирует взаимодействие объектов через `Enemy.IsSlowed` и чистую функцию `CannonBall.CalculateDamage`.

Автоматические проверки запускаются из Unity: **Tools → Tower Defense → Run Tests**.

Дополнительный выбор риска: досрочный вызов волны приносит по одной монете за каждую оставшуюся секунду ожидания.

2D Tower Defense на **Unity 6 (C#)**. Три карты, 10 волн врагов, 4 вида башен, 4 вида врагов.

Классический игровой цикл: строительство только на тактических площадках, разведка и тип опасности следующей волны, досрочный вызов за золото, три приоритета цели у башен, продажа и бонус за волну без прорывов. На 3 уровне каждая башня открывает специализацию: двойной залп, контузию, глубокую заморозку или критический выстрел.

- **Победа** — пережить 10 волн.
- **Поражение** — здоровье замка упало до 0.
- После победы/поражения можно начать заново или выйти в меню — игровой цикл замкнут.

## Визуальная версия

- Авторский фэнтези-фон главного меню и единый стиль интерфейса.
- Цельный ландшафт без видимой клеточной сетки и многослойная дорога.
- Враги материализуются внутри оформленного портала.
- После установки башни режим строительства автоматически выключается.

## Как запустить

1. Unity Hub → **Add → Add project from disk** → выбрать папку `TowerDefense`.
2. Открыть проект (если Hub спросит версию — выбрать установленную Unity 6).
3. Нажать **Play** ▶. Сцену настраивать не нужно — игра создаётся из кода.

## Управление

| Действие | Клавиша / мышь |
|---|---|
| Выбрать башню | 1–4 или кнопка внизу |
| Построить | ЛКМ по траве |
| Выбрать построенную башню | ЛКМ по башне |
| Сменить приоритет цели башни | T или кнопка в панели башни |
| Улучшить / продать | U / Delete (или кнопки) |
| Отмена | ПКМ / Esc |
| Вызвать волну раньше | Space |
| Пауза / ускорение x2 | P / F |
| Ремонт крепости | R |
| Форсаж башен (+75% скорости на 10 секунд) | Q |

## Структура проекта

```
Assets/
├── Editor/SceneSetup.cs        — (только редактор) создаёт сцену и настраивает сборку
└── Scripts/
    ├── Core/        GameManager, GameState, Economy, PlayerBase
    ├── Interfaces/  IDamageable, ISlowable, IEnemyRegistry
    ├── Level/       LevelMap — сетка, дорога, клетки под башни
    ├── Enemies/     Enemy (abstract) → BasicEnemy, FastEnemy, ArmoredEnemy, BossEnemy; EnemyFactory, EnemyStats
    ├── Towers/      Tower (abstract) → ArrowTower, CannonTower, FrostTower, SniperTower; TowerFactory, TowerInfo/TowerCatalog
    ├── Projectiles/ Projectile (abstract) → Arrow, CannonBall
    ├── Waves/       WaveSpawner, Wave, SpawnGroup, WaveConfig
    ├── UI/          GameUI (интерфейс и ввод), BuildController (логика строительства)
    └── Visuals/     SpriteFactory, Effect (abstract) → ExpandEffect, TracerEffect; HealthBar, Spinner, SortingOrder
```

Вся графика рисуется кодом (`SpriteFactory` генерирует текстуры круга, квадрата, ромба, кольца) —
поэтому в проекте нет ни одного файла картинки и ничего не нужно настраивать в редакторе.

## Диаграмма классов

```mermaid
classDiagram
    class IDamageable {
        <<interface>>
        +IsAlive
        +TakeDamage(amount)
    }
    class ISlowable {
        <<interface>>
        +ApplySlow(factor, duration)
    }
    class IEnemyRegistry {
        <<interface>>
        +ActiveEnemies
        +GetEnemiesInRadius(center, radius)
    }
    class Enemy {
        <<abstract>>
        #Stats
        +TakeDamage(amount)
        +ApplySlow(factor, duration)
        #Die()
        #BuildVisual()
    }
    Enemy ..|> IDamageable
    Enemy ..|> ISlowable
    Enemy <|-- BasicEnemy
    Enemy <|-- FastEnemy
    Enemy <|-- ArmoredEnemy
    Enemy <|-- BossEnemy

    class Tower {
        <<abstract>>
        #Attack(target)*
        #FindTarget()
        #BuildHead()
        +Upgrade()
    }
    Tower <|-- ArrowTower
    Tower <|-- CannonTower
    Tower <|-- FrostTower
    Tower <|-- SniperTower

    class Projectile {
        <<abstract>>
        #OnHit(point)*
        #BuildVisual()*
        #IsHoming
    }
    Projectile <|-- Arrow
    Projectile <|-- CannonBall

    class Effect {
        <<abstract>>
        #Animate(t)
    }
    Effect <|-- ExpandEffect
    Effect <|-- TracerEffect

    class WaveSpawner
    WaveSpawner ..|> IEnemyRegistry
    PlayerBase ..|> IDamageable

    GameManager --> LevelMap
    GameManager --> Economy
    GameManager --> WaveSpawner
    GameManager --> PlayerBase
    GameManager --> BuildController
    GameManager --> GameUI
    BuildController --> TowerFactory
    WaveSpawner --> EnemyFactory
    Tower --> IEnemyRegistry
    ArrowTower ..> Arrow
    CannonTower ..> CannonBall
```

## Где в коде принципы ООП

| Принцип | Где посмотреть |
|---|---|
| **Абстракция** | `Enemy`, `Tower`, `Projectile`, `Effect` — абстрактные классы: нельзя создать «просто башню», только конкретную. |
| **Наследование** | 4 врага наследуют `Enemy`, 4 башни — `Tower`, 2 снаряда — `Projectile`. Общий код (движение, перезарядка, полёт) написан один раз в базовом классе. |
| **Полиморфизм** | `Tower.Update()` вызывает `Attack(target)`, не зная, какая это башня: лучник выпускает стрелу, пушка — ядро, мороз бьёт по площади, снайпер стреляет мгновенно. `ArmoredEnemy` переопределяет `TakeDamage` (броня), `BossEnemy` — `ApplySlow` и `Update` (сопротивление и регенерация), `SniperTower` — `FindTarget`. |
| **Инкапсуляция** | `Economy.Gold { get; private set; }` — золото меняется только через `TrySpend`/`Earn` с проверками. Поля врагов (`slowTimer`, `path`) приватные. |
| **Интерфейсы** | `IDamageable` (враг и замок), `ISlowable`, `IEnemyRegistry` — башни зависят от интерфейса, а не от `WaveSpawner`. |
| **События** (`event Action`) | `Enemy.Killed`, `Enemy.ReachedBase`, `PlayerBase.Destroyed`, `WaveSpawner.WaveCleared/AllWavesCleared`. `GameManager` подписывается и связывает системы: враг умер → начислить золото. |

### Паттерны

- **Шаблонный метод** — `Tower.Update()`: общий алгоритм, шаги переопределяются наследниками.
- **Фабрика** — `TowerFactory`, `EnemyFactory`: создают объект по типу (`enum`).
- **Одиночка (Singleton)** — `GameManager.Instance`.
- **Конечный автомат** — `GameState` (меню → игра ⇄ пауза → победа/поражение) и `WavePhase` (ожидание → появление → бой).
- **Наблюдатель** — события C#.
- **Обобщённый метод** — `Projectile.Launch<T>()`.

## Игровой цикл (как всё работает)

1. `GameManager.CreateOnStartup()` (атрибут `RuntimeInitializeOnLoadMethod`) создаёт объект `Game` при запуске.
2. `GameManager.Awake()` → камера, интерфейс, `CreateLevel()`: карта, экономика, замок, спавнер волн, контроллер строительства. Состояние — `MainMenu`, время остановлено (`Time.timeScale = 0`).
3. «Играть» → `StartGame()` пересоздаёт уровень и ставит `Playing`.
4. `WaveSpawner` отсчитывает время и запускает волны корутиной. Враги идут по `LevelMap.Waypoints`.
5. Башни каждый кадр ищут цель через `IEnemyRegistry` и атакуют.
6. Враг убит → событие → `GameManager` начисляет золото. Враг дошёл → урон замку.
7. Замок разрушен → `Defeat`. Все 10 волн пройдены → `Victory`. Кнопка «Играть снова» → снова шаг 3.

## Баланс

Все числа собраны в одном месте:
- башни — `Towers/TowerInfo.cs` (`TowerCatalog`);
- враги — статические поля `...Stats` в каждом классе врага;
- волны — `Waves/WaveConfig.cs`;
- стартовое золото, здоровье замка, бонус за волну — `Core/GameManager.cs`.
