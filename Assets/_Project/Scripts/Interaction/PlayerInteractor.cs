using SevenGame.Player;
using UnityEngine;

namespace SevenGame.Interaction
{
    /// <summary>
    /// Gắn trên nhân vật: mỗi frame tìm vật thể tương tác gần nhất trong tầm.
    /// UI đọc <see cref="Current"/> để hiện icon.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Chiều cao lấy làm tâm nhân vật khi đo khoảng cách.")]
        [SerializeField] private float centerHeight = 1f;

        private PlayerController player;

        public Interactable Current { get; private set; }
        public PlayerController Player => player;

        private void Awake() => player = GetComponent<PlayerController>();

        private void Update()
        {
            Current = player.CanAct ? FindNearest() : null;
        }

        private Interactable FindNearest()
        {
            Vector3 center = transform.position + Vector3.up * centerHeight;
            Interactable best = null;
            float bestSqr = float.MaxValue;

            foreach (var it in Interactable.All)
            {
                if (!it.CanInteract) continue;
                // Đo khoảng cách ngang + giới hạn độ cao: phải đứng sát và cùng tầng mới bấm được.
                Vector3 diff = it.InteractPoint - center;
                if (Mathf.Abs(diff.y) > it.MaxHeightDifference) continue;
                diff.y = 0f;
                float sqr = diff.sqrMagnitude;
                if (sqr <= it.InteractRange * it.InteractRange && sqr < bestSqr)
                {
                    best = it;
                    bestSqr = sqr;
                }
            }
            return best;
        }

        /// <summary>Gọi khi người chơi click icon.</summary>
        public void InteractWithCurrent()
        {
            if (Current != null) player.Interact(Current);
        }
    }
}
