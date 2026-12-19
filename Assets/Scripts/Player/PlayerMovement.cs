using UnityEngine;
using StaticBloom.Data;

namespace StaticBloom.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        private Rigidbody2D rb;
        private float moveSpeed = 6.2f;
        private float acceleration = 48f;
        private float hackSlowMultiplier = 0.55f;
        private Vector2 knockbackVelocity;
        private float dashTimer;
        private Vector2 dashVelocity;

        public bool IsDashing => dashTimer > 0f;
        public Vector2 CurrentVelocity => rb != null ? rb.velocity : Vector2.zero;
        public Vector2 FacingDirection { get; private set; } = Vector2.right;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        public void Initialize(PlayerConfig config)
        {
            if (config == null) return;
            moveSpeed = config.moveSpeed;
            acceleration = config.acceleration;
            hackSlowMultiplier = config.hackSlowMultiplier;
        }

        public void StartDash(Vector2 direction, float dashSpeed = 16.5f, float duration = 0.16f)
        {
            Vector2 dir = direction.sqrMagnitude > 0.01f ? direction.normalized : FacingDirection;
            dashVelocity = dir * dashSpeed;
            dashTimer = duration;
        }

        public void Move(Vector2 input, bool isHacking, float deltaTime)
        {
            if (dashTimer > 0f)
            {
                dashTimer -= deltaTime;
                rb.velocity = dashVelocity;
                return;
            }
            float speed = moveSpeed * (isHacking ? hackSlowMultiplier : 1f);
            Vector2 desired = input * speed + knockbackVelocity;
            rb.velocity = Vector2.MoveTowards(rb.velocity, desired, acceleration * deltaTime);
            knockbackVelocity = Vector2.MoveTowards(knockbackVelocity, Vector2.zero, 28f * deltaTime);
        }

        public void FaceToward(Vector2 worldPos)
        {
            Vector2 dir = worldPos - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.002f)
            {
                FacingDirection = dir.normalized;
                float angle = Mathf.Atan2(FacingDirection.y, FacingDirection.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        public void ApplyKnockback(Vector2 impulse)
        {
            knockbackVelocity += impulse;
        }

        public void Stop()
        {
            knockbackVelocity = Vector2.zero;
            if (rb != null) rb.velocity = Vector2.zero;
        }
    }
}
