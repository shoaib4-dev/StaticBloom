using UnityEngine;
using StaticBloom.Core;
using StaticBloom.Data;

namespace StaticBloom.Machines
{
    public class WeaponController : MonoBehaviour
    {
        [Header("Setup")]
        public Transform rotatingHead;
        public Transform muzzlePoint;
        public GameObject projectilePrefab;
        public LineRenderer laserSight;

        private float fireRate = 1.2f;
        private int damage = 15;
        private float projectileSpeed = 11f;
        private bool isDrone;
        private float cooldown;

        public void Initialize(MachineData data, GameObject projPrefab)
        {
            if (data != null)
            {
                fireRate = Mathf.Max(0.2f, data.fireRate);
                damage = data.damage;
                projectileSpeed = data.projectileSpeed;
                isDrone = data.machineType == MachineType.PatrolDrone;
            }
            if (projPrefab != null) projectilePrefab = projPrefab;
            cooldown = Random.Range(0.1f, 0.35f);
        }

        public void TickWeapon(Targeting targeting, bool isHacked, float deltaTime)
        {
            if (targeting == null) return;
            if (cooldown > 0f) cooldown -= deltaTime;

            Transform target = targeting.CurrentTarget;
            if (target != null && rotatingHead != null)
            {
                Vector2 dir = (Vector2)target.position - (Vector2)rotatingHead.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    float currentAngle = rotatingHead.eulerAngles.z;
                    float nextAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, 340f * deltaTime);
                    rotatingHead.rotation = Quaternion.Euler(0f, 0f, nextAngle);
                }
            }

            UpdateLaserSight(targeting, isHacked);

            if (targeting.IsTargetInAttackRange(transform.position) && cooldown <= 0f)
            {
                Fire(target.position, isHacked);
                cooldown = 1f / fireRate;
            }
        }

        public void SetLaserVisible(bool visible)
        {
            if (laserSight != null) laserSight.enabled = visible;
        }

        private void UpdateLaserSight(Targeting targeting, bool isHacked)
        {
            if (laserSight == null || muzzlePoint == null) return;
            if (targeting.CurrentTarget != null && targeting.HasLineOfSight)
            {
                laserSight.enabled = true;
                laserSight.SetPosition(0, muzzlePoint.position);
                laserSight.SetPosition(1, targeting.CurrentTarget.position);
                Color c = isHacked ? new Color(0.18f, 0.9f, 0.65f, 0.45f) : new Color(0.95f, 0.25f, 0.32f, 0.4f);
                laserSight.startColor = c;
                laserSight.endColor = new Color(c.r, c.g, c.b, 0.05f);
            }
            else
            {
                laserSight.enabled = false;
            }
        }

        private void Fire(Vector2 targetPos, bool isHacked)
        {
            if (projectilePrefab == null) return;
            Vector3 spawnPos = muzzlePoint != null ? muzzlePoint.position : transform.position;
            Vector2 dir = (targetPos - (Vector2)spawnPos).normalized;
            GameObject go = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            Projectile proj = go.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Launch(dir, projectileSpeed, damage, transform.root, isHacked);
            }

            if (isDrone) AudioManager.Instance?.PlayDroneShoot();
            else AudioManager.Instance?.PlayTurretShoot();
        }
    }
}
