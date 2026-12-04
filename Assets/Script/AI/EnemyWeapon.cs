using UnityEngine;

public class EnemyWeapon : MonoBehaviour
{
    public float fireRate = 0.25f;
    public float damage = 15f;
    public float spreadAngle = 4f;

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

    public void Shoot(Vector3 targetPosition)
    {
        if (bulletPrefab == null || firePoint == null)
            return;

        nextTimeToFire = Time.time + fireRate;

        Vector3 shootDir = (targetPosition - firePoint.position).normalized;
        if (shootDir == Vector3.zero)
        {
            shootDir = firePoint.forward;
        }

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
