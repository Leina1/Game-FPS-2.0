using UnityEngine;

public class BossController : EnemyAI
{
    [Header("Boss Burst Fire")]
    public int burstCount = 5;
    public float burstInterval = 0.09f;
    public float burstCooldown = 0.35f;

    [Header("Boss Strafe & Armor")]
    public float strafeSpeed = 3.5f;
    public float strafeChangeInterval = 2f;
    [Range(0f, 0.2f)]
    public float armorDamageReduction = 0.2f;

    protected override void Awake()
    {
        base.Awake();
        IgnorePlayerEnemyCollision();
    }

    protected override void Start()
    {
        base.Start();

        if (health != null)
        {
            health.damageReduction = Mathf.Clamp(armorDamageReduction, 0f, 0.2f);
        }
    }

    protected override int GetBurstCount() => Mathf.Max(1, burstCount);
    protected override float GetBurstInterval() => Mathf.Max(0.04f, burstInterval);
    protected override float GetPostBurstDelay() => Mathf.Max(0f, burstCooldown);
}
