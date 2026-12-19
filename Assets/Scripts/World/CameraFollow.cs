using UnityEngine;

namespace StaticBloom.World
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothSpeed = 8f;
        public Vector2 minBounds = new Vector2(-12f, -8f);
        public Vector2 maxBounds = new Vector2(12f, 8f);

        private Camera cam;

        private void Awake()
        {
            cam = GetComponentInChildren<Camera>();
        }

        public void SetBounds(Vector2 roomSize)
        {
            float halfW = roomSize.x * 0.5f;
            float halfH = roomSize.y * 0.5f;
            float orthoH = cam != null ? cam.orthographicSize : 6.2f;
            float orthoW = orthoH * (cam != null ? cam.aspect : (16f / 9f));

            float clampX = Mathf.Max(0f, halfW - orthoW + 1.5f);
            float clampY = Mathf.Max(0f, halfH - orthoH + 1.5f);

            minBounds = new Vector2(-clampX, -clampY);
            maxBounds = new Vector2(clampX, clampY);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            Vector3 p = ClampPos(target.position);
            transform.position = new Vector3(p.x, p.y, -10f);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = ClampPos(target.position);
            desired.z = -10f;
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime));
        }

        private Vector3 ClampPos(Vector3 pos)
        {
            float x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
            float y = Mathf.Clamp(pos.y, minBounds.y, maxBounds.y);
            return new Vector3(x, y, pos.z);
        }
    }
}
