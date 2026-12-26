using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public enum AIState
    {
        Patrol,
        Chase,
        Attack,
        Dead,
        Search
    }

    [Header("Detection & Combat")]
    public float detectionRange = 28f;
    public float attackRange = 14f;
    public float viewAngle = 120f;
    public float rotationSpeed = 8f;
    public Transform eyePoint;
    public LayerMask obstacleMask = ~0;
    public float minPlayerDistance = 1.5f;
    public bool alwaysSeekPlayer = true;

    [Header("Speed (m/s)")]
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 3f;

    [Header("Movement Smoothness")]
    public float acceleration = 10f;
    public float agentAngularSpeed = 240f;
    [Tooltip("Thời gian làm mượt tham số Speed của Animator")]
    public float animatorDamp = 0.15f;
    [Tooltip("Cập nhật đường đi tới player mỗi X giây (đỡ giật)")]
    public float repathInterval = 0.25f;
    [Tooltip("Kiểm tra tầm nhìn mỗi X giây (đỡ tốn CPU)")]
    public float sightCheckInterval = 0.1f;

    [Header("Patrol")]
    public float patrolRadius = 8f;
    public float patrolWaitTime = 2f;
    public float patrolStopDistance = 0.5f;
    public Transform[] waypoints;

    [Header("Chase")]
    [Tooltip("Khoảng cách dừng khi đã thấy player (để bắn)")]
    public float chaseStopDistance = 8f;
    [Tooltip("Khoảng cách dừng khi chưa thấy player (đi vòng tìm đường)")]
    public float chaseBlockedStopDistance = 1f;
    [Tooltip("Mất dấu player quá thời gian này thì bỏ cuộc, quay lại patrol")]
    public float memoryTime = 8f;

    [Header("Search (sau khi mất dấu)")]
    public float searchDuration = 4f;

    [Header("Attack")]
    [Tooltip("Mất tầm nhìn quá thời gian này mới thôi bắn và đuổi tiếp (tránh chuyển state liên tục)")]
    public float attackLoseSightDelay = 0.6f;
    [SerializeField] protected float aimYawOffset = 40f;
    public int combatBurstCount = 3;
    public float combatBurstInterval = 0.14f;
    public float repositionMinDist = 2.5f;
    public float repositionMaxDist = 4.5f;

    [Header("Obstacle Sensors")]
    public float sensorDistance = 1.6f;
    public float sensorAvoidStrength = 2.5f;

    [Header("NavMesh")]
    public float navMeshSearchRadius = 50f;

    protected NavMeshAgent agent;
    protected EnemyHealth health;
    protected EnemyWeapon weapon;
    protected Animator animator;
    protected Transform playerTarget;
    protected AIState currentState = AIState.Patrol;

    private Vector3 originPosition;
    private int currentWaypointIndex = 0;
    private float patrolWaitTimer = 0f;

    // Sensing cache
    private float sightTimer = 0f;
    protected bool cachedLOS = false;

    // Chase / search memory
    protected Vector3 lastKnownPlayerPos;
    protected float timeSinceSeen = 0f;
    protected float repathTimer = 0f;
    private float searchTimer = 0f;
    protected float attackLostSightTimer = 0f;

    // Stuck detection
    private float stuckTimer = 0f;

    // Combat burst & reposition state
    protected bool isFiringBurst = false;
    protected bool isRepositioning = false;
    private float repositionTimer = 0f;

    protected static void IgnorePlayerEnemyCollision()
    {
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer >= 0 && enemyLayer >= 0)
        {
            Physics.IgnoreLayerCollision(playerLayer, enemyLayer, true);
        }
    }

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        IgnorePlayerEnemyCollision();
    }

    protected virtual void Start()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        health = GetComponent<EnemyHealth>();
        weapon = GetComponent<EnemyWeapon>();
        animator = GetComponentInChildren<Animator>();
        originPosition = transform.position;

        if (agent == null)
        {
            Debug.LogError($"{name}: thiếu NavMeshAgent!", this);
            return;
        }

        // Root motion sẽ kéo model đi lệch/xuyên tường so với agent
        if (animator != null)
        {
            animator.applyRootMotion = false;
        }

        Vector3 s = transform.lossyScale;
        if (s.x < 0.1f || s.x > 10f)
        {
            Debug.LogWarning($"{name}: scale = {s}. NavMeshAgent nên nằm trên object cha có scale (1,1,1), model để làm con.", this);
        }

        ConfigureAgent();
        EnsureOnNavMesh();
        FindPlayer();

        if (health != null)
        {
            health.OnDeath += HandleDeath;
            health.OnDamaged += HandleDamaged;
        }

        if (alwaysSeekPlayer && playerTarget != null)
        {
            EnterChase();
        }
        else if (agent.isOnNavMesh)
        {
            if (waypoints != null && waypoints.Length > 0 && waypoints[0] != null)
                agent.SetDestination(waypoints[0].position);
            else
                MoveToNextPatrolPoint();
        }
    }

    protected virtual void ConfigureAgent()
    {
        agent.speed = patrolSpeed;
        agent.acceleration = acceleration;
        agent.angularSpeed = agentAngularSpeed;
        agent.stoppingDistance = patrolStopDistance;
        agent.autoBraking = true;
        agent.autoRepath = true;
        agent.updateRotation = false;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
    }

    protected virtual void OnDestroy()
    {
        if (health != null)
        {
            health.OnDeath -= HandleDeath;
            health.OnDamaged -= HandleDamaged;
        }
    }

    protected virtual void Update()
    {
        if (currentState == AIState.Dead || (health != null && health.IsDead))
            return;

        if (playerTarget == null)
        {
            FindPlayer();
        }

        if (agent != null && agent.enabled && !agent.isOnNavMesh)
        {
            if (!EnsureOnNavMesh())
                return;
        }

        UpdateSensing();
        UpdateAnimator();

        switch (currentState)
        {
            case AIState.Patrol:
                UpdatePatrol();
                break;
            case AIState.Chase:
                UpdateChase();
                break;
            case AIState.Attack:
                UpdateAttack();
                break;
            case AIState.Search:
                UpdateSearch();
                break;
        }
    }

    private void UpdateSensing()
    {
        sightTimer -= Time.deltaTime;
        if (sightTimer > 0f)
            return;

        sightTimer = sightCheckInterval;
        cachedLOS = playerTarget != null && HasLineOfSight();
    }

    private void UpdateAnimator()
    {
        if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled && agent != null && agent.enabled)
        {
            // Damping giúp animation chuyển đứng/đi/chạy mượt, không giật
            animator.SetFloat("Speed", agent.velocity.magnitude, animatorDamp, Time.deltaTime);
        }
    }

    // ---------------------------------------------------------------- NavMesh

    protected bool EnsureOnNavMesh()
    {
        if (agent == null) return false;
        if (agent.enabled && agent.isOnNavMesh) return true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, navMeshSearchRadius, NavMesh.AllAreas))
        {
            agent.enabled = false;
            transform.position = hit.position;
            agent.enabled = true;

            if (agent.isOnNavMesh)
                return true;
        }

        Debug.LogWarning($"{name}: không tìm thấy NavMesh gần đây. Hãy Bake lại NavMesh hoặc kiểm tra Agent Type.", this);
        return false;
    }

    /// <summary>Đặt đích đã được "hít" vào NavMesh, tránh đích nằm trong tường.</summary>
    protected bool SetDestinationSafe(Vector3 target)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;

        if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            return agent.SetDestination(hit.position);
        }

        return false;
    }

    private bool HasReachedDestination()
    {
        return !agent.pathPending &&
               (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.2f);
    }

    /// <summary>Phát hiện bị kẹt (có đường đi mà không nhúc nhích). Trả về true nếu bị kẹt.</summary>
    private bool CheckStuck()
    {
        if (agent.pathPending || !agent.hasPath || agent.isStopped ||
            agent.remainingDistance <= agent.stoppingDistance + 0.5f)
        {
            stuckTimer = 0f;
            return false;
        }

        if (agent.velocity.sqrMagnitude < 0.04f)
            stuckTimer += Time.deltaTime;
        else
            stuckTimer = 0f;

        if (stuckTimer > 1.5f)
        {
            stuckTimer = 0f;
            agent.ResetPath();
            return true;
        }

        return false;
    }

    // ---------------------------------------------------------------- Sensing

    protected void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTarget = playerObj.transform;
            IgnoreDirectCollidersWithPlayer(playerTarget);
            return;
        }

        PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null)
        {
            playerTarget = playerHealth.transform;
            IgnoreDirectCollidersWithPlayer(playerTarget);
        }
    }

    private void IgnoreDirectCollidersWithPlayer(Transform player)
    {
        if (player == null) return;
        Collider[] myCols = GetComponentsInChildren<Collider>(true);
        Collider[] playerCols = player.GetComponentsInChildren<Collider>(true);
        foreach (Collider ec in myCols)
        {
            foreach (Collider pc in playerCols)
            {
                if (ec != null && pc != null)
                {
                    Physics.IgnoreCollision(ec, pc, true);
                }
            }
        }
    }

    protected Vector3 GetEyePosition()
    {
        return eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.5f;
    }

    protected Vector3 GetPlayerTargetPoint()
    {
        return playerTarget.position + Vector3.up * 1.2f;
    }

    /// <summary>Thấy player: trong tầm, trong góc nhìn và không bị che (dùng kết quả raycast đã cache).</summary>
    protected bool CanSeePlayer()
    {
        if (playerTarget == null)
            return false;

        Vector3 eyePos = GetEyePosition();
        Vector3 targetPos = GetPlayerTargetPoint();
        Vector3 toPlayer = targetPos - eyePos;
        float distance = toPlayer.magnitude;

        if (distance > detectionRange)
            return false;

        Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z).normalized;
        if (flatDir != Vector3.zero && Vector3.Angle(transform.forward, flatDir) > viewAngle * 0.5f)
            return false;

        return cachedLOS;
    }

    /// <summary>Raycast thật sự (tốn hơn). Update() gọi hàm này định kỳ và lưu vào cachedLOS.</summary>
    protected virtual bool HasLineOfSight()
    {
        if (playerTarget == null)
            return false;

        Vector3 eyePos = GetEyePosition();
        Vector3 targetPos = GetPlayerTargetPoint();
        if (SmokeCloud.IsLineBlocked(eyePos, targetPos))
            return false;

        Vector3 dir = targetPos - eyePos;
        float dist = dir.magnitude;

        RaycastHit[] hits = Physics.RaycastAll(eyePos, dir.normalized, dist, obstacleMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            if (hit.transform == playerTarget || hit.transform.IsChildOf(playerTarget))
                return true;

            if (hit.collider.GetComponentInParent<PlayerHealth>() != null)
                return true;

            return false;
        }

        return true;
    }

    // ---------------------------------------------------------------- States

    protected virtual void UpdatePatrol()
    {
        if (CanSeePlayer() || (alwaysSeekPlayer && playerTarget != null))
        {
            EnterChase();
            return;
        }

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        agent.isStopped = false;
        agent.speed = patrolSpeed;
        agent.stoppingDistance = patrolStopDistance;

        RotateAlongVelocity();
        ApplyObstacleAvoidance();

        if (CheckStuck())
        {
            MoveToNextPatrolPoint();
            return;
        }

        if (HasReachedDestination())
        {
            patrolWaitTimer += Time.deltaTime;
            if (patrolWaitTimer >= patrolWaitTime)
            {
                patrolWaitTimer = 0f;
                MoveToNextPatrolPoint();
            }
        }
        else
        {
            patrolWaitTimer = 0f;
        }
    }

    protected void MoveToNextPatrolPoint()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        if (waypoints != null && waypoints.Length > 0)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
            if (waypoints[currentWaypointIndex] != null)
            {
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
            return;
        }

        for (int i = 0; i < 10; i++)
        {
            Vector3 randomPoint = originPosition + Random.insideUnitSphere * patrolRadius;
            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
            {
                if ((hit.position - transform.position).sqrMagnitude < 1f)
                    continue;

                // Chỉ nhận điểm đi tới được hoàn toàn (không đi nửa đường rồi kẹt)
                NavMeshPath path = new NavMeshPath();
                if (agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    agent.SetPath(path);
                    return;
                }
            }
        }
    }

    protected virtual void EnterChase()
    {
        currentState = AIState.Chase;
        timeSinceSeen = 0f;
        repathTimer = 0f;
        stuckTimer = 0f;

        if (playerTarget != null)
            lastKnownPlayerPos = playerTarget.position;
    }

    protected virtual void EnterPatrol()
    {
        currentState = AIState.Patrol;
        patrolWaitTimer = 0f;
        stuckTimer = 0f;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = patrolSpeed;
            agent.stoppingDistance = patrolStopDistance;
            MoveToNextPatrolPoint();
        }
    }

    protected virtual void UpdateChase()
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
            lastKnownPlayerPos = playerTarget.position;
            timeSinceSeen = 0f;
        }
        else
        {
            timeSinceSeen += Time.deltaTime;
        }

        if (dist <= attackRange && hasLOS)
        {
            EnterAttack();
            return;
        }

        if (!alwaysSeekPlayer && (dist > detectionRange * 1.5f || timeSinceSeen > memoryTime))
        {
            EnterPatrol();
            return;
        }

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        if (dist <= minPlayerDistance)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            if (hasLOS) EnterAttack();
            return;
        }

        agent.isStopped = false;
        agent.speed = chaseSpeed;
        agent.stoppingDistance = hasLOS ? Mathf.Max(chaseStopDistance, minPlayerDistance) : Mathf.Max(chaseBlockedStopDistance, minPlayerDistance);

        RotateAlongVelocity();
        ApplyObstacleAvoidance();

        // Khi bật alwaysSeekPlayer, luôn cập nhật vị trí thực của Player để tự chạy tới nếu ở xa
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            SetDestinationSafe((hasLOS || alwaysSeekPlayer) ? playerTarget.position : lastKnownPlayerPos);
        }

        if (CheckStuck())
        {
            repathTimer = 0f;
        }

        // Mất dấu và đã tới chỗ cuối cùng thấy player -> nhìn quanh tìm
        if (!alwaysSeekPlayer && !hasLOS && HasReachedDestination())
        {
            EnterSearch();
        }
    }

    protected virtual void HandleDamaged()
    {
        if (currentState == AIState.Dead || (health != null && health.IsDead))
            return;

        if (playerTarget == null)
        {
            FindPlayer();
        }
        if (playerTarget == null)
            return;

        lastKnownPlayerPos = playerTarget.position;
        timeSinceSeen = 0f;
        cachedLOS = HasLineOfSight();

        float dist = Vector3.Distance(transform.position, playerTarget.position);

        // Nếu đang trong tầm bắn và thấy Player -> quay ngay sang nhìn và bắn trả
        if (dist <= attackRange && cachedLOS)
        {
            Vector3 dir = playerTarget.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0f, aimYawOffset, 0f);
            }

            if (currentState != AIState.Attack)
            {
                EnterAttack();
            }
        }
        else
        {
            // Ở xa hoặc bị khuất -> lập tức chạy tới tìm và bắn Player
            isRepositioning = false;
            if (currentState != AIState.Chase)
            {
                EnterChase();
            }
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                SetDestinationSafe(playerTarget.position);
            }
        }
    }

    protected virtual void EnterSearch()
    {
        currentState = AIState.Search;
        searchTimer = 0f;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
    }

    protected virtual void UpdateSearch()
    {
        if (CanSeePlayer())
        {
            EnterChase();
            return;
        }

        searchTimer += Time.deltaTime;

        // Quay đầu nhìn qua lại
        transform.Rotate(0f, Mathf.Sin(Time.time * 1.5f) * 60f * Time.deltaTime, 0f);

        if (searchTimer >= searchDuration)
        {
            EnterPatrol();
        }
    }

    protected virtual void EnterAttack()
    {
        currentState = AIState.Attack;
        attackLostSightTimer = 0f;
        isRepositioning = false;
        isFiringBurst = false;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    protected virtual int GetBurstCount() => Mathf.Max(1, combatBurstCount);
    protected virtual float GetBurstInterval() => Mathf.Max(0.05f, combatBurstInterval);
    protected virtual float GetPostBurstDelay() => 0f;

    protected virtual void UpdateAttack()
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

        if (isRepositioning)
        {
            repositionTimer -= Time.deltaTime;

            if (dist <= minPlayerDistance || HasReachedDestination() || repositionTimer <= 0f || CheckStuck())
            {
                isRepositioning = false;
                if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                    agent.ResetPath();
                }
            }
            else
            {
                RotateAlongVelocity();
                ApplyObstacleAvoidance();
            }
            return;
        }

        // Stand completely still while aiming and firing burst
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        FaceTarget(playerTarget.position);

        if (hasLOS && !isFiringBurst && weapon != null)
        {
            StartCoroutine(CombatBurstRoutine());
        }

        // Only leave Attack when not mid-burst and player moved out of range or broke LOS
        if (!isFiringBurst && (dist > attackRange * 1.2f || attackLostSightTimer > attackLoseSightDelay))
        {
            EnterChase();

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
            }
        }
    }

    protected virtual IEnumerator CombatBurstRoutine()
    {
        isFiringBurst = true;

        int shots = GetBurstCount();
        float interval = GetBurstInterval();

        for (int i = 0; i < shots; i++)
        {
            if (currentState != AIState.Attack || (health != null && health.IsDead) || playerTarget == null)
                break;

            if (SmokeCloud.IsLineBlocked(GetEyePosition(), GetPlayerTargetPoint()))
                break;

            if (weapon != null)
            {
                weapon.Shoot(GetPlayerTargetPoint(), aimYawOffset);
            }

            yield return new WaitForSeconds(interval);
        }

        float postDelay = GetPostBurstDelay();
        if (postDelay > 0f)
        {
            yield return new WaitForSeconds(postDelay);
        }

        isFiringBurst = false;

        if (currentState == AIState.Attack && (health == null || !health.IsDead) && playerTarget != null)
        {
            TryStartTacticalReposition();
        }
    }

    protected bool TryStartTacticalReposition()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh || playerTarget == null)
            return false;

        Vector3 toPlayer = playerTarget.position - transform.position;
        toPlayer.y = 0f;
        float distToPlayer = toPlayer.magnitude;
        if (distToPlayer < 0.01f)
            return false;

        Vector3 forwardDir = toPlayer.normalized;
        float sideSign = Random.value > 0.5f ? 1f : -1f;

        for (int attempt = 0; attempt < 6; attempt++)
        {
            float currentSide = (attempt % 2 == 0) ? sideSign : -sideSign;
            float angleDeg = Random.Range(15f, 25f) * currentSide;
            float stepDist = Random.Range(repositionMinDist, repositionMaxDist);

            // 75% advance toward player + 25% slight lateral angle (15-25 deg)
            Vector3 angledDir = Quaternion.Euler(0f, angleDeg, 0f) * forwardDir;
            Vector3 moveDir = (forwardDir * 0.75f + angledDir * 0.25f).normalized;

            // If already close to player, limit forward step or sidestep to stay >= minPlayerDistance
            if (distToPlayer - stepDist < minPlayerDistance + 0.5f)
            {
                if (distToPlayer <= minPlayerDistance + 1.0f)
                {
                    moveDir = Quaternion.Euler(0f, 65f * currentSide, 0f) * forwardDir;
                }
                else
                {
                    stepDist = Mathf.Clamp(distToPlayer - (minPlayerDistance + 0.5f), 1.5f, repositionMaxDist);
                }
            }

            Vector3 candidate = transform.position + moveDir * stepDist;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
            {
                float candidateDistToPlayer = Vector3.Distance(
                    new Vector3(hit.position.x, playerTarget.position.y, hit.position.z),
                    playerTarget.position
                );
                if (candidateDistToPlayer < minPlayerDistance)
                    continue;

                // Ensure clear straight NavMesh segment so AI doesn't run into walls
                if (!NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas))
                {
                    isRepositioning = true;
                    repositionTimer = 3.5f;
                    agent.isStopped = false;
                    agent.speed = chaseSpeed;
                    agent.stoppingDistance = 0.35f;
                    agent.SetDestination(hit.position);
                    return true;
                }
            }
        }

        return false;
    }

    protected void RotateAlongVelocity()
    {
        if (agent == null || !agent.enabled || agent.isStopped)
            return;

        Vector3 vel = agent.velocity;
        vel.y = 0f;
        if (vel.sqrMagnitude > 0.04f)
        {
            Quaternion moveRot = Quaternion.LookRotation(vel.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, moveRot, rotationSpeed * Time.deltaTime);
        }
    }

    protected void ApplyObstacleAvoidance()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh || agent.isStopped)
            return;

        Vector3 vel = agent.velocity;
        vel.y = 0f;
        if (vel.sqrMagnitude < 0.04f)
            return;

        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 fwd = vel.normalized;
        Vector3 leftDir = Quaternion.Euler(0f, -30f, 0f) * fwd;
        Vector3 rightDir = Quaternion.Euler(0f, 30f, 0f) * fwd;

        bool hitCenter = RaycastObstacle(origin, fwd, sensorDistance);
        bool hitLeft = RaycastObstacle(origin, leftDir, sensorDistance);
        bool hitRight = RaycastObstacle(origin, rightDir, sensorDistance);

        float steer = 0f;
        if (hitLeft && !hitRight) steer = 1f;
        else if (hitRight && !hitLeft) steer = -1f;
        else if (hitCenter) steer = hitLeft ? 1f : -1f;

        if (Mathf.Abs(steer) > 0.01f)
        {
            Vector3 rightVec = Vector3.Cross(Vector3.up, fwd).normalized;
            agent.Move(rightVec * (steer * sensorAvoidStrength * Time.deltaTime));
        }
    }

    private bool RaycastObstacle(Vector3 origin, Vector3 dir, float dist)
    {
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, dist, obstacleMask, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (h.transform == transform || h.transform.IsChildOf(transform))
                continue;
            if (h.transform.CompareTag("Player") || h.collider.GetComponentInParent<PlayerHealth>() != null)
                continue;
            return true;
        }
        return false;
    }

    protected virtual void FaceTarget(Vector3 targetPos)
    {
        Vector3 direction = targetPos - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(direction.normalized) * Quaternion.Euler(0f, aimYawOffset, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    protected virtual void HandleDeath()
    {
        StopAllCoroutines();
        isFiringBurst = false;
        isRepositioning = false;
        currentState = AIState.Dead;

        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }
            agent.enabled = false;
        }

        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }
    }
}
