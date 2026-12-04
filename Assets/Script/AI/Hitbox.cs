using UnityEngine;

public class Hitbox : MonoBehaviour
{
    public EnemyHealth enemyHealth;
    public float damageMultiplier = 1f;

    void Awake()
    {
        if (enemyHealth == null)
        {
            enemyHealth = GetComponentInParent<EnemyHealth>();
        }
    }

    public void OnHit(float baseDamage)
    {
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(baseDamage * damageMultiplier);
        }
    }

    public void OnHitExact(float exactDamage)
    {
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(exactDamage);
        }
    }
}
