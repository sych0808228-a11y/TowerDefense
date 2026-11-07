using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Абстрактный снаряд: летит к цели и при попадании вызывает OnHit.
    /// Что именно происходит при попадании и как снаряд выглядит, решают наследники.
    /// </summary>
    public abstract class Projectile : MonoBehaviour
    {
        protected Enemy Target { get; private set; }
        protected float Damage { get; private set; }
        protected IEnemyRegistry Enemies { get; private set; }

        private Vector3 destination;
        private float speed;

        /// <summary>Самонаводящийся снаряд следует за целью; если false — летит в точку, где цель была при выстреле.</summary>
        protected virtual bool IsHoming => true;

        /// <summary>Создаёт снаряд типа T и запускает его. Пример обобщённого (generic) метода.</summary>
        public static T Launch<T>(Vector3 from, Enemy target, float damage, float speed, IEnemyRegistry enemies) where T : Projectile
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(GameManager.Instance.LevelRoot, false);
            go.transform.position = from;

            T projectile = go.AddComponent<T>();
            ((Projectile)projectile).Setup(target, damage, speed, enemies);
            return projectile;
        }

        private void Setup(Enemy target, float damage, float speed, IEnemyRegistry enemies)
        {
            Target = target;
            Damage = damage;
            this.speed = speed;
            Enemies = enemies;
            destination = target.transform.position;
            BuildVisual();
        }

        private void Update()
        {
            // Unity-объект после Destroy сравнивается с null как true — так мы узнаём, что цель уже погибла.
            if (IsHoming && Target != null && Target.IsAlive) destination = Target.transform.position;

            Vector3 toDestination = destination - transform.position;
            float step = speed * Time.deltaTime;

            if (toDestination.magnitude <= step)
            {
                transform.position = destination;
                OnHit(destination);
                Destroy(gameObject);
                return;
            }

            transform.position += toDestination.normalized * step;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toDestination.y, toDestination.x) * Mathf.Rad2Deg);
        }

        protected abstract void BuildVisual();

        protected abstract void OnHit(Vector3 point);
    }
}
