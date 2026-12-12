using System.Collections.Generic;
using SevenGame.Player;
using UnityEngine;

namespace SevenGame.Interaction
{
    /// <summary>
    /// Lớp cơ sở cho mọi vật thể tương tác được (cửa, nút bấm...).
    /// Tự đăng ký vào danh sách tĩnh để PlayerInteractor tìm nhanh, không cần FindObjectsOfType mỗi frame.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        [Tooltip("Điểm nhân vật cần đứng sát để tương tác (mặc định = vị trí object).")]
        [SerializeField] private Transform interactPoint;
        [Tooltip("Khoảng cách ngang tối đa (m) từ nhân vật đến điểm tương tác.")]
        [SerializeField] private float interactRange = 1.6f;
        [Tooltip("Chênh lệch độ cao tối đa (m) giữa tâm nhân vật và điểm tương tác.")]
        [SerializeField] private float maxHeightDifference = 1.2f;
        [Tooltip("Độ lệch của icon UI so với điểm tương tác.")]
        [SerializeField] private Vector3 iconOffset = new Vector3(0f, 0.5f, 0f);

        public Vector3 InteractPoint => interactPoint != null ? interactPoint.position : transform.position;
        public Vector3 IconPosition => InteractPoint + iconOffset;
        public float InteractRange => interactRange;
        public float MaxHeightDifference => maxHeightDifference;

        /// <summary>Còn tương tác được không (vd cửa đã mở thì false).</summary>
        public abstract bool CanInteract { get; }

        public abstract void Interact(PlayerController player);

        public void SetInteractPoint(Transform point) => interactPoint = point;

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);
    }
}
