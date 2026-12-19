using UnityEngine;
using StaticBloom.Core;

namespace StaticBloom.Machines
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        public float speed = 11f;
        public int damage = 15;
        public float lifetime = 2.6f;

        [Header("Visuals")]
        public SpriteRenderer spriteRenderer;

        private Transform ownerRoot;
        private bool ownerWasHacked;
        private Vector2 direction;
        private float elapsed;
        private Rigidbody2D rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.isKinematic = true;
        }

        public void Launch(Vector2 dir, float spd, int dmg, Transform owner, bool isAlly)
        {
            direction = dir.normalized;
            speed = spd;
            damage = dmg;
            ownerRoot = owner;
            ownerWasHacked = isAlly;
            elapsed = 0f;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (spriteRenderer != null)
            {
                spriteRenderer.color = isAlly
                    ? new Color(0.02f, 0.95f, 0.61f, 1f)
                    : new Color(1.0f, 0.165f, 0.427f, 1f);
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= lifetime)
            {
                Destroy(gameObject);
                return;
            }
            transform.position += (Vector3)(direction * speed * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;
            if (ownerRoot != null && other.transform.root == ownerRoot) return;
            if (other.GetComponent<Projectile>() != null) return;

            // Ignore triggers like ExitTrigger / Pickups
            if (other.isTrigger && other.GetComponentInParent<IDamageable>() == null) return;

            IDamageable dmgTarget = other.GetComponentInParent<IDamageable>();
            if (dmgTarget != null)
            {
                // Ally shots don't hurt player; enemy shots don't hurt infected allies unless hacked
                bool hitPlayer = other.GetComponentInParent<StaticBloom.Player.PlayerController>() != null;
                if (ownerWasHacked && hitPlayer) return;

                var otherMachine = other.GetComponentInParent<MachineController>();
                if (!ownerWasHacked && otherMachine != null && otherMachine.LifecycleState != MachineLifecycleState.Hacked)
                {
                    return;
                }

                if (dmgTarget.TakeDamage(damage))
                {
                    if (!hitPlayer) AudioManager.Instance?.PlayHitMachine();
                    Color sparkCol = ownerWasHacked ? new Color(0.18f, 0.92f, 0.65f, 1f) : new Color(0.95f, 0.28f, 0.34f, 1f);
                    StaticBloom.World.WorldEffects.Instance?.SpawnImpactSparks(transform.position, sparkCol, 8);
                    Destroy(gameObject);
                    return;
                }
            }

            if (!other.isTrigger)
            {
                Color sparkCol = ownerWasHacked ? new Color(0.18f, 0.92f, 0.65f, 1f) : new Color(0.95f, 0.55f, 0.32f, 1f);
                StaticBloom.World.WorldEffects.Instance?.SpawnImpactSparks(transform.position, sparkCol, 6);
                Destroy(gameObject);
            }
        }
    }
}
