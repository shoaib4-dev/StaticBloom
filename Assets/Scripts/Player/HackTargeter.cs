using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.Player
{
    public class HackTargeter : MonoBehaviour
    {
        [Header("Targeting")]
        public float hackRange = 5.8f;
        public LayerMask wallLayerMask;

        [Header("Visual Indicators")]
        public SpriteRenderer rangeRingRenderer;
        public Transform targetReticle;
        public SpriteRenderer reticleRenderer;

        public IHackable CurrentTarget { get; private set; }
        private Vector2 lastMouse;
        private float lastMouseMove;

        private readonly Collider2D[] overlapBuffer = new Collider2D[32];

        public void Initialize(float range, LayerMask wallMask)
        {
            hackRange = range;
            wallLayerMask = wallMask;
            if (rangeRingRenderer != null)
            {
                float diameter = hackRange * 2f;
                rangeRingRenderer.transform.localScale = new Vector3(diameter / 4f, diameter / 4f, 1f);
            }
        }

        public void UpdateTarget(Vector2 aimWorldPos, bool isHacking, IHackable lockedTarget)
        {
            if (isHacking && lockedTarget != null)
            {
                CurrentTarget = lockedTarget;
                UpdateReticle(true, true);
                return;
            }

            Vector2 origin = transform.position;
            Vector2 mp = Input.mousePosition;
            if ((mp - lastMouse).sqrMagnitude > 4f) lastMouseMove = Time.unscaledTime;
            lastMouse = mp;
            bool keyboardAim = Time.unscaledTime - lastMouseMove > 1f;
            if (keyboardAim) aimWorldPos = origin;
            int hitCount = Physics2D.OverlapCircleNonAlloc(origin, hackRange, overlapBuffer);
            IHackable best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = overlapBuffer[i];
                if (col == null) continue;

                IHackable hackable = col.GetComponentInParent<IHackable>();
                if (hackable == null || !hackable.CanHack()) continue;

                Vector2 targetPos = hackable.TargetTransform.position;
                Vector2 toTarget = targetPos - origin;
                float distToPlayer = toTarget.magnitude;
                if (distToPlayer > hackRange) continue;

                if (!HasLineOfSight(origin, targetPos, col.transform.root)) continue;

                float distToAim = Vector2.Distance(targetPos, aimWorldPos);
                // Favor closest to mouse cursor while still allowing nearby targets within ~2.4m of cursor
                float score = distToAim + distToPlayer * 0.15f;
                if ((keyboardAim || distToAim <= 3.2f) && score < bestScore)
                {
                    bestScore = score;
                    best = hackable;
                }
            }

            CurrentTarget = best;
            GameEvents.RaiseTargetHovered(CurrentTarget);
            UpdateReticle(CurrentTarget != null, false);
        }

        public bool IsTargetStillInRange(IHackable target)
        {
            if (target == null || target.TargetTransform == null) return false;
            float dist = Vector2.Distance(transform.position, target.TargetTransform.position);
            return dist <= hackRange + 0.65f;
        }

        private bool HasLineOfSight(Vector2 origin, Vector2 targetPos, Transform targetRoot)
        {
            Vector2 dir = targetPos - origin;
            float dist = dir.magnitude;
            if (dist <= 0.05f) return true;

            RaycastHit2D hit = Physics2D.Raycast(origin, dir.normalized, dist, wallLayerMask);
            if (hit.collider == null) return true;
            return hit.collider.transform.root == targetRoot;
        }

        private void UpdateReticle(bool visible, bool activeChannel)
        {
            if (targetReticle == null) return;
            targetReticle.gameObject.SetActive(visible);
            if (!visible || CurrentTarget == null || CurrentTarget.TargetTransform == null) return;

            targetReticle.position = CurrentTarget.TargetTransform.position;
            targetReticle.Rotate(0f, 0f, (activeChannel ? 140f : 45f) * Time.deltaTime);

            if (reticleRenderer != null)
            {
                reticleRenderer.color = activeChannel
                    ? new Color(0.02f, 0.96f, 0.61f, 0.98f)
                    : new Color(1.0f, 0.72f, 0.05f, 0.92f);
            }
        }
    }
}

