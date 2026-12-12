using UnityEngine;

namespace SevenGame.Player
{
    /// <summary>
    /// Cầu nối giữa gameplay và Animator. Tham số trong Animator Controller:
    /// Speed (float 0..1), Grounded (bool), Jump / Interact / Death (trigger).
    /// An toàn khi chưa gắn clip hay controller (sẽ bỏ qua).
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int AirborneHash = Animator.StringToHash("Airborne");
        private static readonly int InteractHash = Animator.StringToHash("Interact");
        private static readonly int DeathHash = Animator.StringToHash("Death");

        [SerializeField] private Animator animator;
        [SerializeField] private float speedDampTime = 0.1f;

        private bool Ready => animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        public void SetSpeed(float normalizedSpeed)
        {
            if (Ready) animator.SetFloat(SpeedHash, normalizedSpeed, speedDampTime, Time.deltaTime);
        }

        public void SetGrounded(bool grounded)
        {
            if (Ready) animator.SetBool(GroundedHash, grounded);
        }

        /// <summary>Pose nhảy bám theo đúng trạng thái "đang trên không" (không dùng trigger để khỏi bị sót).</summary>
        public void SetAirborne(bool airborne)
        {
            if (Ready) animator.SetBool(AirborneHash, airborne);
        }

        public void TriggerJump() { }
        public void TriggerInteract() { if (Ready) animator.SetTrigger(InteractHash); }
        public void TriggerDeath() { if (Ready) animator.SetTrigger(DeathHash); }
    }
}
