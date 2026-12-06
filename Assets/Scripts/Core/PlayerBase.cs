using System;
using UnityEngine;

namespace TowerDefense
{
    /// <summary>
    /// Замок игрока в конце дороги. Когда здоровье падает до нуля — игра проиграна.
    /// О поражении замок сообщает событием Destroyed: он не знает, кто на это событие подписан.
    /// </summary>
    public class PlayerBase : MonoBehaviour, IDamageable
    {
        private static readonly Color StoneColor = new Color(0.62f, 0.62f, 0.66f);
        private static readonly Color HitColor = new Color(1f, 0.45f, 0.4f);

        public event Action Destroyed;

        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;

        private SpriteRenderer body;
        private Vector3 homePosition;
        private float shakeTimer;

        public void Init(float maxHealth)
        {
            MaxHealth = maxHealth;
            Health = maxHealth;
            homePosition = transform.position;
            BuildVisual();
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive) return;

            Health = Mathf.Max(0f, Health - amount);
            shakeTimer = 0.3f;

            if (!IsAlive) Destroyed?.Invoke();
        }

        public float Repair(float amount)
        {
            if (!IsAlive || amount <= 0f) return 0f;
            float before = Health;
            Health = Mathf.Min(MaxHealth, Health + amount);
            return Health - before;
        }

        private void Update()
        {
            // При попадании замок трясётся и краснеет.
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                transform.position = homePosition + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.06f);
                body.color = HitColor;
            }
            else
            {
                transform.position = homePosition;
                body.color = StoneColor;
            }
        }

        private void BuildVisual()
        {
            SpriteFactory.Create("Shadow", transform, Shape.Hexagon, new Color(0f, 0f, 0f, 0.32f), 1.05f, SortingOrder.Base - 2)
                .transform.localPosition = new Vector3(0.06f, -0.08f, 0f);
            SpriteFactory.Create("Wall Outline", transform, Shape.RoundedSquare, new Color(0.25f, 0.25f, 0.29f), 1.02f, SortingOrder.Base - 1);
            body = SpriteFactory.Create("Walls", transform, Shape.RoundedSquare, StoneColor, 0.92f, SortingOrder.Base);

            // Зубцы стены
            for (int i = -1; i <= 1; i++)
            {
                SpriteFactory.Create("Battlement", transform, Shape.Square, new Color(0.5f, 0.5f, 0.55f), 0.22f, SortingOrder.Base + 1)
                    .transform.localPosition = new Vector3(i * 0.3f, 0.38f, 0f);
            }

            // Ворота
            var gate = SpriteFactory.Create("Gate", transform, Shape.RoundedSquare, new Color(0.35f, 0.22f, 0.12f), 1f, SortingOrder.Base + 1);
            gate.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            gate.transform.localScale = new Vector3(0.3f, 0.4f, 1f);
            SpriteFactory.Create("Gate Emblem", gate.transform, Shape.Star, new Color(0.95f, 0.76f, 0.18f), 0.38f, SortingOrder.Base + 2);

            // Флаг
            var pole = SpriteFactory.Create("Pole", transform, Shape.Square, new Color(0.3f, 0.25f, 0.2f), 1f, SortingOrder.Base + 2);
            pole.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            pole.transform.localScale = new Vector3(0.04f, 0.4f, 1f);
            var flag = SpriteFactory.Create("Flag", transform, Shape.Triangle, new Color(0.9f, 0.2f, 0.2f), 1f, SortingOrder.Base + 2);
            flag.transform.localPosition = new Vector3(0.12f, 0.77f, 0f);
            flag.transform.localScale = new Vector3(0.22f, 0.14f, 1f);
            flag.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        }
    }
}
