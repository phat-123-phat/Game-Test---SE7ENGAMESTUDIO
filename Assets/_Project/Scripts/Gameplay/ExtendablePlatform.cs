using System.Collections;
using UnityEngine;

namespace SevenGame.Gameplay
{
    /// <summary>
    /// Bậc platform thu gọn vào tường. Transform này là pivot đặt ở mép tường;
    /// khi thu gọn, scale theo trục <see cref="axis"/> gần bằng 0, Extend() thì bung ra.
    /// </summary>
    public class ExtendablePlatform : MonoBehaviour
    {
        public enum Axis { X, Y, Z }

        [SerializeField] private Axis axis = Axis.Z;
        [SerializeField] private float collapsedScale = 0.02f;
        [SerializeField] private float extendDuration = 0.4f;
        [SerializeField] private bool startCollapsed = true;

        private Vector3 extendedScale;
        private Collider[] colliders;

        public bool IsExtended { get; private set; }

        private void Awake()
        {
            extendedScale = transform.localScale;
            colliders = GetComponentsInChildren<Collider>();
            if (startCollapsed) SetCollapsed();
            else IsExtended = true;
        }

        private void SetCollapsed()
        {
            transform.localScale = ScaleWith(collapsedScale);
            // Khi thu gọn thì không đứng lên được.
            foreach (var c in colliders) c.enabled = false;
            IsExtended = false;
        }

        public void Extend()
        {
            if (IsExtended) return;
            IsExtended = true;
            StartCoroutine(ExtendRoutine());
        }

        private IEnumerator ExtendRoutine()
        {
            foreach (var c in colliders) c.enabled = true;
            Vector3 from = transform.localScale;
            for (float t = 0f; t < extendDuration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / extendDuration);
                transform.localScale = Vector3.Lerp(from, extendedScale, k);
                yield return null;
            }
            transform.localScale = extendedScale;
        }

        private Vector3 ScaleWith(float value)
        {
            Vector3 s = extendedScale;
            switch (axis)
            {
                case Axis.X: s.x *= value; break;
                case Axis.Y: s.y *= value; break;
                default: s.z *= value; break;
            }
            return s;
        }
    }
}
