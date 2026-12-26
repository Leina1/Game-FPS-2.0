using UnityEngine;

public class EnemyWeapon : MonoBehaviour
{
    public float fireRate = 0.25f;
    public float damage = 15f;
    public float spreadAngle = 4f;

    [Header("Aim & Line-of-Sight Gate")]
    public float maxAimAngle = 20f;
    public LayerMask obstacleMask = ~0;

    public Transform firePoint;
    public GameObject bulletPrefab;
    public GameObject weaponFlash;

    private float nextTimeToFire = 0f;
    private Animator animator;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();

        if (firePoint == null)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "FirePoint")
                {
                    firePoint = t;
                    break;
                }
            }

            if (firePoint == null)
            {
                firePoint = transform;
            }
        }
    }

    public bool CanShoot()
    {
        return Time.time >= nextTimeToFire;
    }

    public void Shoot()
    {
        if (firePoint == null)
            return;

        Shoot(firePoint.position + firePoint.forward * 10f);
    }

    public void Shoot(Vector3 targetPosition, float yawOffset = 0f)
    {
        if (bulletPrefab == null || firePoint == null)
            return;

        // 1. Only fire when Boss body/aim is turned toward Player within maxAimAngle
        Vector3 flatAim = Quaternion.Euler(0f, -yawOffset, 0f) * transform.forward;
        flatAim.y = 0f;
        Vector3 flatToTarget = targetPosition - transform.position;
        flatToTarget.y = 0f;
        if (flatAim.sqrMagnitude > 0.001f && flatToTarget.sqrMagnitude > 0.001f)
        {
            if (Vector3.Angle(flatAim.normalized, flatToTarget.normalized) > maxAimAngle)
                return;
        }

        // 2. Block shooting through SmokeCloud or walls
        if (SmokeCloud.IsLineBlocked(firePoint.position, targetPosition))
            return;

        Vector3 shootDir = (targetPosition - firePoint.position).normalized;
        if (shootDir == Vector3.zero)
        {
            shootDir = firePoint.forward;
        }

        float dist = Vector3.Distance(firePoint.position, targetPosition);
        int ignoreMask = (1 << LayerMask.NameToLayer("Ignore Raycast"));
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        int playerLayer = LayerMask.NameToLayer("Player");
        if (enemyLayer >= 0) ignoreMask |= (1 << enemyLayer);
        if (playerLayer >= 0) ignoreMask |= (1 << playerLayer);
        if (Physics.Raycast(firePoint.position, shootDir, dist, obstacleMask & ~ignoreMask, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        nextTimeToFire = Time.time + fireRate;

        Quaternion baseRotation = Quaternion.LookRotation(shootDir);
        firePoint.rotation = baseRotation;

        Quaternion spreadRotation = baseRotation * Quaternion.Euler(
            Random.Range(-spreadAngle, spreadAngle),
            Random.Range(-spreadAngle, spreadAngle),
            0f
        );

        GameObject spawnedBullet = Instantiate(bulletPrefab, firePoint.position, spreadRotation);
        if (spawnedBullet.TryGetComponent(out Bullet bullet))
        {
            bullet.isEnemyBullet = true;
            bullet.damage = damage;
        }

        if (weaponFlash != null)
        {
            GameObject flash = Instantiate(weaponFlash, firePoint.position, firePoint.rotation, firePoint);
            Destroy(flash, 0.08f);
        }

        if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
        {
            animator.SetTrigger("Fire");
        }
    }
}
