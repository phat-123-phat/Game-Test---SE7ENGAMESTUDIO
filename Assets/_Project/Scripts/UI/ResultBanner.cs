using System.Collections;
using UnityEngine;

namespace SevenGame.UI
{
    /// <summary>
    /// Hiệu ứng hiện bảng thắng / thua: nền tối dần, dải ngang mở ra từ giữa,
    /// chữ lớn "đập" vào (to rồi thu về), dòng phụ và nút hiện sau.
    /// </summary>
    public class ResultBanner : MonoBehaviour
    {
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private RectTransform band;
        [SerializeField] private RectTransform title;
        [SerializeField] private CanvasGroup titleGroup;
        [SerializeField] private CanvasGroup details;
        [SerializeField] private float duration = 0.9f;

        private void OnEnable() => StartCoroutine(Play());

        private IEnumerator Play()
        {
            Set(0f);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                Set(t / duration);
                yield return null;
            }
            Set(1f);
        }

        private void Set(float k)
        {
            if (overlay != null) overlay.alpha = Seg(k, 0f, 0.35f);

            if (band != null)
            {
                float b = EaseOut(Seg(k, 0.1f, 0.45f));
                band.localScale = new Vector3(1f, b, 1f);
            }

            float tk = Seg(k, 0.3f, 0.65f);
            if (titleGroup != null) titleGroup.alpha = tk;
            if (title != null) title.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, EaseOut(tk));

            if (details != null)
            {
                float d = Seg(k, 0.6f, 1f);
                details.alpha = d;
                details.interactable = details.blocksRaycasts = d > 0.5f;
            }
        }

        private static float Seg(float k, float a, float b) => Mathf.Clamp01((k - a) / (b - a));
        private static float EaseOut(float k) => 1f - (1f - k) * (1f - k) * (1f - k);
    }
}
