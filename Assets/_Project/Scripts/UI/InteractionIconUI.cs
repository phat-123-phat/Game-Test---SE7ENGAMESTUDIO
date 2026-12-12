using SevenGame.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace SevenGame.UI
{
    /// <summary>
    /// Icon tương tác: bám theo vật thể gần nhất trên màn hình, click chuột trái để tương tác.
    /// </summary>
    public class InteractionIconUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private Button button;
        [SerializeField] private RectTransform iconRect;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private float pulseSpeed = 4f;
        [SerializeField] private float pulseAmount = 0.08f;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            button.onClick.AddListener(OnClick);
            iconRect.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            Interactable current = interactor != null ? interactor.Current : null;
            bool visible = false;

            if (current != null && worldCamera != null)
            {
                Vector3 screen = worldCamera.WorldToScreenPoint(current.IconPosition);
                if (screen.z > 0f)
                {
                    visible = true;
                    iconRect.position = screen;
                    float s = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
                    iconRect.localScale = new Vector3(s, s, 1f);
                }
            }

            if (iconRect.gameObject.activeSelf != visible) iconRect.gameObject.SetActive(visible);
        }

        private void OnClick()
        {
            if (interactor != null) interactor.InteractWithCurrent();
        }
    }
}
