using UnityEngine;

namespace TowerDefense
{
    /// <summary>Стрела: самонаводится и бьёт одну цель.</summary>
    public class Arrow : Projectile
    {
        protected override void BuildVisual()
        {
            var shaft = SpriteFactory.Create("Shaft", transform, Shape.Square, new Color(0.45f, 0.3f, 0.15f), 1f, SortingOrder.Projectile);
            shaft.transform.localScale = new Vector3(0.35f, 0.05f, 1f);

            SpriteFactory.Create("Tip", transform, Shape.Diamond, new Color(0.8f, 0.8f, 0.85f), 0.14f, SortingOrder.Projectile + 1)
                .transform.localPosition = new Vector3(0.18f, 0f, 0f);
        }

        protected override void OnHit(Vector3 point)
        {
            // Если цель умерла, пока стрела летела, стрела просто исчезает
            if (Target != null && Target.IsAlive) Target.TakeDamage(Damage);
        }
    }
}
