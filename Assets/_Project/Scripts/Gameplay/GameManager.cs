using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SevenGame.Gameplay
{
    /// <summary>
    /// Quản lý trạng thái màn chơi: chết, thắng, reset scene.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private GameObject deathPanel;
        [SerializeField] private GameObject winPanel;
        [Tooltip("Chờ anim Death chạy xong rồi mới hiện bảng thua.")]
        [SerializeField] private float deathPanelDelay = 1.5f;

        public bool IsFinished { get; private set; }

        private void Awake()
        {
            Instance = this;
            if (deathPanel != null) deathPanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void OnPlayerDied(float extraDelay = 0f)
        {
            if (IsFinished) return;
            IsFinished = true;
            StartCoroutine(ShowAfter(deathPanel, deathPanelDelay + Mathf.Max(0f, extraDelay)));
        }

        /// <param name="delay">Hoãn bảng thắng (vd chờ nhân vật bị hút vào cổng).</param>
        public void OnGoalReached(float delay = 0f)
        {
            if (IsFinished) return;
            IsFinished = true;
            if (delay > 0f) StartCoroutine(ShowAfter(winPanel, delay));
            else if (winPanel != null) winPanel.SetActive(true);
        }

        /// <summary>Gắn vào nút "Reset": load lại scene hiện tại.</summary>
        public void ResetScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static IEnumerator ShowAfter(GameObject panel, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (panel != null) panel.SetActive(true);
        }
    }
}
