using System.Collections.Generic;
using UnityEngine;

namespace StaticBloom.Machines
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class DroneMotor : MonoBehaviour
    {
        public float moveSpeed = 2.8f;
        public List<Vector2> patrolPoints = new List<Vector2>();

        private Rigidbody2D rb;
        private int patrolIndex;
        private float hoverPhase;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            hoverPhase = Random.Range(0f, 6.28f);
        }

        public void Initialize(float speed, List<Vector2> worldWaypoints)
        {
            moveSpeed = speed;
            patrolPoints = worldWaypoints != null && worldWaypoints.Count > 0
                ? new List<Vector2>(worldWaypoints)
                : new List<Vector2> { transform.position };
            patrolIndex = 0;
        }

        public void TickPatrol(float deltaTime)
        {
            if (patrolPoints == null || patrolPoints.Count == 0)
            {
                HoverIdle(deltaTime);
                return;
            }

            Vector2 goal = patrolPoints[patrolIndex];
            Vector2 pos = rb.position;
            Vector2 toGoal = goal - pos;
            if (toGoal.magnitude < 0.35f)
            {
                patrolIndex = (patrolIndex + 1) % patrolPoints.Count;
                goal = patrolPoints[patrolIndex];
                toGoal = goal - pos;
            }

            if (toGoal.sqrMagnitude > 0.01f)
            {
                Vector2 dir = toGoal.normalized;
                rb.velocity = dir * (moveSpeed * 0.75f);
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.MoveTowardsAngle(transform.eulerAngles.z, angle, 240f * deltaTime));
            }
            else
            {
                rb.velocity = Vector2.zero;
            }
        }

        public void ChaseTarget(Vector2 targetPos, float preferredStopDist, float deltaTime)
        {
            Vector2 pos = rb.position;
            Vector2 toTarget = targetPos - pos;
            float dist = toTarget.magnitude;

            if (dist > preferredStopDist)
            {
                Vector2 dir = toTarget.normalized;
                rb.velocity = dir * moveSpeed;
            }
            else
            {
                // Orbit/hover lightly
                hoverPhase += deltaTime * 2.5f;
                Vector2 perp = new Vector2(-toTarget.y, toTarget.x).normalized;
                rb.velocity = perp * (Mathf.Sin(hoverPhase) * moveSpeed * 0.45f);
            }

            if (toTarget.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.MoveTowardsAngle(transform.eulerAngles.z, angle, 300f * deltaTime));
            }
        }

        public void HoverIdle(float deltaTime)
        {
            hoverPhase += deltaTime * 2.2f;
            rb.velocity = new Vector2(Mathf.Cos(hoverPhase), Mathf.Sin(hoverPhase * 1.3f)) * 0.35f;
        }

        public void Stop()
        {
            if (rb != null) rb.velocity = Vector2.zero;
        }
    }
}
