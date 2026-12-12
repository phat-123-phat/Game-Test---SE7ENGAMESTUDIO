using SevenGame.Player;
using UnityEngine;

namespace SevenGame.Gameplay
{
    /// <summary>
    /// Vùng gây chết: dùng cho bẫy và đáy vực. Collider phải là Trigger.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class KillZone : MonoBehaviour
    {
        [Tooltip("Vùng dung nham: nhân vật nổi trên mặt, chạy anim chết rồi chìm dần.")]
        [SerializeField] private bool isLava;
        [Tooltip("Mặt dung nham (lấy độ cao Y). Để trống thì dùng đỉnh collider.")]
        [SerializeField] private Transform lavaSurface;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            if (isLava)
            {
                float surfaceY = lavaSurface != null ? lavaSurface.position.y : GetComponent<Collider>().bounds.max.y;
                player.DieInLava(surfaceY);
            }
            else player.Die();
        }
    }
}
