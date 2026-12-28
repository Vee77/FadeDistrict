using UnityEngine;

namespace FadeDistrict
{
    /// <summary>Walks around the customer. The head itself never moves, so the haircut data stays in one space.</summary>
    [RequireComponent(typeof(Camera))]
    public class OrbitCamera : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        public float Yaw = 35f, Pitch = 6f, Distance = 0.74f;
        float _yaw = 35f, _pitch = 6f, _distance = 0.74f, _low;

        /// <summary>Step back and look down at the shoulders, where the cut hair lies.</summary>
        public bool Low;

        void Awake() => Camera = GetComponent<Camera>();

        float? _focus;
        /// <summary>Test close-ups: look at another height.</summary>
        public void FocusOn(float? y) { _focus = y; Place(); }

        public void Rotate(Vector2 deltaPixels)
        {
            float k = 220f / Mathf.Max(Screen.height, 1);
            Yaw += deltaPixels.x * k;
            Pitch = Mathf.Clamp(Pitch - deltaPixels.y * k, -18f, 78f);
        }

        public void Zoom(float factor) => Distance = Mathf.Clamp(Distance * factor, 0.30f, 0.95f);

        /// <summary>Jump straight there (used by the automated test).</summary>
        public void Snap(float yaw, float pitch, float distance)
        {
            Yaw = _yaw = yaw;
            Pitch = _pitch = pitch;
            Distance = _distance = distance;
            _low = Low ? 1f : 0f;
            Place();
        }

        void Update()
        {
            float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            _yaw = Mathf.LerpAngle(_yaw, Yaw, k);
            _pitch = Mathf.Lerp(_pitch, Pitch, k);
            _distance = Mathf.Lerp(_distance, Distance, k);
            _low = Mathf.Lerp(_low, Low ? 1f : 0f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            Place();
        }

        void Place()
        {
            // yaw 0 looks at the face (the face points down -Z)
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var target = new Vector3(0f, _focus ?? Mathf.Lerp(-0.024f, -0.115f, _low), 0f);
            float back = _distance * (1f + 0.32f * _low);
            transform.SetPositionAndRotation(target - rotation * Vector3.forward * back, rotation);
        }
    }
}
