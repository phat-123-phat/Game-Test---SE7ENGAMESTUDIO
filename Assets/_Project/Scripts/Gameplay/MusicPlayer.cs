using UnityEngine;

namespace SevenGame.Gameplay
{
    /// <summary>
    /// Nhạc nền lặp lại. Giữ lại qua các lần load lại scene (Reset / chơi lại)
    /// để nhạc không bị phát lại từ đầu; bản sao mới trong scene vừa load sẽ tự huỷ.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicPlayer : MonoBehaviour
    {
        private static MusicPlayer instance;

        [SerializeField] private float fadeInTime = 1.5f;

        private AudioSource source;
        private float targetVolume;

        private void Awake()
        {
            if (instance != null)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            source = GetComponent<AudioSource>();
            targetVolume = source.volume;
            source.volume = 0f;
            source.loop = true;
            if (!source.isPlaying) source.Play();
        }

        private void Update()
        {
            if (source.volume < targetVolume)
                source.volume = Mathf.MoveTowards(source.volume, targetVolume, targetVolume / Mathf.Max(0.01f, fadeInTime) * Time.unscaledDeltaTime);
        }
    }
}
