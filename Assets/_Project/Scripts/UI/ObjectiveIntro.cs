using System.Collections;
using UnityEngine;

namespace SevenGame.UI
{
    /// <summary>
    /// Thanh nhiệm vụ lúc bắt đầu game: trượt ra từ mép trái màn hình vào đúng chỗ (góc trên trái),
    /// hơi vượt quá một chút rồi dừng lại.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ObjectiveIntro : MonoBehaviour
    {
        [SerializeField] private float startDelay = 0.4f;
        [SerializeField] private float slideTime = 0.55f;

        private RectTransform rect;
        private CanvasGroup group;

        private void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
        }

        private void Start() => StartCoroutine(Play());

        private IEnumerator Play()
        {
            Vector2 home = rect.anchoredPosition;
            // Giấu hẳn ra ngoài mép trái (rộng thanh + khoảng cách tới mép).
            Vector2 hidden = home + Vector2.left * (rect.rect.width + home.x + 20f);

            rect.anchoredPosition = hidden;
            group.alpha = 0f;
            yield return new WaitForSecondsRealtime(startDelay);

            for (float t = 0f; t < slideTime; t += Time.unscaledDeltaTime)
            {
                float k = t / slideTime;
                rect.anchoredPosition = Vector2.LerpUnclamped(hidden, home, EaseOutBack(k));
                group.alpha = Mathf.Clamp01(k * 3f);
                yield return null;
            }
            rect.anchoredPosition = home;
            group.alpha = 1f;
        }

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.4f, c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
