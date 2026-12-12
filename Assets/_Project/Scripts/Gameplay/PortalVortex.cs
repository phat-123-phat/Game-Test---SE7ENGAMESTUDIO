using UnityEngine;

namespace SevenGame.Gameplay
{
    /// <summary>
    /// Hiệu ứng cổng dịch chuyển dạng hố đen: các lớp xoáy quay ngược chiều nhau,
    /// quầng sáng và đèn "thở" theo nhịp. Chỉ là hình ảnh, không có va chạm.
    /// </summary>
    public class PortalVortex : MonoBehaviour
    {
        [System.Serializable]
        public struct SpinLayer
        {
            public Transform layer;
            [Tooltip("Độ/giây quanh trục nhìn của cổng (âm = ngược chiều).")]
            public float degreesPerSecond;
        }

        [SerializeField] private SpinLayer[] layers;
        [SerializeField] private Transform halo;
        [SerializeField] private float haloPulse = 0.06f;
        [SerializeField] private float pulseSpeed = 2.2f;
        [SerializeField] private Light glowLight;
        [SerializeField] private float lightPulse = 0.25f;

        private Vector3 haloScale;
        private float lightBase;

        /// <summary>Tâm cổng (nơi nhân vật bị hút vào).</summary>
        public Vector3 Center => transform.position;

        private void Awake()
        {
            if (halo != null) haloScale = halo.localScale;
            if (glowLight != null) lightBase = glowLight.intensity;
        }

        private void Update()
        {
            foreach (var l in layers)
                if (l.layer != null) l.layer.Rotate(0f, 0f, l.degreesPerSecond * Time.deltaTime, Space.Self);

            float s = Mathf.Sin(Time.time * pulseSpeed);
            if (halo != null) halo.localScale = haloScale * (1f + s * haloPulse);
            if (glowLight != null) glowLight.intensity = lightBase * (1f + s * lightPulse);
        }
    }
}
