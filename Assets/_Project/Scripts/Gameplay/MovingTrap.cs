using UnityEngine;

namespace SevenGame.Gameplay
{
    /// <summary>
    /// Bẫy di chuyển qua lại giữa vị trí gốc và vị trí gốc + offset.
    /// </summary>
    public class MovingTrap : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = new Vector3(3f, 0f, 0f);
        [SerializeField] private float period = 2.5f;
        [SerializeField] private Vector3 spinSpeed = new Vector3(0f, 360f, 0f);

        private Vector3 start;

        private void Start() => start = transform.position;

        private void Update()
        {
            float k = (Mathf.Sin(Time.time * Mathf.PI * 2f / period) + 1f) * 0.5f;
            transform.position = start + offset * k;
            transform.Rotate(spinSpeed * Time.deltaTime, Space.Self);
        }
    }
}
