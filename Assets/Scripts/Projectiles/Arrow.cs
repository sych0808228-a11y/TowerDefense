using UnityEngine;

namespace TowerDefense
{
    /// <summary>Стрела: самонаводится и бьёт одну цель.</summary>
    public class Arrow : Projectile
    {
        protected override void BuildVisual()
        {
            var fletching = SpriteFactory.Create("Fletching", transform, Shape.Triangle, new Color(0.75f, 0.16f, 0.12f), 0.14f, SortingOrder.Projectile);
            fletching.transform.localPosition = new Vector3(-0.18f, 0f, 0f);
            fletching.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var shaft = SpriteFactory.Create("Shaft", transform, Shape.Square, new Color(0.45f, 0.3f, 0.15f), 1f, SortingOrder.Projectile);
            shaft.transform.localScale = new Vector3(0.35f, 0.05f, 1f);

            var tip = SpriteFactory.Create("Tip", transform, Shape.Triangle, new Color(0.86f, 0.88f, 0.93f), 0.16f, SortingOrder.Projectile + 1);
            tip.transform.localPosition = new Vector3(0.2f, 0f, 0f);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        }

        protected override void OnHit(Vector3 point)
        {
            // Если цель умерла, пока стрела летела, стрела просто исчезает
            if (Target != null && Target.IsAlive) Target.TakeDamage(Damage);
        }
    }
}
