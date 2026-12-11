using UnityEngine;

namespace KullerinYolu.Core
{
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Follow")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(1.5f, 2.35f, -10f);
        [SerializeField] private float smoothSpeed = 6.5f;
        [SerializeField] private float minX = -4f;
        [SerializeField] private float maxX = 48f;
        [SerializeField] private float minY = -2f;
        [SerializeField] private float maxY = 8f;

        private Camera cachedCamera;
        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;
        private Color targetSkyColor = new Color(0.08f, 0.09f, 0.13f, 1f);

        private void Awake()
        {
            cachedCamera = GetComponent<Camera>();
            if (cachedCamera != null)
            {
                cachedCamera.orthographic = true;
                cachedCamera.orthographicSize = 4.6f;
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                Vector3 instant = ClampPosition(target.position + offset);
                transform.position = instant;
            }
        }

        public void SetBounds(float newMinX, float newMaxX)
        {
            minX = newMinX;
            maxX = Mathf.Max(newMinX + 1f, newMaxX);
        }

        public void SetSkyColor(Color skyColor)
        {
            targetSkyColor = skyColor;
            if (cachedCamera != null)
            {
                cachedCamera.backgroundColor = skyColor;
            }
        }

        public void Shake(float intensity, float duration)
        {
            shakeIntensity = Mathf.Max(shakeIntensity, intensity);
            shakeDuration = Mathf.Max(shakeDuration, duration);
            shakeTimer = shakeDuration;
        }

        private void LateUpdate()
        {
            if (cachedCamera != null)
            {
                cachedCamera.backgroundColor = Color.Lerp(cachedCamera.backgroundColor, targetSkyColor, Time.deltaTime * 3f);
            }

            if (target == null)
            {
                return;
            }

            Vector3 desired = ClampPosition(target.position + offset);
            Vector3 smoothed = Vector3.Lerp(transform.position, desired, Time.deltaTime * smoothSpeed);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                float t = shakeDuration > 0f ? Mathf.Clamp01(shakeTimer / shakeDuration) : 0f;
                float amp = shakeIntensity * t;
                smoothed.x += UnityEngine.Random.Range(-amp, amp);
                smoothed.y += UnityEngine.Random.Range(-amp, amp);
                if (shakeTimer <= 0f)
                {
                    shakeIntensity = 0f;
                    shakeDuration = 0f;
                }
            }

            smoothed.z = -10f;
            transform.position = smoothed;
        }

        private Vector3 ClampPosition(Vector3 pos)
        {
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
            pos.z = -10f;
            return pos;
        }
    }
}
