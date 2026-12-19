using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Player;

namespace StaticBloom.Machines
{
    public class Targeting : MonoBehaviour
    {
        public float detectionRange = 8.5f;
        public float attackRange = 7.5f;
        public float memoryDuration = 2.0f;
        public LayerMask wallLayerMask;

        public Transform CurrentTarget { get; private set; }
        public Vector2 LastKnownTargetPos { get; private set; }
        public bool HasLineOfSight { get; private set; }

        private float memoryTimer;
        private readonly Collider2D[] scanBuffer = new Collider2D[32];

        public void Initialize(float detect, float attack, float memory, LayerMask wallMask)
        {
            detectionRange = detect;
            attackRange = attack;
            memoryDuration = memory;
            wallLayerMask = wallMask;
        }

        public void FindTarget(bool isHacked, Transform selfTransform)
        {
            Vector2 origin = selfTransform.position;
            Transform best = null;
            float bestDist = float.MaxValue;
            bool bestLos = false;

            if (!isHacked)
            {
                PlayerController player = FindObjectOfType<PlayerController>();
                if (player != null && !player.Health.IsDead)
                {
                    float d = Vector2.Distance(origin, player.transform.position);
                    if (d <= detectionRange)
                    {
                        bool los = CheckLineOfSight(origin, player.transform.position, player.transform);
                        if (los)
                        {
                            best = player.transform;
                            bestDist = d;
                            bestLos = true;
                        }
                    }
                }
            }
            else
            {
                int count = Physics2D.OverlapCircleNonAlloc(origin, detectionRange * 1.35f, scanBuffer);
                for (int i = 0; i < count; i++)
                {
                    Collider2D col = scanBuffer[i];
                    if (col == null) continue;
                    MachineController other = col.GetComponentInParent<MachineController>();
                    if (other == null || other.transform == selfTransform) continue;
                    if (other.LifecycleState != MachineLifecycleState.Infected &&
                        other.LifecycleState != MachineLifecycleState.Dormant) continue;
                    if (other.Data != null && other.Data.machineType == MachineType.SecurityDoor) continue;
                    if (other.Health != null && other.Health.IsDead) continue;

                    float d = Vector2.Distance(origin, other.transform.position);
                    if (d < bestDist && CheckLineOfSight(origin, other.transform.position, other.transform))
                    {
                        bestDist = d;
                        best = other.transform;
                        bestLos = true;
                    }
                }
            }

            if (best != null)
            {
                CurrentTarget = best;
                LastKnownTargetPos = best.position;
                HasLineOfSight = bestLos;
                memoryTimer = memoryDuration;
            }
            else if (memoryTimer > 0f && CurrentTarget != null)
            {
                memoryTimer -= Time.deltaTime;
                HasLineOfSight = false;
                if (memoryTimer <= 0f)
                {
                    CurrentTarget = null;
                }
            }
            else
            {
                CurrentTarget = null;
                HasLineOfSight = false;
            }
        }

        public bool IsTargetInAttackRange(Vector2 origin)
        {
            if (CurrentTarget == null || !HasLineOfSight) return false;
            return Vector2.Distance(origin, CurrentTarget.position) <= attackRange;
        }

        public bool CheckLineOfSight(Vector2 origin, Vector2 targetPos, Transform targetRoot)
        {
            Vector2 dir = targetPos - origin;
            float dist = dir.magnitude;
            if (dist <= 0.05f) return true;
            RaycastHit2D hit = Physics2D.Raycast(origin, dir.normalized, dist, wallLayerMask);
            if (hit.collider == null) return true;
            return hit.collider.transform.root == targetRoot;
        }
    }
}
