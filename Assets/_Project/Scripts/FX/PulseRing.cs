using UnityEngine;

namespace DeadSignal
{
    public class PulseRing : MonoBehaviour
    {
        public float minScale = 0.85f;
        public float maxScale = 1.35f;
        public float speed = 1.2f;
        public float minAlpha = 0.08f;
        public float maxAlpha = 0.42f;

        private SpriteRenderer _renderer;
        private Color _color;
        private float _phase;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _color = _renderer.color;
            }
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (_renderer == null)
            {
                return;
            }

            float k = (Mathf.Sin(Time.time * speed + _phase) + 1f) * 0.5f;
            transform.localScale = Vector3.one * Mathf.Lerp(minScale, maxScale, k);
            Color c = _color;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, k);
            _renderer.color = c;
        }

        public void SetBaseColor(Color color)
        {
            _color = color;
        }
    }
}
