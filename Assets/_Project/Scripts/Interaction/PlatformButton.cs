using System.Collections;
using SevenGame.Gameplay;
using SevenGame.Player;
using UnityEngine;

namespace SevenGame.Interaction
{
    /// <summary>
    /// Nút bấm trên tường: bấm một lần để bung các bậc platform đang thu gọn.
    /// </summary>
    public class PlatformButton : Interactable
    {
        [SerializeField] private ExtendablePlatform[] platforms;
        [Tooltip("Độ trễ giữa từng bậc để tạo hiệu ứng bung lần lượt.")]
        [SerializeField] private float delayBetween = 0.25f;
        [Tooltip("Phần nút sẽ lún vào khi bấm.")]
        [SerializeField] private Transform pressVisual;
        [SerializeField] private Vector3 pressOffset = new Vector3(0f, 0f, 0.12f);
        [SerializeField] private Renderer indicator;
        [SerializeField] private Color pressedColor = Color.green;

        private bool pressed;

        public override bool CanInteract => !pressed;

        public void SetPlatforms(ExtendablePlatform[] value) => platforms = value;
        public void SetPressVisual(Transform visual, Vector3 offset) { pressVisual = visual; pressOffset = offset; }
        public void SetIndicator(Renderer r) => indicator = r;

        public override void Interact(PlayerController player)
        {
            if (pressed) return;
            pressed = true;
            if (pressVisual != null) pressVisual.position += pressOffset;
            if (indicator != null) indicator.material.color = pressedColor;
            StartCoroutine(ExtendRoutine());
        }

        private IEnumerator ExtendRoutine()
        {
            foreach (var p in platforms)
            {
                if (p != null) p.Extend();
                yield return new WaitForSeconds(delayBetween);
            }
        }
    }
}
