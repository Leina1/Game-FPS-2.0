using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class BossController : EnemyAI
{
    public static readonly List<BossController> ActiveBosses = new List<BossController>();

    [Header("Boss Burst Fire")]
    public int burstCount = 5;
    public float burstInterval = 0.09f;
    public float burstCooldown = 0.35f;

    [Header("Boss Strafe & Armor")]
    public float strafeSpeed = 3.5f;
    public float strafeChangeInterval = 2f;
    [Range(0f, 0.2f)]
    public float armorDamageReduction = 0f;

    [Header("Boss Long-Range & Tactical AI")]
    public float visionRange = 65f;
    public float combatAttackRange = 55f;
    public float effectiveMinDistance = 12f;
    public float effectiveMaxDistance = 22f;
    public float allyAlertRadius = 20f;
    public float strafeChangeMinInterval = 1.5f;
    public float strafeChangeMaxInterval = 3.0f;

    [Header("Initial Scatter Formation")]
    public float scatterDuration = 3.0f;
    private bool isScattering = false;
    private float scatterTimer = 0f;
    private Vector3 scatterTarget;
    private int customAvoidancePriority = -1;

    private float strafeDirSign = 1f;
    private float strafeSwitchTimer = 0f;

    void OnEnable()
    {
        if (!ActiveBosses.Contains(this))
        {
            ActiveBosses.Add(this);
        }
    }

    void OnDisable()
    {
        ActiveBosses.Remove(this);
    }

    protected override void Awake()
    {
        base.Awake();
        IgnorePlayerEnemyCollision();
    }

    protected override void Start()
    {
        detectionRange = Mathf.Max(detectionRange, visionRange);
        attackRange = Mathf.Max(attackRange, combatAttackRange);
        chaseStopDistance = Mathf.Max(chaseStopDistance, effectiveMinDistance);

        base.Start();

        // Keep Boss strictly upright (lock X and Z rotation)
        Vector3 e = transform.eulerAngles;
        transform.rotation = Quaternion.Euler(0f, e.y, 0f);
        if (TryGetComponent(out Rigidbody rb))
        {
            rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        if (health != null)
        {
            health.damageReduction = Mathf.Clamp(armorDamageReduction, 0f, 0.2f);
            health.OnHit += OnHit;
        }

        ConfigureHitboxes();
        strafeDirSign = Random.value > 0.5f ? 1f : -1f;
        strafeSwitchTimer = Random.Range(strafeChangeMinInterval, strafeChangeMaxInterval);

        if (customAvoidancePriority >= 0 && agent != null)
        {
            agent.avoidancePriority = customAvoidancePriority;
        }

        if (isScattering && agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.speed = chaseSpeed;
            agent.stoppingDistance = 0.6f;
            agent.isStopped = false;
            agent.SetDestination(scatterTarget);
        }
    }

    protected override void OnDestroy()
    {
        if (health != null)
        {
            health.OnHit -= OnHit;
        }
        base.OnDestroy();
    }

    public void OnHit(Vector3 attackerPosition)
    {
        if (currentState == AIState.Dead || (health != null && health.IsDead))
            return;

        isScattering = false;
        if (playerTarget == null) FindPlayer();

        Vector3 targetPos = playerTarget != null ? playerTarget.position : attackerPosition;
        lastKnownPlayerPos = targetPos;
        timeSinceSeen = 0f;
        cachedLOS = HasLineOfSight();

        float dist = Vector3.Distance(transform.position, targetPos);
        if (cachedLOS && dist <= attackRange)
        {
            FaceTarget(targetPos);
            if (currentState != AIState.Attack)
            {
                EnterAttack();
            }
            if (!isFiringBurst && weapon != null)
            {
                StartCoroutine(CombatBurstRoutine());
            }
        }
        else
        {
            isRepositioning = false;
            if (currentState != AIState.Chase)
            {
                EnterChase();
            }
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                SetDestinationSafe(targetPos);
            }
        }

        AlertNearbyAllies(targetPos);
    }

    private void AlertNearbyAllies(Vector3 targetPos)
    {
        float radiusSq = allyAlertRadius * allyAlertRadius;
        for (int i = ActiveBosses.Count - 1; i >= 0; i--)
        {
            BossController ally = ActiveBosses[i];
            if (ally == null || ally == this) continue;
            if (ally.currentState == AIState.Dead || (ally.health != null && ally.health.IsDead)) continue;

            if ((ally.transform.position - transform.position).sqrMagnitude <= radiusSq)
            {
                ally.OnAllyAlerted(targetPos);
            }
        }
    }

    public void OnAllyAlerted(Vector3 targetPos)
    {
        if (currentState == AIState.Dead || (health != null && health.IsDead))
            return;

        isScattering = false;
        lastKnownPlayerPos = targetPos;
        timeSinceSeen = 0f;

        if (currentState == AIState.Patrol || currentState == AIState.Search)
        {
            EnterChase();
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                SetDestinationSafe(targetPos);
            }
        }
    }

    protected override void HandleDamaged()
    {
        // Handled with full attacker awareness in OnHit(Vector3)
    }

    private void ConfigureHitboxes()
    {
        foreach (Hitbox hb in GetComponentsInChildren<Hitbox>(true))
        {
            if (hb == null) continue;
            hb.enemyHealth = health;

            if (hb.name.Contains("Head"))
            {
                hb.damageMultiplier = 2.0f;
                if (hb.TryGetComponent(out SphereCollider sc))
                {
                    sc.radius = Mathf.Max(sc.radius, 0.24f);
                }
            }
            else if (hb.name.Contains("Body"))
            {
                hb.damageMultiplier = 1.0f;
            }
        }
    }

    public void StartScatter(Vector3 destination, int avoidancePriority, float duration = 3.0f)
    {
        scatterTarget = destination;
        scatterDuration = duration;
        scatterTimer = duration;
        isScattering = true;
        customAvoidancePriority = avoidancePriority;

        if (agent != null)
        {
            agent.avoidancePriority = avoidancePriority;
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.speed = chaseSpeed;
                agent.stoppingDistance = 0.6f;
                agent.isStopped = false;
                agent.SetDestination(scatterTarget);
            }
        }
    }

    protected override void Update()
    {
        if (isScattering)
        {
            if (currentState == AIState.Dead || (health != null && health.IsDead))
            {
                isScattering = false;
                base.Update();
                return;
            }

            scatterTimer -= Time.deltaTime;

            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled && agent != null && agent.enabled)
            {
                animator.SetFloat("Speed", agent.velocity.magnitude, animatorDamp, Time.deltaTime);
            }

            RotateAlongVelocity();

            bool reached = agent != null && agent.enabled && agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= 0.9f;
            if (reached || scatterTimer <= 0f)
            {
                isScattering = false;
                if (alwaysSeekPlayer && playerTarget != null)
                    EnterChase();
                else
                    EnterPatrol();
            }
            return;
        }

        base.Update();
    }

    protected override void UpdateAttack()
    {
        if (playerTarget == null)
        {
            EnterPatrol();
            return;
        }

        float dist = Vector3.Distance(transform.position, playerTarget.position);
        bool hasLOS = cachedLOS;

        if (hasLOS)
        {
            attackLostSightTimer = 0f;
            lastKnownPlayerPos = playerTarget.position;
        }
        else
        {
            attackLostSightTimer += Time.deltaTime;
        }

        FaceTarget(playerTarget.position);

        // Tactical strafe + advance toward effective combat range (12m-22m)
        strafeSwitchTimer -= Time.deltaTime;
        if (strafeSwitchTimer <= 0f)
        {
            strafeDirSign = -strafeDirSign;
            strafeSwitchTimer = Random.Range(strafeChangeMinInterval, strafeChangeMaxInterval);
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;

            Vector3 toPlayer = playerTarget.position - transform.position;
            toPlayer.y = 0f;
            Vector3 forwardDir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : transform.forward;
            Vector3 rightDir = Vector3.Cross(Vector3.up, forwardDir);

            Vector3 moveVec = rightDir * strafeDirSign;
            if (dist > effectiveMaxDistance)
            {
                moveVec = (moveVec * 0.7f + forwardDir * 0.7f).normalized;
            }
            else if (dist < effectiveMinDistance * 0.75f)
            {
                moveVec = (moveVec * 0.75f - forwardDir * 0.55f).normalized;
            }

            Vector3 delta = moveVec * (strafeSpeed * Time.deltaTime);
            agent.Move(delta);

            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
            {
                animator.SetFloat("Speed", strafeSpeed, animatorDamp, Time.deltaTime);
            }
        }

        if (hasLOS && !isFiringBurst && weapon != null)
        {
            StartCoroutine(CombatBurstRoutine());
        }

        if (!isFiringBurst && (dist > attackRange * 1.15f || attackLostSightTimer > attackLoseSightDelay))
        {
            EnterChase();
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
            }
        }
    }

    protected virtual void LateUpdate()
    {
        if (currentState == AIState.Dead || (health != null && health.IsDead))
            return;

        Vector3 e = transform.eulerAngles;
        if (Mathf.Abs(Mathf.DeltaAngle(0f, e.x)) > 0.01f || Mathf.Abs(Mathf.DeltaAngle(0f, e.z)) > 0.01f)
        {
            transform.rotation = Quaternion.Euler(0f, e.y, 0f);
        }
    }

    protected override int GetBurstCount() => Mathf.Max(1, burstCount);
    protected override float GetBurstInterval() => Mathf.Max(0.04f, burstInterval);
    protected override float GetPostBurstDelay() => Mathf.Max(0f, burstCooldown);
}
