using UnityEngine;

namespace BalconyDefense
{
    /// <summary>挂在主相机上的屏幕震动器。</summary>
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake I { get; private set; }
        float trauma;
        Vector3 basePos;

        void Awake() { I = this; basePos = transform.localPosition; }
        void OnDestroy() { if (I == this) I = null; }

        public void Add(float amount) { trauma = Mathf.Min(1f, trauma + amount); }

        void LateUpdate()
        {
            trauma = Mathf.Max(0f, trauma - Time.deltaTime * 1.6f);
            float s = trauma * trauma;
            float t = Time.time * 31f;
            transform.localPosition = basePos + new Vector3(
                (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 0.24f * s,
                (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 0.24f * s, 0f);
            transform.localRotation = Quaternion.Euler(0, 0, (Mathf.PerlinNoise(t, t) - 0.5f) * 3.2f * s);
        }
    }
}
