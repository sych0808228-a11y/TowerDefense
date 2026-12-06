using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Абстрактный враг: идёт по дороге, получает урон, умирает или доходит до замка.
    /// Конкретные враги (наследники) обязаны задать свои характеристики (абстрактное свойство Stats)
    /// и могут переопределить поведение (виртуальные TakeDamage, ApplySlow, BuildVisual, Update).
    /// </summary>
    public abstract class Enemy : MonoBehaviour, IDamageable, ISlowable
    {
        public const float SpawnDuration = 0.55f;
        private static readonly Color FrozenTint = new Color(0.55f, 0.85f, 1f);

        /// <summary>Враг убит. На событие подписан WaveSpawner.</summary>
        public event Action<Enemy> Killed;

        /// <summary>Враг дошёл до замка.</summary>
        public event Action<Enemy> ReachedBase;

        protected abstract EnemyStats Stats { get; }

        public string DisplayName => Stats.Name;
        public float MaxHealth { get; private set; }
        public float Health { get; protected set; }
        public int Reward => Stats.Reward;
        public int DamageToBase => Stats.DamageToBase;
        public bool IsAlive => Health > 0f && !reachedEnd;
        public bool IsSlowed => slowTimer > 0f;
        public bool IsSpawning => spawnTimer > 0f;

        /// <summary>Сколько клеток враг уже прошёл. Башни стреляют по тому, кто ближе к замку.</summary>
        public float DistanceTravelled { get; private set; }

        protected SpriteRenderer Body { get; private set; }

        private IReadOnlyList<Vector3> path;
        private int nextWaypoint = 1;
        private bool reachedEnd;
        private float slowFactor = 1f;
        private float slowTimer;
        private float hitFlashTimer;
        private HealthBar healthBar;
        private float spawnTimer;

        public void Init(IReadOnlyList<Vector3> path, float healthMultiplier)
        {
            this.path = path;
            transform.position = path[0];
            MaxHealth = Stats.MaxHealth * healthMultiplier;
            Health = MaxHealth;

            BuildVisual();
            healthBar = new HealthBar(transform, Stats.Size * 0.5f + 0.15f, Mathf.Max(0.6f, Stats.Size));
            spawnTimer = SpawnDuration;
            transform.localScale = Vector3.one * 0.05f;
            ExpandEffect.Spawn(transform.position, Shape.Ring, new Color(0.72f, 0.35f, 1f, 0.9f), 0.15f, Stats.Size * 1.8f, SpawnDuration);
        }

        protected virtual void Update()
        {
            if (!IsAlive) return;

            if (spawnTimer > 0f)
            {
                spawnTimer = Mathf.Max(0f, spawnTimer - Time.deltaTime);
                float progress = 1f - spawnTimer / SpawnDuration;
                transform.localScale = Vector3.one * CalculateSpawnScale(progress);
                if (spawnTimer <= 0f) transform.localScale = Vector3.one;
                return;
            }

            UpdateSlow();
            Move();
            UpdateColor();
            healthBar.SetValue(Health / MaxHealth);
        }

        public static float CalculateSpawnScale(float progress)
        {
            progress = Mathf.Clamp01(progress);
            float smooth = progress * progress * (3f - 2f * progress);
            return Mathf.Max(0.05f, smooth + Mathf.Sin(progress * Mathf.PI) * 0.16f);
        }

        private void Move()
        {
            float step = Stats.Speed * slowFactor * Time.deltaTime;

            // Цикл нужен, чтобы при большом шаге (скорость x2) враг не «проскакивал» поворот.
            while (step > 0f && nextWaypoint < path.Count)
            {
                Vector3 target = path[nextWaypoint];
                float distance = Vector3.Distance(transform.position, target);
                if (step < distance)
                {
                    transform.position = Vector3.MoveTowards(transform.position, target, step);
                    DistanceTravelled += step;
                    return;
                }

                transform.position = target;
                DistanceTravelled += distance;
                step -= distance;
                nextWaypoint++;
            }

            if (nextWaypoint >= path.Count) ReachBase();
        }

        private void UpdateSlow()
        {
            if (slowTimer <= 0f) return;

            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f) slowFactor = 1f;
        }

        private void UpdateColor()
        {
            Color color = Stats.Color;
            if (IsSlowed) color = Color.Lerp(color, FrozenTint, 0.6f);
            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= Time.deltaTime;
                color = Color.Lerp(color, Color.white, 0.7f);
            }
            Body.color = color;
        }

        public virtual void TakeDamage(float amount)
        {
            if (!IsAlive) return;

            Health -= amount;
            hitFlashTimer = 0.08f;
            if (Health <= 0f) Die();
        }

        public virtual void ApplySlow(float factor, float duration)
        {
            slowFactor = Mathf.Min(slowFactor, factor);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        protected virtual void Die()
        {
            Health = 0f;
            Effect.SpawnBurst(transform.position, Stats.Color, Stats.Size);
            Killed?.Invoke(this);
            Destroy(gameObject);
        }

        private void ReachBase()
        {
            reachedEnd = true;
            ReachedBase?.Invoke(this);
            Destroy(gameObject);
        }

        /// <summary>Внешний вид по умолчанию: тень, лапы, контур, тело, лицо и блик. Наследники добавляют детали.</summary>
        protected virtual void BuildVisual()
        {
            float size = Stats.Size;

            SpriteFactory.Create("Shadow", transform, Shape.Circle, new Color(0f, 0f, 0f, 0.3f), size * 1.12f, SortingOrder.Enemy - 3)
                .transform.localPosition = new Vector3(0.06f, -0.09f, 0f);

            Color outline = SpriteFactory.Darken(Stats.Color, 0.42f);
            for (int side = -1; side <= 1; side += 2)
            {
                var foot = SpriteFactory.Create("Foot", transform, Shape.RoundedSquare, outline, size * 0.3f, SortingOrder.Enemy - 1);
                foot.transform.localPosition = new Vector3(side * size * 0.23f, -size * 0.38f, 0f);
                foot.transform.localScale = new Vector3(size * 0.34f, size * 0.2f, 1f);
            }

            SpriteFactory.Create("Outline", transform, Shape.Circle, outline, size * 1.12f, SortingOrder.Enemy - 1);
            Body = SpriteFactory.Create("Body", transform, Shape.Circle, Stats.Color, size, SortingOrder.Enemy);

            var highlight = SpriteFactory.Create("Highlight", transform, Shape.Circle, new Color(1f, 1f, 1f, 0.28f), size * 0.26f, SortingOrder.Enemy + 1);
            highlight.transform.localPosition = new Vector3(-size * 0.22f, size * 0.24f, 0f);

            for (int side = -1; side <= 1; side += 2)
            {
                var eye = SpriteFactory.Create("Eye", transform, Shape.Circle, new Color(1f, 0.96f, 0.82f), size * 0.25f, SortingOrder.Enemy + 2);
                eye.transform.localPosition = new Vector3(side * size * 0.18f, size * 0.12f, 0f);
                var pupil = SpriteFactory.Create("Pupil", eye.transform, Shape.Circle, new Color(0.08f, 0.06f, 0.08f), 0.48f, SortingOrder.Enemy + 3);
                pupil.transform.localPosition = new Vector3(0.08f, -0.04f, 0f);
            }

            var mouth = SpriteFactory.Create("Mouth", transform, Shape.RoundedSquare, outline, 1f, SortingOrder.Enemy + 2);
            mouth.transform.localPosition = new Vector3(0f, -size * 0.18f, 0f);
            mouth.transform.localScale = new Vector3(size * 0.28f, size * 0.055f, 1f);
        }
    }
}
