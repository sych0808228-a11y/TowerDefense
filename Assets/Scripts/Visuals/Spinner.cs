using UnityEngine;

namespace TowerDefense
{
    /// <summary>Просто вращает объект (портал врагов, кристалл морозной башни).</summary>
    public class Spinner : MonoBehaviour
    {
        public float DegreesPerSecond { get; set; } = 90f;

        private void Update()
        {
            transform.Rotate(0f, 0f, DegreesPerSecond * Time.deltaTime);
        }
    }
}
