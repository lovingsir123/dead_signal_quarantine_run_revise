using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadSignal
{
    public class FlickerLight2D : MonoBehaviour
    {
        public Light2D light2D;
        public float baseIntensity = 1f;
        public float flickerAmount = 0.35f;
        public float speed = 7f;
        public bool occasionalBlackout = true;

        private float _seed;
        private float _blackoutUntil;

        private void Awake()
        {
            if (light2D == null)
            {
                light2D = GetComponent<Light2D>();
            }
            _seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (light2D == null)
            {
                return;
            }

            if (occasionalBlackout && Time.time > _blackoutUntil && Random.value < 0.0035f)
            {
                _blackoutUntil = Time.time + Random.Range(0.06f, 0.22f);
            }

            float noise = Mathf.PerlinNoise(_seed, Time.time * speed) * 2f - 1f;
            float target = baseIntensity + noise * flickerAmount;
            if (Time.time < _blackoutUntil)
            {
                target *= 0.12f;
            }

            light2D.intensity = Mathf.Max(0f, target);
        }
    }
}
