using UnityEngine;

namespace Relay
{
    // Стратегия выбора цели. У разных орудий могут совпадать правила выбора,
    // даже если сами выстрелы устроены совершенно по-разному.
    internal interface ITargetPriority
    {
        bool Prefer(Contact candidate, Contact current);
    }

    internal sealed class FurthestAlong : ITargetPriority
    {
        public bool Prefer(Contact candidate, Contact current) => candidate.distance > current.distance;
    }

    internal sealed class Strongest : ITargetPriority
    {
        public bool Prefer(Contact candidate, Contact current) => candidate.hp > current.hp;
    }

    internal sealed class AirFirst : ITargetPriority
    {
        public bool Prefer(Contact candidate, Contact current)
        {
            if (candidate.airborne != current.airborne) return candidate.airborne;
            return candidate.distance > current.distance;
        }
    }

    // partial позволяет разделить один класс Operation на несколько файлов.
    // Вложенные классы оружия используют закрытый метод Hit, не открывая его интерфейсу игры.
    public sealed partial class Operation
    {
        // Один объект на тип оружия. Таймеры, направление и статистика принадлежат
        // конкретной установке Battery, поэтому две одинаковые башни стреляют независимо.
        abstract class Weapon
        {
            readonly ITargetPriority priority;
            readonly float reloadSeconds;
            protected Weapon(float reloadSeconds, ITargetPriority priority = null)
            {
                this.reloadSeconds = reloadSeconds;
                this.priority = priority ?? new FurthestAlong();
            }

            public virtual bool Accepts(Contact enemy) => true;
            public virtual bool Incendiary => false;
            public virtual float ArmorMultiplier(Battery gun, Contact enemy) => 1f;

            public Contact SelectTarget(Operation battle, int site)
            {
                Contact best = null;
                foreach (var enemy in battle.units)
                {
                    if (!battle.CanAim(site, enemy)) continue;
                    // Ручная метка важнее автоматического выбора, пока цель доступна.
                    if (enemy == battle.Priority) return enemy;
                    if (best == null || priority.Prefer(enemy, best)) best = enemy;
                }
                return best;
            }

            // Шаблонный метод. Наведение, бонусы и перезарядка общие для всех.
            // Конкретный подкласс определяет, что произойдёт при выстреле.
            public void Shoot(Operation battle, Battery gun, Contact target)
            {
                gun.aim = (target.pos - battle.ports[gun.site]).normalized;
                gun.recoil = 1;
                gun.shots++;
                float power = 1 + .64f * (gun.tier - 1);
                if (battle.HasCard(5) && gun.shots % 4 == 0) power *= 2;
                if (battle.profile?.Has(1) == true) power *= 1.08f;
                if (target.kind == 3 && battle.profile?.Has(4) == true) power *= 1.1f;
                Attack(battle, gun, target, power);
                gun.delay = reloadSeconds;
            }

            protected abstract void Attack(Operation battle, Battery gun, Contact target, float power);

            protected static void Trace(Operation battle, Battery gun, Contact target)
            {
                var muzzle = battle.ports[gun.site] + Vector3.up * 1.35f;
                var end = target.pos + Vector3.up * (target.airborne ? 1.38f : .45f);
                battle.Shot?.Invoke(muzzle, end, gun.type);
            }
        }

        // Для прямого попадания урон вычисляется сразу, без ожидания полёта снаряда.
        abstract class DirectWeapon : Weapon
        {
            readonly float flash;
            protected DirectWeapon(float delay, float flash, ITargetPriority priority = null)
                : base(delay, priority) { this.flash = flash; }
            protected abstract float Damage(Contact target);
            protected override void Attack(Operation battle, Battery gun, Contact target, float power)
            {
                Trace(battle, gun, target);
                float bonus = target.slow > 0 ? 1.35f : 1f;
                battle.Hit(gun, target, Damage(target) * bonus * power);
                target.flash = flash;
            }
        }

        sealed class Vulcan : DirectWeapon
        {
            public Vulcan() : base(.19f, .08f) { }
            protected override float Damage(Contact target) => 9;
            public override float ArmorMultiplier(Battery gun, Contact enemy) =>
                gun.spec == 2 && (enemy.kind == 2 || enemy.kind == 3) ? 1.5f : 1f;
        }

        sealed class Railgun : DirectWeapon
        {
            public Railgun() : base(1.52f, .08f, new Strongest()) { }
            protected override float Damage(Contact target) => 86;
        }

        sealed class AntiAir : DirectWeapon
        {
            public AntiAir() : base(.23f, .05f, new AirFirst()) { }
            protected override float Damage(Contact target) => target.airborne ? 42 : 7;
        }

        sealed class Laser : DirectWeapon
        {
            public Laser() : base(.115f, .05f) { }
            protected override float Damage(Contact target) => 7.5f;
        }

        sealed class Flamethrower : Weapon
        {
            public Flamethrower() : base(.32f) { }
            public override bool Accepts(Contact enemy) => !enemy.airborne;
            public override bool Incendiary => true;
            protected override void Attack(Operation battle, Battery gun, Contact target, float power)
            {
                Trace(battle, gun, target);
                foreach (var enemy in battle.units)
                {
                    var direction = enemy.pos - battle.ports[gun.site];
                    // Скалярное произведение близко к единице, когда цель прямо перед стволом.
                    if (!Accepts(enemy) || direction.magnitude > gun.Range ||
                        Vector3.Dot(direction.normalized, gun.aim) <= .77f) continue;
                    battle.Hit(gun, enemy, 11 * power);
                    enemy.flash = .07f;
                }
            }
        }

        abstract class Launcher : Weapon
        {
            readonly bool missile;
            protected Launcher(float delay, bool missile) : base(delay) { this.missile = missile; }
            protected override void Attack(Operation battle, Battery gun, Contact target, float power)
            {
                // Урон будет нанесён позже в AdvanceShells. Владелец нужен для статистики.
                var origin = battle.ports[gun.site];
                var start = origin + Vector3.up * 1.7f;
                battle.shells.Add(new Shell {
                    owner = gun, missile = missile, start = start, position = start,
                    target = target, power = power, duration = .24f + .05f * (target.pos - origin).magnitude
                });
            }
        }

        sealed class PulseLauncher : Launcher { public PulseLauncher() : base(1.12f, false) { } }
        sealed class RocketLauncher : Launcher { public RocketLauncher() : base(1.57f, true) { } }

        // Порядок совпадает с Names и кодами в старых сохранениях.
        // Ремстанция работает пассивно и поэтому не имеет оружия.
        static readonly Weapon[] weapons = {
            new Vulcan(), new PulseLauncher(), new Railgun(), new Flamethrower(),
            new RocketLauncher(), new AntiAir(), new Laser(), null
        };
    }
}
