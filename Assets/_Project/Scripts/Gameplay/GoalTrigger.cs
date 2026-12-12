using SevenGame.Player;
using UnityEngine;

namespace SevenGame.Gameplay
{
    /// <summary>
    /// Đích: cổng dịch chuyển ở cuối ống thông gió phòng 2.
    /// Chạm vào thì nhân vật bị hút xoáy vào cổng, sau đó mới hiện bảng thắng.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class GoalTrigger : MonoBehaviour
    {
        [SerializeField] private PortalVortex portal;
        [Tooltip("Thời gian nhân vật bị hút vào cổng.")]
        [SerializeField] private float warpDuration = 1.4f;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.IsDead || GameManager.Instance == null || GameManager.Instance.IsFinished) return;

            if (portal != null)
            {
                player.WarpInto(portal.Center, warpDuration);
                GameManager.Instance.OnGoalReached(warpDuration + 0.3f);
            }
            else GameManager.Instance.OnGoalReached();
        }
    }
}
