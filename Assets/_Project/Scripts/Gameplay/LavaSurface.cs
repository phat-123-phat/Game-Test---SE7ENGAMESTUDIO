using UnityEngine;

namespace SevenGame.Gameplay
{
    /// <summary>
    /// Trang trí dung nham dưới vực phòng 2: texture trôi chậm, độ sáng "thở", đèn hắt lập loè.
    /// Chỉ là hình ảnh — logic chết vẫn do KillZone_Room2Pit đảm nhận.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class LavaSurface : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Vector2 scrollSpeed = new Vector2(0.015f, 0.025f);
        [SerializeField] private Color emissionColor = new Color(1f, 0.35f, 0.05f);
        [SerializeField] private float emissionIntensity = 2.5f;
        [SerializeField] private float pulseAmount = 0.25f;
        [SerializeField] private float pulseSpeed = 1.2f;
        [SerializeField] private Light[] glowLights;
        [SerializeField] private float lightFlicker = 0.2f;

        private Material material;
        private float[] baseLightIntensity;

        private void Awake()
        {
            material = GetComponent<Renderer>().material; // bản sao riêng, không sửa asset
            baseLightIntensity = new float[glowLights != null ? glowLights.Length : 0];
            for (int i = 0; i < baseLightIntensity.Length; i++)
                if (glowLights[i] != null) baseLightIntensity[i] = glowLights[i].intensity;
        }

        private void Update()
        {
            Vector2 offset = scrollSpeed * Time.time;
            material.SetTextureOffset(BaseMapId, offset);
            material.SetTextureOffset(EmissionMapId, offset);

            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            material.SetColor(EmissionColorId, emissionColor * (emissionIntensity * pulse));

            for (int i = 0; i < baseLightIntensity.Length; i++)
            {
                if (glowLights[i] == null) continue;
                float n = Mathf.PerlinNoise(Time.time * 2f, i * 7.3f) - 0.5f;
                glowLights[i].intensity = baseLightIntensity[i] * (1f + n * 2f * lightFlicker);
            }
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
