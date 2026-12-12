using System.Collections;
using SevenGame.Gameplay;
using SevenGame.Interaction;
using UnityEngine;

namespace SevenGame.Player
{
    /// <summary>
    /// Di chuyển nhân vật bằng CharacterController: WASD theo hướng camera, Space để nhảy,
    /// tương tác với vật thể, chết khi chạm bẫy / rơi vực.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Di chuyển")]
        // Tỉ lệ kiểu Roblox: WalkSpeed 16 stud/s với nhân vật ~5 stud ≈ 3.2 lần chiều cao mỗi giây.
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float rotationSpeed = 720f;
        
        [Header("Nhảy")]
        // Roblox: JumpHeight 7.2 stud ≈ 1.4 lần chiều cao nhân vật (2.1 * 1.35).
        [SerializeField] private float jumpHeight = 2.3f;
        // Trọng lực mạnh cho cú nhảy "chắc tay" như Roblox (thời gian bay ngắn).
        [SerializeField] private float gravity = -28f;
        [Tooltip("Cho phép nhảy trễ một chút sau khi rời mép (coyote time).")]
        [SerializeField] private float coyoteTime = 0.12f;
        [Tooltip("Nhớ lệnh nhảy bấm sớm trước khi chạm đất.")]
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Tương tác")]
        [Tooltip("Thời gian khoá điều khiển khi chạy anim Interact.")]
        [SerializeField] private float interactDuration = 0.8f;
        [Tooltip("Thời điểm (giây) trong anim Interact mà vật thể thực sự được kích hoạt.")]
        [SerializeField] private float interactHitTime = 0.35f;

        [Header("Tham chiếu")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private PlayerAnimator playerAnimator;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float lastGroundedTime = -10f;
        private float lastJumpPressedTime = -10f;
        private bool isInteracting;
        private bool jumpedInAir;
        private float airTime;

        [Header("Pose trên không")]
        [Tooltip("Rơi khỏi mép lâu hơn mức này mới chuyển sang pose nhảy (bỏ qua bậc thang).")]
        [SerializeField] private float fallPoseDelay = 0.15f;
        [Tooltip("Khoảng dò mặt đất thêm dưới chân (m).")]
        [SerializeField] private float groundProbe = 0.12f;

        public bool IsDead { get; private set; }
        public bool IsGrounded => controller.isGrounded;
        public bool CanAct => !IsDead && !isInteracting && !(GameManager.Instance != null && GameManager.Instance.IsFinished);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            if (playerAnimator == null) playerAnimator = GetComponentInChildren<PlayerAnimator>();
        }

        private void Update()
        {
            if (IsDead || isWarping) return;

            UpdateGroundState();
            UpdateHorizontal();
            UpdateVertical();

            Vector3 motion = horizontalVelocity + Vector3.up * verticalVelocity;
            controller.Move(motion * Time.deltaTime);

            bool grounded = CheckGrounded();
            if (grounded && verticalVelocity <= 0f) jumpedInAir = false;
            airTime = grounded ? 0f : airTime + Time.deltaTime;
            // Pose nhảy: ngay khi bật nhảy, hoặc rơi thật sự (ở trên không lâu hơn ngưỡng, bỏ qua bậc thang/mép nhỏ).
            bool airborne = !grounded && (jumpedInAir || airTime > fallPoseDelay);

            if (playerAnimator != null)
            {
                playerAnimator.SetSpeed(new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude / moveSpeed);
                playerAnimator.SetGrounded(grounded);
                playerAnimator.SetAirborne(airborne);
            }
        }

        // isGrounded của CharacterController hay chập chờn (mép, dốc, đáp đất): dò thêm một SphereCast ngắn.
        private bool CheckGrounded()
        {
            if (controller.isGrounded) return true;
            if (verticalVelocity > 0.1f) return false; // đang bay lên
            float r = controller.radius * 0.9f;
            Vector3 origin = transform.position + controller.center + Vector3.down * (controller.height * 0.5f - controller.radius);
            return Physics.SphereCast(origin + Vector3.up * 0.05f, r, Vector3.down, out _, 0.05f + controller.skinWidth + groundProbe,
                ~0, QueryTriggerInteraction.Ignore);
        }

        private void UpdateGroundState()
        {
            if (controller.isGrounded)
            {
                lastGroundedTime = Time.time;
                if (verticalVelocity < 0f) verticalVelocity = -2f; // giữ dính mặt đất
            }
        }

        private void UpdateHorizontal()
        {
            Vector2 input = CanAct ? PlayerInputReader.Move : Vector2.zero;

            // Hướng đi tính theo camera, bỏ thành phần dọc.
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            forward.y = 0f; right.y = 0f;
            forward.Normalize(); right.Normalize();

            Vector3 desired = (forward * input.y + right * input.x) * moveSpeed;
            // Tốc độ cố định: ấn là chạy đúng moveSpeed ngay, nhả là dừng ngay.
            horizontalVelocity = desired;

            if (desired.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(desired);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, rotationSpeed * Time.deltaTime);
            }
        }

        private void UpdateVertical()
        {
            if (CanAct && PlayerInputReader.JumpPressed) lastJumpPressedTime = Time.time;

            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            bool wantsJump = Time.time - lastJumpPressedTime <= jumpBufferTime;

            if (CanAct && canJump && wantsJump)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                lastJumpPressedTime = -10f;
                lastGroundedTime = -10f;
                jumpedInAir = true;
                if (playerAnimator != null) playerAnimator.TriggerJump();
            }

            verticalVelocity += gravity * Time.deltaTime;
        }

        /// <summary>Gọi từ UI icon: quay mặt về vật thể, chạy anim Interact rồi kích hoạt nó.</summary>
        public void Interact(Interactable target)
        {
            if (!CanAct || target == null || !target.CanInteract) return;
            if (!CheckGrounded()) return; // chỉ ấn khi đứng trên mặt đất
            StartCoroutine(InteractRoutine(target));
        }

        private IEnumerator InteractRoutine(Interactable target)
        {
            isInteracting = true;
            horizontalVelocity = Vector3.zero;

            Vector3 look = target.InteractPoint - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(look);

            if (playerAnimator != null) playerAnimator.TriggerInteract();

            yield return new WaitForSeconds(interactHitTime);
            if (!IsDead) target.Interact(this);
            yield return new WaitForSeconds(Mathf.Max(0f, interactDuration - interactHitTime));

            isInteracting = false;
        }

        public void Die() => Die(0f);

        /// <param name="extraPanelDelay">Hoãn thêm bảng thua (vd để xem hết cảnh chìm dung nham).</param>
        private void Die(float extraPanelDelay)
        {
            if (IsDead || isWarping) return; // đã vào cổng thì không chết nữa
            IsDead = true;
            StopAllCoroutines();
            isInteracting = false;
            horizontalVelocity = Vector3.zero;
            if (playerAnimator != null)
            {
                playerAnimator.SetAirborne(false); // để pose nhảy không giành lại state Death
                playerAnimator.TriggerDeath();
            }
            if (GameManager.Instance != null) GameManager.Instance.OnPlayerDied(extraPanelDelay);
        }

        private bool isWarping;
        public bool IsWarping => isWarping;

        /// <summary>Bị hút xoáy vào cổng dịch chuyển: bay vào tâm, xoay tròn và thu nhỏ dần.</summary>
        public void WarpInto(Vector3 center, float duration)
        {
            if (IsDead || isWarping) return;
            isWarping = true;
            StopAllCoroutines();
            isInteracting = false;
            StartCoroutine(WarpRoutine(center, duration));
        }

        private IEnumerator WarpRoutine(Vector3 center, float duration)
        {
            controller.enabled = false;
            if (playerAnimator != null) { playerAnimator.SetSpeed(0f); playerAnimator.SetAirborne(true); }

            Vector3 startScale = transform.localScale;
            Quaternion startRot = transform.rotation;
            // Gốc transform là chân; "tâm người" cao controller.center.y so với chân.
            float bodyHeight = controller.center.y;
            Vector3 startBody = transform.position + Vector3.up * bodyHeight * startScale.y;
            Vector3 offset = startBody - center;

            // Trục xoáy = hướng nhìn của cổng (từ tâm cổng ra phía nhân vật, nằm ngang).
            Vector3 axis = new Vector3(offset.x, 0f, offset.z);
            axis = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.right;
            Vector3 along = Vector3.Project(offset, axis);   // phần dọc trục: tiến thẳng vào cổng
            Vector3 radial = offset - along;                  // phần lệch tâm: xoáy tròn quanh trục

            float angle = 0f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float pull = 1f - (1f - k) * (1f - k);       // hút nhanh lúc đầu, chậm dần khi gần tâm
                float inward = 1f - Mathf.Clamp01(k * 1.25f);  // bán kính xoáy co về 0 sớm hơn một chút
                angle += Mathf.Lerp(180f, 1080f, k) * Time.deltaTime; // xoáy nhanh dần

                Quaternion swirl = Quaternion.AngleAxis(angle, axis);
                Vector3 body = center + along * (1f - pull) + swirl * radial * inward;
                // Bị lôi theo vòng xoáy: lộn vòng quanh trục cổng.
                transform.rotation = swirl * startRot;

                float s = Mathf.Lerp(1f, 0.02f, k * k);
                transform.localScale = startScale * s;
                // Đặt chân sao cho tâm người nằm đúng điểm "body" (thu nhỏ quanh tâm người, không quanh chân).
                transform.position = body - transform.up * bodyHeight * startScale.y * s;
                yield return null;
            }
            transform.position = center;
            transform.localScale = Vector3.zero;
        }

        [Header("Chết trong dung nham")]
        [Tooltip("Thời gian trượt chân về đúng mặt dung nham.")]
        [SerializeField] private float lavaSettleTime = 0.25f;
        [Tooltip("Chờ anim Death chạy xong trên mặt dung nham rồi mới chìm.")]
        [SerializeField] private float lavaSinkDelay = 1.9f;
        [SerializeField] private float lavaSinkDuration = 3f;
        [Tooltip("Chìm sâu bao nhiêu mét dưới mặt dung nham (> chiều cao nhân vật để chìm hẳn).")]
        [SerializeField] private float lavaSinkDepth = 2.6f;

        /// <summary>Chết trong dung nham: đứng trên mặt dung nham chạy anim Death, sau đó chìm dần.</summary>
        public void DieInLava(float surfaceY)
        {
            if (IsDead || isWarping) return;
            // Bảng thua hiện khi đã chìm được khoảng nửa người.
            Die(lavaSettleTime + lavaSinkDelay + lavaSinkDuration * 0.7f - 1.5f);
            StartCoroutine(SinkInLavaRoutine(surfaceY));
        }

        private IEnumerator SinkInLavaRoutine(float surfaceY)
        {
            // Tắt CharacterController để tự điều khiển vị trí, không bị va chạm chặn lại.
            controller.enabled = false;

            Vector3 start = transform.position;
            Vector3 onSurface = new Vector3(start.x, surfaceY, start.z); // gốc transform = chân nhân vật
            for (float t = 0f; t < lavaSettleTime; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, onSurface, t / lavaSettleTime);
                yield return null;
            }
            transform.position = onSurface;

            yield return new WaitForSeconds(lavaSinkDelay);

            Vector3 sunk = onSurface + Vector3.down * lavaSinkDepth;
            for (float t = 0f; t < lavaSinkDuration; t += Time.deltaTime)
            {
                // Chậm lúc đầu rồi nhanh dần, như bị dung nham nuốt.
                float k = t / lavaSinkDuration;
                transform.position = Vector3.Lerp(onSurface, sunk, k * k);
                yield return null;
            }
            transform.position = sunk;
        }
    }
}
