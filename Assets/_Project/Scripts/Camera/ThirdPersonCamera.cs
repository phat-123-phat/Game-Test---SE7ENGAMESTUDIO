using SevenGame.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SevenGame.CameraSystem
{
    /// <summary>
    /// Camera góc nhìn thứ 3 luôn follow nhân vật.
    /// Giữ chuột trái + kéo để xoay (bỏ qua khi bấm lên UI). Có chống xuyên tường.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Khoảng cách")]
        [SerializeField] private float distance = 6f;
        [SerializeField] private float minDistance = 2.5f;
        [SerializeField] private float maxDistance = 10f;
        [SerializeField] private float zoomSpeed = 0.01f;

        [Header("Xoay")]
        [SerializeField] private float sensitivity = 0.2f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float yaw = 180f;
        [SerializeField] private float pitch = 20f;

        [Header("Mượt / va chạm")]
        [SerializeField] private float followSmoothTime = 0.05f;
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private Vector3 smoothedPivot;
        private Vector3 pivotVelocity;
        private bool dragging;
        private PlayerController targetPlayer;
        private bool pivotLocked;
        private Vector3 lockedPivot;

        public Transform Target { get => target; set => target = value; }

        private void Start()
        {
            if (target != null) smoothedPivot = target.position + targetOffset;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            HandleRotation();
            distance = Mathf.Clamp(distance - PlayerInputReader.Scroll * zoomSpeed, minDistance, maxDistance);

            // Khi chết / bị hút vào cổng thì khoá điểm nhìn (không bám theo nhân vật chìm dung nham hay lọt qua cổng).
            if (targetPlayer == null) targetPlayer = target.GetComponent<PlayerController>();
            bool dead = targetPlayer != null && (targetPlayer.IsDead || targetPlayer.IsWarping);
            if (dead && !pivotLocked) { lockedPivot = target.position + targetOffset; pivotLocked = true; }
            Vector3 pivot = pivotLocked ? lockedPivot : target.position + targetOffset;
            smoothedPivot = Vector3.SmoothDamp(smoothedPivot, pivot, ref pivotVelocity, followSmoothTime);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 dir = rotation * Vector3.back;

            float finalDistance = distance;
            if (Physics.SphereCast(smoothedPivot, collisionRadius, dir, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(target))
            {
                finalDistance = Mathf.Max(0.3f, hit.distance);
            }

            transform.SetPositionAndRotation(smoothedPivot + dir * finalDistance, rotation);
        }

        private void HandleRotation()
        {
            // Chỉ bắt đầu kéo nếu lúc bấm chuột không nằm trên UI (để click icon tương tác không xoay camera).
            if (PlayerInputReader.LookPressedThisFrame)
                dragging = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
            if (!PlayerInputReader.LookHeld) dragging = false;
            if (!dragging) return;

            Vector2 delta = PlayerInputReader.LookDelta;
            yaw += delta.x * sensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, minPitch, maxPitch);
        }
    }
}
