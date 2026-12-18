using UnityEngine;

namespace DeadSignal
{
    public class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        public float smoothTime = 0.16f;
        public bool clampToBounds = true;
        public Rect bounds = new Rect(0f, 0f, 44f, 34f);
        public CameraShake2D shake;

        private Vector3 _velocity;
        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (shake == null)
            {
                shake = GetComponent<CameraShake2D>();
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desired = target.position;
            if (clampToBounds && _camera != null)
            {
                float halfHeight = _camera.orthographicSize;
                float halfWidth = halfHeight * _camera.aspect;

                float minX = bounds.xMin + halfWidth;
                float maxX = bounds.xMax - halfWidth;
                float minY = bounds.yMin + halfHeight;
                float maxY = bounds.yMax - halfHeight;

                desired.x = minX > maxX ? bounds.center.x : Mathf.Clamp(desired.x, minX, maxX);
                desired.y = minY > maxY ? bounds.center.y : Mathf.Clamp(desired.y, minY, maxY);
            }

            desired.z = -10f;
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
            smoothed.z = -10f;

            if (shake != null)
            {
                smoothed += (Vector3)shake.CurrentOffset;
            }

            transform.position = smoothed;
        }
    }
}
