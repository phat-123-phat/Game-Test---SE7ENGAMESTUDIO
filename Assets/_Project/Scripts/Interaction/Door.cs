using System.Collections;
using SevenGame.Player;
using UnityEngine;

namespace SevenGame.Interaction
{
    /// <summary>
    /// Cửa ống thông gió: ban đầu đóng, tương tác để mở (xoay quanh bản lề = transform của object này).
    /// </summary>
    public class Door : Interactable
    {
        [SerializeField] private Vector3 openEuler = new Vector3(0f, 0f, 100f);
        [SerializeField] private float openDuration = 0.6f;
        [SerializeField] private AnimationCurve openCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Tắt collider khi mở xong để chắc chắn không chặn đường.")]
        [SerializeField] private bool disableCollidersWhenOpen = true;

        private bool isOpen;
        private bool isAnimating;

        public bool IsOpen => isOpen;
        public override bool CanInteract => !isOpen && !isAnimating;

        public override void Interact(PlayerController player)
        {
            if (!CanInteract) return;
            StartCoroutine(OpenRoutine());
        }

        private IEnumerator OpenRoutine()
        {
            isAnimating = true;
            Quaternion from = transform.localRotation;
            Quaternion to = from * Quaternion.Euler(openEuler);

            for (float t = 0f; t < openDuration; t += Time.deltaTime)
            {
                transform.localRotation = Quaternion.Slerp(from, to, openCurve.Evaluate(t / openDuration));
                yield return null;
            }
            transform.localRotation = to;

            if (disableCollidersWhenOpen)
                foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;

            isOpen = true;
            isAnimating = false;
        }
    }
}
