 using System;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 80f;
    public float lifeTime = 3f;
    public float damage = 25f;
    public float headshotDamage = 0f;
    public bool isEnemyBullet = false;

    private const float CastRadius = 0.06f;

    private Rigidbody rb;
    private Vector3 prevPosition;
    private bool hasHit = false;
    private int hitMask;
    private int playerLayer;
    private int enemyLayer;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearVelocity = transform.forward * speed;
        transform.Rotate(0f, 90f, 0f);

        prevPosition = transform.position;
        playerLayer = LayerMask.NameToLayer("Player");
        enemyLayer = LayerMask.NameToLayer("Enemy");

        int ignoreMask = 1 << LayerMask.NameToLayer("Ignore Raycast");
        if (!isEnemyBullet && playerLayer >= 0)
            ignoreMask |= (1 << playerLayer);
        else if (isEnemyBullet && enemyLayer >= 0)
            ignoreMask |= (1 << enemyLayer);

        hitMask = ~ignoreMask;

        // Dùng Trigger để đạn KHÔNG đẩy/làm văng Rigidbody của Player hoặc Enemy
        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.isTrigger = true;
        }

        Destroy(gameObject, lifeTime);
    }

    void FixedUpdate()
    {
        if (hasHit)
            return;

        Vector3 currentPos = transform.position;
        Vector3 delta = currentPos - prevPosition;
        float dist = delta.magnitude;

        if (dist > 0.001f)
        {
            RaycastHit[] hits = Physics.SphereCastAll(
                prevPosition,
                CastRadius,
                delta / dist,
                dist,
                hitMask,
                QueryTriggerInteraction.Collide
            );

            if (hits.Length > 0)
            {
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                // If SphereCast hits both BodyHitbox and HeadHitbox on the same enemy, prioritize HeadHitbox
                Collider bestHit = null;
                Hitbox bestHitbox = null;
                float firstEnemyHitDist = float.MaxValue;

                foreach (RaycastHit hit in hits)
                {
                    if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                        continue;

                    if (!isEnemyBullet)
                    {
                        if (hit.collider.gameObject.layer == playerLayer || hit.collider.CompareTag("Player") || hit.collider.GetComponentInParent<PlayerHealth>() != null)
                            continue;

                        Hitbox hb = hit.collider.GetComponent<Hitbox>();
                        if (hb != null)
                        {
                            if (firstEnemyHitDist == float.MaxValue)
                                firstEnemyHitDist = hit.distance;

                            if (hit.distance <= firstEnemyHitDist + 0.4f)
                            {
                                if (bestHitbox == null || hb.damageMultiplier > bestHitbox.damageMultiplier)
                                {
                                    bestHitbox = hb;
                                    bestHit = hit.collider;
                                }
                            }
                            continue;
                        }
                    }

                    if (bestHit != null)
                    {
                        if (HandleHit(bestHit)) return;
                    }

                    if (HandleHit(hit.collider))
                        return;
                }

                if (bestHit != null && HandleHit(bestHit))
                    return;
            }
        }

        prevPosition = currentPos;
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleHit(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.collider);
    }

    private bool HandleHit(Collider other)
    {
        if (hasHit || other == null)
            return false;

        // Bỏ qua va chạm giữa các viên đạn với nhau
        if (other.GetComponentInParent<Bullet>() != null)
            return false;

        if (!isEnemyBullet)
        {
            if (other.gameObject.layer == playerLayer || other.CompareTag("Player") || other.GetComponentInParent<PlayerHealth>() != null)
                return false;

            Hitbox hitbox = other.GetComponent<Hitbox>();
            if (hitbox != null)
            {
                if (hitbox.damageMultiplier > 1.5f && headshotDamage > 0f)
                {
                    hitbox.OnHitExact(headshotDamage);
                }
                else
                {
                    hitbox.OnHit(damage);
                }
            }
            else
            {
                EnemyHealth enemyHealth = other.GetComponentInParent<EnemyHealth>();
                if (enemyHealth != null)
                {
                    enemyHealth.TakeDamage(damage);
                }
            }
        }
        else
        {
            if (other.gameObject.layer == enemyLayer || other.GetComponentInParent<EnemyHealth>() != null)
                return false;

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
            }
        }

        hasHit = true;
        Destroy(gameObject);
        return true;
    }
}
