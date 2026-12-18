using UnityEngine;

namespace DeadSignal
{
    public class CameraShake2D : MonoBehaviour
    {
        public float decay = 4f;

        public Vector2 CurrentOffset { get; private set; }

        private float _remaining;
        private float _duration;
        private float _magnitude;

        public void Shake(float duration, float magnitude)
        {
            _duration = Mathf.Max(0.01f, duration);
            _remaining = _duration;
            _magnitude = Mathf.Max(_magnitude, magnitude);
        }

        private void Update()
        {
            if (_remaining <= 0f)
            {
                CurrentOffset = Vector2.zero;
                _magnitude = 0f;
                return;
            }

            _remaining -= Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_remaining / _duration);
            CurrentOffset = Random.insideUnitCircle * (_magnitude * t * t);
        }
    }
}
