using UnityEngine;

namespace DeadSignal
{
    public class FloatingItem : MonoBehaviour
    {
        public float amplitude = 0.12f;
        public float speed = 1.8f;
        public float rotationSpeed = 12f;

        private Vector3 _basePosition;
        private float _phase;

        private void Awake()
        {
            _basePosition = transform.localPosition;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float t = Time.time * speed + _phase;
            transform.localPosition = _basePosition + new Vector3(0f, Mathf.Sin(t) * amplitude, 0f);
            if (Mathf.Abs(rotationSpeed) > 0.01f)
            {
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.6f) * rotationSpeed);
            }
        }
    }
}
