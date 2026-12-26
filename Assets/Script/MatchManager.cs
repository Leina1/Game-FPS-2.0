using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }

    [Header("Boss Spawning")]
    public GameObject bossPrefab;
    public Vector3 bossSpawnCenter = new Vector3(26.82f, -3f, -46.79f);
    public float spawnMinRadius = 3f;
    public float spawnMaxRadius = 7f;
    public float scatterMinDist = 5f;
    public float scatterMaxDist = 10f;
    public float scatterDuration = 3.0f;
    public float roundTransitionDelay = 2.0f;

    [Header("Economy & Buy Phase")]
    [SerializeField] private int startingMoney = 2000;
    [SerializeField] private int bossKillReward = 200;
    [SerializeField] private int roundWinReward = 1000;
    [SerializeField] private int roundLoseReward = 500;
    [SerializeField] private float buyPhaseDuration = 10f;
    [SerializeField] private float buyZoneRadius = 7.5f;
    [SerializeField] private float buyZoneWallHeight = 5f;

    // Match state
    private int playerWins = 0;
    private int bossWins = 0;
    private int currentRound = 1;
    private bool isRoundTransition = false;
    private bool isMatchOver = false;
    private bool isPaused = false;

    // Economy & Buy Phase state
    private int currentMoney = 0;
    private float buyTimeRemaining = 0f;

    public int CurrentMoney => currentMoney;
    public float BuyTimeRemaining => buyTimeRemaining;
    public bool IsBuyPhaseActive => GameMatchConfig.IsTrainingMode || (!isRoundTransition && !isMatchOver && buyTimeRemaining > 0f);
    public bool IsInMenu => false;

    public event Action<int> OnMoneyChanged;

    // Player references & initial spawn
    private PlayerHealth playerHealth;
    private PlayerMovement playerMovement;
    private PlayerLook playerLook;
    private PlayerShooting playerShooting;
    private WeaponManager weaponManager;
    private WeaponShopUI weaponShopUI;
    private Rigidbody playerRb;
    private Vector3 playerSpawnPos;
    private Quaternion playerSpawnRot;

    private readonly List<EnemyHealth> activeBosses = new List<EnemyHealth>();

    private Transform droppedWeaponsContainer;
    private GameObject buyZoneBarrier;

    // UI Elements
    private GameObject scoreHudPanel;
    private GameObject roundBannerPanel;
    private GameObject pauseMenuPanel;
    private GameObject matchEndPanel;
    private GameObject trainingDamagePanel;

    private Text scoreText;
    private Text buyStatusText;
    private Text bigCountdownText;
    private Text roundBannerText;
    private Text matchEndTitleText;
    private Text matchEndScoreText;
    private Text trainingDamageText;
    private Text trainingLastHitText;

    private float totalTrainingDamage = 0f;
    private float lastTrainingHitDamage = 0f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CachePlayerReferences();
        EnsureEventSystem();
        EnsureDroppedContainer();
        BuildBuyZoneBarrier();
        BuildUI();
    }

    private void EnsureDroppedContainer()
    {
        if (droppedWeaponsContainer == null)
        {
            GameObject container = new GameObject("DroppedWeaponsContainer");
            droppedWeaponsContainer = container.transform;
        }
    }

    public static void RegisterDroppedWeapon(GameObject dropped)
    {
        if (Instance == null || dropped == null) return;
        Instance.EnsureDroppedContainer();
        dropped.transform.SetParent(Instance.droppedWeaponsContainer, true);
    }

    private void ClearDroppedWeapons()
    {
        if (droppedWeaponsContainer == null) return;
        for (int i = droppedWeaponsContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = droppedWeaponsContainer.GetChild(i);
            if (child != null)
            {
                Destroy(child.gameObject);
            }
        }
    }

    void Start()
    {
        StartMatch();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!isRoundTransition && !isMatchOver)
            {
                if (weaponShopUI != null && (weaponShopUI.IsOpen || weaponShopUI.ClosedByEscThisFrame))
                {
                    // Priority 1: ESC only closes Armory
                }
                else
                {
                    TogglePauseMenu();
                }
            }
        }

        if (isPaused || isRoundTransition || isMatchOver) return;

        if (GameMatchConfig.IsTrainingMode)
        {
            if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            {
                if (weaponManager == null || (weaponManager.CurrentSlot != 3 && weaponManager.CurrentSlot != 4))
                {
                    totalTrainingDamage = 0f;
                    lastTrainingHitDamage = 0f;
                    UpdateTrainingDamageHUD();
                }
            }
            return;
        }

        if (buyTimeRemaining > 0f)
        {
            buyTimeRemaining = Mathf.Max(0f, buyTimeRemaining - Time.deltaTime);
            UpdateBuyStatusHUD();

            if (buyTimeRemaining <= 0f)
            {
                if (buyZoneBarrier != null) buyZoneBarrier.SetActive(false);
                if (weaponShopUI != null && weaponShopUI.IsOpen)
                {
                    weaponShopUI.SetShopOpen(false);
                }
            }
        }
    }

    void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDeath -= HandlePlayerDeath;
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void CachePlayerReferences()
    {
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null)
        {
            playerSpawnPos = playerHealth.transform.position;
            playerSpawnRot = playerHealth.transform.rotation;
            playerMovement = playerHealth.GetComponent<PlayerMovement>();
            playerLook = playerHealth.GetComponent<PlayerLook>();
            playerShooting = playerHealth.GetComponent<PlayerShooting>();
            weaponManager = playerHealth.GetComponent<WeaponManager>();
            playerRb = playerHealth.GetComponent<Rigidbody>();
            playerHealth.OnDeath += HandlePlayerDeath;
        }
        weaponShopUI = FindFirstObjectByType<WeaponShopUI>();
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
    }

    private void SetPlayerControlsEnabled(bool enabled)
    {
        if (playerMovement != null) playerMovement.enabled = enabled;
        if (playerLook != null) playerLook.enabled = enabled;
        if (playerShooting != null) playerShooting.enabled = enabled;
        if (weaponShopUI != null)
        {
            if (!enabled) weaponShopUI.SetShopOpen(false);
            weaponShopUI.enabled = enabled;
        }
        if (CrosshairUI.Instance != null)
        {
            CrosshairUI.Instance.gameObject.SetActive(enabled);
        }
    }

    public void StartMatch()
    {
        StopAllCoroutines();
        playerWins = 0;
        bossWins = 0;
        currentRound = 1;
        isPaused = false;
        isMatchOver = false;
        isRoundTransition = false;

        currentMoney = GameMatchConfig.IsTrainingMode ? 999999 : startingMoney;
        OnMoneyChanged?.Invoke(currentMoney);

        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (matchEndPanel != null) matchEndPanel.SetActive(false);
        if (roundBannerPanel != null) roundBannerPanel.SetActive(false);
        if (scoreHudPanel != null) scoreHudPanel.SetActive(true);
        if (trainingDamagePanel != null) trainingDamagePanel.SetActive(GameMatchConfig.IsTrainingMode);

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (GameMatchConfig.IsTrainingMode)
        {
            StartTrainingMode();
        }
        else
        {
            BeginRound();
        }
    }

    private void StartTrainingMode()
    {
        totalTrainingDamage = 0f;
        lastTrainingHitDamage = 0f;
        if (buyZoneBarrier != null) buyZoneBarrier.SetActive(false);
        if (bigCountdownText != null) bigCountdownText.gameObject.SetActive(false);
        if (weaponShopUI != null) weaponShopUI.OnNewRoundStarted();

        ResetPlayerForRound();
        ClearDroppedWeapons();
        ClearSpawnedBosses();
        SpawnTrainingDummy();

        if (scoreText != null)
        {
            scoreText.text = "PHÒNG TẬP   |   [B] MUA SÚNG TỰ DO   |   [ESC] MENU";
        }
        if (buyStatusText != null)
        {
            buyStatusText.text = "TIỀN VÔ HẠN   •   BẮN BOSS ĐỂ TEST DAME";
            buyStatusText.color = new Color(0.28f, 0.94f, 0.48f, 1f);
        }
        UpdateTrainingDamageHUD();
    }

    private void SpawnTrainingDummy()
    {
        if (bossPrefab == null)
        {
            Debug.LogError("MatchManager: Chưa gán bossPrefab (Boss_GIGN.prefab)!");
            return;
        }

        Vector3 forward = playerSpawnRot * Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();

        Vector3 desiredPos = new Vector3(playerSpawnPos.x, -3f, playerSpawnPos.z) + forward * 10f;
        if (NavMesh.SamplePosition(desiredPos, out NavMeshHit hit, 8f, NavMesh.AllAreas))
        {
            desiredPos = hit.position;
        }

        Vector3 lookToPlayer = playerSpawnPos - desiredPos;
        lookToPlayer.y = 0f;
        Quaternion dummyRot = lookToPlayer.sqrMagnitude > 0.001f ? Quaternion.LookRotation(lookToPlayer.normalized) : Quaternion.identity;

        GameObject dummy = Instantiate(bossPrefab, desiredPos, dummyRot);
        dummy.name = "TrainingDummy_Boss";

        if (dummy.TryGetComponent(out BossController bc)) bc.enabled = false;
        if (dummy.TryGetComponent(out EnemyWeapon ew)) ew.enabled = false;
        if (dummy.TryGetComponent(out NavMeshAgent agent)) agent.enabled = false;
        Animator anim = dummy.GetComponentInChildren<Animator>(true);
        if (anim != null) anim.enabled = false; // Default T-pose (arms out)

        if (dummy.TryGetComponent(out EnemyHealth eh))
        {
            eh.maxHealth = 999999f;
            eh.damageReduction = 0f;
            eh.OnDamageTaken += HandleTrainingDamage;
            activeBosses.Add(eh);

            foreach (Hitbox hb in dummy.GetComponentsInChildren<Hitbox>(true))
            {
                if (hb == null) continue;
                hb.enemyHealth = eh;
                if (hb.name.Contains("Head"))
                {
                    hb.damageMultiplier = 2.0f;
                    if (hb.TryGetComponent(out SphereCollider sc)) sc.radius = Mathf.Max(sc.radius, 0.24f);
                }
                else if (hb.name.Contains("Body"))
                {
                    hb.damageMultiplier = 1.0f;
                }
            }
        }
    }

    private void HandleTrainingDamage(float dmg)
    {
        totalTrainingDamage += dmg;
        lastTrainingHitDamage = dmg;
        UpdateTrainingDamageHUD();
    }

    private void UpdateTrainingDamageHUD()
    {
        if (trainingDamageText != null)
        {
            trainingDamageText.text = $"TỔNG DAME: {Mathf.RoundToInt(totalTrainingDamage)}";
        }
        if (trainingLastHitText != null)
        {
            trainingLastHitText.text = $"Phát vừa bắn: {Mathf.RoundToInt(lastTrainingHitDamage)}   |   [Q] Reset";
        }
    }

    public void TogglePauseMenu()
    {
        SetPaused(!isPaused);
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(isPaused);

        Time.timeScale = isPaused ? 0f : 1f;
        SetPlayerControlsEnabled(!isPaused);
        Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isPaused;
    }

    public void SurrenderMatch()
    {
        isPaused = false;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        Time.timeScale = 1f;
        ShowMatchEnd(playerWonMatch: false, surrendered: true);
    }

    public void AddMoney(int amount)
    {
        if (amount == 0) return;
        currentMoney = Mathf.Max(0, currentMoney + amount);
        OnMoneyChanged?.Invoke(currentMoney);
        UpdateBuyStatusHUD();
    }

    public bool CanAfford(int cost)
    {
        if (GameMatchConfig.IsTrainingMode) return true;
        return currentMoney >= cost;
    }

    public bool TrySpendMoney(int cost)
    {
        if (GameMatchConfig.IsTrainingMode) return true;
        if (currentMoney < cost) return false;
        currentMoney -= cost;
        OnMoneyChanged?.Invoke(currentMoney);
        UpdateBuyStatusHUD();
        return true;
    }

    public void RefundMoney(int amount)
    {
        if (amount <= 0) return;
        AddMoney(amount);
    }

    public void ReturnToMainMenu()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }

    private void BeginRound()
    {
        isRoundTransition = false;
        buyTimeRemaining = buyPhaseDuration;
        if (buyZoneBarrier != null) buyZoneBarrier.SetActive(true);
        if (weaponShopUI != null) weaponShopUI.OnNewRoundStarted();
        ResetPlayerForRound();
        ClearDroppedWeapons();
        ClearSpawnedBosses();
        SpawnBossSquad();
        UpdateScoreHUD();
        UpdateBuyStatusHUD();
    }

    private void ResetPlayerForRound()
    {
        if (playerHealth == null) return;

        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

        playerHealth.transform.SetPositionAndRotation(playerSpawnPos, playerSpawnRot);
        playerHealth.ResetHealth();

        SniperScope scope = playerHealth.GetComponentInChildren<SniperScope>();
        if (scope != null) scope.ExitScope();

        SetPlayerControlsEnabled(true);
    }

    private void ClearSpawnedBosses()
    {
        for (int i = activeBosses.Count - 1; i >= 0; i--)
        {
            if (activeBosses[i] != null)
            {
                Destroy(activeBosses[i].gameObject);
            }
        }
        activeBosses.Clear();
    }

    private void SpawnBossSquad()
    {
        if (bossPrefab == null)
        {
            Debug.LogError("MatchManager: Chưa gán bossPrefab (Boss_GIGN.prefab)!");
            return;
        }

        float bossMaxHp = GameMatchConfig.GetBossMaxHealth();
        int count = Mathf.Clamp(GameMatchConfig.SelectedBossCount, 1, 10);

        for (int i = 0; i < count; i++)
        {
            float baseAngle = (360f / count) * i;
            float angleDeg = baseAngle + UnityEngine.Random.Range(-18f, 18f);
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));

            float spawnDist = UnityEngine.Random.Range(spawnMinRadius, spawnMaxRadius);
            Vector3 rawSpawn = bossSpawnCenter + dir * spawnDist;
            Vector3 finalSpawn = rawSpawn;
            if (NavMesh.SamplePosition(rawSpawn, out NavMeshHit spawnHit, 6f, NavMesh.AllAreas))
            {
                finalSpawn = spawnHit.position;
            }

            GameObject bossObj = Instantiate(bossPrefab, finalSpawn, Quaternion.LookRotation(-dir));
            bossObj.name = $"Boss_GIGN_{i + 1}";

            if (bossObj.TryGetComponent(out EnemyHealth eh))
            {
                eh.maxHealth = bossMaxHp;
                eh.OnDeath += () => HandleBossDeath(eh);
                activeBosses.Add(eh);
            }

            if (bossObj.TryGetComponent(out BossController bc))
            {
                float scatterDist = UnityEngine.Random.Range(scatterMinDist, scatterMaxDist);
                Vector3 rawScatter = bossSpawnCenter + dir * scatterDist;
                Vector3 finalScatter = rawScatter;
                if (NavMesh.SamplePosition(rawScatter, out NavMeshHit scatterHit, 6f, NavMesh.AllAreas))
                {
                    finalScatter = scatterHit.position;
                }

                int priority = 20 + (i * 10);
                bc.StartScatter(finalScatter, priority, scatterDuration);
            }
        }
    }

    private void HandlePlayerDeath()
    {
        if (isRoundTransition || isMatchOver) return;
        if (weaponManager != null)
        {
            weaponManager.RemovePrimaryWithoutDrop();
        }
        bossWins++;
        StartCoroutine(RoundEndRoutine(playerWonRound: false));
    }

    private void HandleBossDeath(EnemyHealth deadBoss)
    {
        if (isRoundTransition || isMatchOver) return;

        AddMoney(bossKillReward);

        int aliveCount = CountAliveBosses();
        UpdateScoreHUD();

        if (aliveCount <= 0)
        {
            playerWins++;
            StartCoroutine(RoundEndRoutine(playerWonRound: true));
        }
    }

    private int CountAliveBosses()
    {
        int alive = 0;
        for (int i = 0; i < activeBosses.Count; i++)
        {
            if (activeBosses[i] != null && !activeBosses[i].IsDead)
            {
                alive++;
            }
        }
        return alive;
    }

    private IEnumerator RoundEndRoutine(bool playerWonRound)
    {
        isRoundTransition = true;
        buyTimeRemaining = 0f;
        if (buyZoneBarrier != null) buyZoneBarrier.SetActive(false);
        SetPlayerControlsEnabled(false);
        AddMoney(playerWonRound ? roundWinReward : roundLoseReward);
        UpdateScoreHUD();
        UpdateBuyStatusHUD();

        if (roundBannerPanel != null && roundBannerText != null)
        {
            roundBannerPanel.SetActive(true);
            roundBannerText.text = playerWonRound
                ? $"ROUND {currentRound} WIN!\nPLAYER SCORES"
                : $"ROUND {currentRound} LOST!\nBOSS SCORES";
            roundBannerText.color = playerWonRound
                ? new Color(0.25f, 0.92f, 0.45f, 1f)
                : new Color(0.95f, 0.30f, 0.28f, 1f);
        }

        yield return new WaitForSecondsRealtime(roundTransitionDelay);

        if (roundBannerPanel != null) roundBannerPanel.SetActive(false);

        int maxRounds = GameMatchConfig.SelectedMaxRounds;
        if (playerWins >= maxRounds || bossWins >= maxRounds)
        {
            ShowMatchEnd(playerWonMatch: playerWins >= maxRounds);
        }
        else
        {
            currentRound++;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            BeginRound();
        }
    }

    private void ShowMatchEnd(bool playerWonMatch, bool surrendered = false)
    {
        isMatchOver = true;
        isRoundTransition = false;
        isPaused = false;
        if (buyZoneBarrier != null) buyZoneBarrier.SetActive(false);
        ClearSpawnedBosses();
        Time.timeScale = 0f;
        SetPlayerControlsEnabled(false);

        if (matchEndPanel != null) matchEndPanel.SetActive(true);
        if (matchEndTitleText != null)
        {
            matchEndTitleText.text = playerWonMatch ? "YOU WIN!" : (surrendered ? "YOU LOSE! (ĐẦU HÀNG)" : "YOU LOSE!");
            matchEndTitleText.color = playerWonMatch
                ? new Color(0.96f, 0.78f, 0.26f, 1f)
                : new Color(0.95f, 0.28f, 0.25f, 1f);
        }
        if (matchEndScoreText != null)
        {
            matchEndScoreText.text = $"FINAL SCORE:  PLAYER {playerWins}  -  {bossWins} BOSS";
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void UpdateScoreHUD()
    {
        if (scoreText == null) return;
        int alive = CountAliveBosses();
        scoreText.text = $"ROUND {currentRound}   |   PLAYER  {playerWins}  -  {bossWins}  BOSS   |   ALIVE: {alive}";
        UpdateBuyStatusHUD();
    }

    private void UpdateBuyStatusHUD()
    {
        if (buyStatusText == null) return;
        if (IsBuyPhaseActive)
        {
            int secs = Mathf.CeilToInt(buyTimeRemaining);
            buyStatusText.text = $"${currentMoney}   •   [B] BUY PHASE: {secs}s";
            buyStatusText.color = secs <= 3
                ? new Color(1f, 0.42f, 0.22f, 1f)
                : new Color(0.28f, 0.94f, 0.48f, 1f);

            if (bigCountdownText != null)
            {
                bool showBig = secs <= 3 && secs > 0;
                bigCountdownText.gameObject.SetActive(showBig);
                if (showBig)
                {
                    bigCountdownText.text = $"{secs}";
                }
            }
        }
        else
        {
            buyStatusText.text = $"${currentMoney}   •   BUY PHASE ENDED";
            buyStatusText.color = new Color(0.96f, 0.78f, 0.26f, 1f);
            if (bigCountdownText != null) bigCountdownText.gameObject.SetActive(false);
        }
    }

    private void BuildBuyZoneBarrier()
    {
        buyZoneBarrier = new GameObject("BuyZoneBarrier");
        buyZoneBarrier.transform.position = new Vector3(playerSpawnPos.x, -3f, playerSpawnPos.z);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material barrierMat = new Material(shader);
        Color grayColor = new Color(0.55f, 0.58f, 0.62f, 0.28f);
        barrierMat.color = grayColor;
        if (barrierMat.HasProperty("_BaseColor")) barrierMat.SetColor("_BaseColor", grayColor);
        if (barrierMat.HasProperty("_Surface")) barrierMat.SetFloat("_Surface", 1f);
        if (barrierMat.HasProperty("_Blend")) barrierMat.SetFloat("_Blend", 0f);
        barrierMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        barrierMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        barrierMat.SetInt("_ZWrite", 0);
        barrierMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        barrierMat.renderQueue = 3000;

        float thickness = 0.25f;
        float span = buyZoneRadius * 2f + thickness;
        float halfH = buyZoneWallHeight * 0.5f - 0.5f;

        CreateBarrierWall("Wall_North", new Vector3(0f, halfH, buyZoneRadius), new Vector3(span, buyZoneWallHeight, thickness), barrierMat);
        CreateBarrierWall("Wall_South", new Vector3(0f, halfH, -buyZoneRadius), new Vector3(span, buyZoneWallHeight, thickness), barrierMat);
        CreateBarrierWall("Wall_East", new Vector3(buyZoneRadius, halfH, 0f), new Vector3(thickness, buyZoneWallHeight, span), barrierMat);
        CreateBarrierWall("Wall_West", new Vector3(-buyZoneRadius, halfH, 0f), new Vector3(thickness, buyZoneWallHeight, span), barrierMat);

        buyZoneBarrier.SetActive(false);
    }

    private void CreateBarrierWall(string wallName, Vector3 localPos, Vector3 size, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = wallName;
        wall.transform.SetParent(buyZoneBarrier.transform, false);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = size;
        if (wall.TryGetComponent(out MeshRenderer mr))
        {
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private void BuildUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasObj = new GameObject("MatchManager_Canvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        BuildScoreHUD(canvasObj.transform, font);
        BuildTrainingDamageHUD(canvasObj.transform, font);
        BuildRoundBanner(canvasObj.transform, font);
        BuildPauseMenu(canvasObj.transform, font);
        BuildMatchEndPanel(canvasObj.transform, font);
    }

    private void BuildTrainingDamageHUD(Transform root, Font font)
    {
        trainingDamagePanel = new GameObject("TrainingDamageHUD");
        trainingDamagePanel.transform.SetParent(root, false);
        RectTransform rt = trainingDamagePanel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-18f, -14f);
        rt.sizeDelta = new Vector2(300f, 78f);

        Image bg = trainingDamagePanel.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.08f, 0.11f, 0.88f);
        bg.raycastTarget = false;

        Outline border = trainingDamagePanel.AddComponent<Outline>();
        border.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.65f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        trainingDamageText = CreateText("TotalDamageText", trainingDamagePanel.transform, font, "TỔNG DAME: 0",
            22, FontStyle.Bold, new Color(0.96f, 0.78f, 0.26f, 1f), new Vector2(0f, 14f), new Vector2(280f, 34f), TextAnchor.MiddleCenter);

        trainingLastHitText = CreateText("LastHitText", trainingDamagePanel.transform, font, "Phát vừa bắn: 0   |   [Q] Reset",
            13, FontStyle.Bold, Color.white, new Vector2(0f, -16f), new Vector2(280f, 24f), TextAnchor.MiddleCenter);

        trainingDamagePanel.SetActive(false);
    }

    private void BuildPauseMenu(Transform root, Font font)
    {
        pauseMenuPanel = new GameObject("PauseMenuPanel");
        pauseMenuPanel.transform.SetParent(root, false);
        RectTransform overlayRt = pauseMenuPanel.AddComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        Image overlayImg = pauseMenuPanel.AddComponent<Image>();
        overlayImg.color = new Color(0.03f, 0.04f, 0.06f, 0.84f);

        GameObject card = new GameObject("PauseCard");
        card.transform.SetParent(pauseMenuPanel.transform, false);
        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(400f, 340f);
        cardRt.anchoredPosition = Vector2.zero;
        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.07f, 0.09f, 0.12f, 0.98f);
        Outline border = card.AddComponent<Outline>();
        border.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.55f);
        border.effectDistance = new Vector2(2f, -2f);

        CreateText("PauseTitle", card.transform, font, "TẠM DỪNG", 28, FontStyle.Bold,
            new Color(0.96f, 0.78f, 0.26f, 1f), new Vector2(0f, 115f), new Vector2(340f, 44f), TextAnchor.MiddleCenter);

        CreateActionButton(card.transform, font, "TIẾP TỤC", new Vector2(0f, 40f), new Vector2(280f, 48f),
            new Color(0.18f, 0.62f, 0.30f, 1f), () => SetPaused(false));
        CreateActionButton(card.transform, font, "ĐẦU HÀNG", new Vector2(0f, -28f), new Vector2(280f, 48f),
            new Color(0.72f, 0.20f, 0.20f, 1f), SurrenderMatch);
        CreateActionButton(card.transform, font, "VỀ MENU", new Vector2(0f, -96f), new Vector2(280f, 48f),
            new Color(0.22f, 0.28f, 0.38f, 1f), ReturnToMainMenu);

        pauseMenuPanel.SetActive(false);
    }

    private void BuildScoreHUD(Transform root, Font font)
    {
        scoreHudPanel = new GameObject("ScoreHUD");
        scoreHudPanel.transform.SetParent(root, false);
        RectTransform rt = scoreHudPanel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -14f);
        rt.sizeDelta = new Vector2(580f, 76f);

        Image bg = scoreHudPanel.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.08f, 0.11f, 0.85f);
        bg.raycastTarget = false;

        Outline border = scoreHudPanel.AddComponent<Outline>();
        border.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.55f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        scoreText = CreateText("ScoreText", scoreHudPanel.transform, font, "ROUND 1 | PLAYER 0 - 0 BOSS | ALIVE: 0",
            18, FontStyle.Bold, Color.white, new Vector2(0f, 16f), new Vector2(560f, 32f), TextAnchor.MiddleCenter);
        buyStatusText = CreateText("BuyStatusText", scoreHudPanel.transform, font, "$2000   •   [B] BUY PHASE: 10s",
            18, FontStyle.Bold, new Color(0.28f, 0.94f, 0.48f, 1f), new Vector2(0f, -16f), new Vector2(560f, 28f), TextAnchor.MiddleCenter);

        bigCountdownText = CreateText("BigBuyCountdown", root, font, "3",
            48, FontStyle.Bold, new Color(1f, 0.35f, 0.18f, 1f), Vector2.zero, new Vector2(200f, 70f), TextAnchor.MiddleCenter);
        RectTransform bigRt = bigCountdownText.GetComponent<RectTransform>();
        bigRt.anchorMin = new Vector2(0.5f, 1f);
        bigRt.anchorMax = new Vector2(0.5f, 1f);
        bigRt.pivot = new Vector2(0.5f, 1f);
        bigRt.anchoredPosition = new Vector2(0f, -96f);
        Outline bigOutline = bigCountdownText.gameObject.AddComponent<Outline>();
        bigOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        bigOutline.effectDistance = new Vector2(2f, -2f);
        bigCountdownText.gameObject.SetActive(false);
    }

    private void BuildRoundBanner(Transform root, Font font)
    {
        roundBannerPanel = new GameObject("RoundBanner");
        roundBannerPanel.transform.SetParent(root, false);
        RectTransform rt = roundBannerPanel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(520f, 130f);
        rt.anchoredPosition = new Vector2(0f, 80f);

        Image bg = roundBannerPanel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.07f, 0.1f, 0.9f);
        bg.raycastTarget = false;

        Outline border = roundBannerPanel.AddComponent<Outline>();
        border.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.65f);
        border.effectDistance = new Vector2(2f, -2f);

        roundBannerText = CreateText("BannerText", roundBannerPanel.transform, font, "ROUND 1 WIN!",
            28, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(490f, 110f), TextAnchor.MiddleCenter);
        roundBannerPanel.SetActive(false);
    }

    private void BuildMatchEndPanel(Transform root, Font font)
    {
        matchEndPanel = new GameObject("MatchEndPanel");
        matchEndPanel.transform.SetParent(root, false);
        RectTransform overlayRt = matchEndPanel.AddComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        Image overlayImg = matchEndPanel.AddComponent<Image>();
        overlayImg.color = new Color(0.03f, 0.04f, 0.06f, 0.90f);

        GameObject card = new GameObject("EndCard");
        card.transform.SetParent(matchEndPanel.transform, false);
        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(540f, 320f);
        cardRt.anchoredPosition = Vector2.zero;
        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.07f, 0.09f, 0.12f, 0.98f);
        Outline border = card.AddComponent<Outline>();
        border.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.55f);
        border.effectDistance = new Vector2(2f, -2f);

        matchEndTitleText = CreateText("EndTitle", card.transform, font, "YOU WIN!", 42, FontStyle.Bold,
            new Color(0.96f, 0.78f, 0.26f, 1f), new Vector2(0f, 75f), new Vector2(480f, 60f), TextAnchor.MiddleCenter);
        matchEndScoreText = CreateText("EndScore", card.transform, font, "FINAL SCORE: PLAYER 5 - 2 BOSS", 20, FontStyle.Bold,
            Color.white, new Vector2(0f, 10f), new Vector2(480f, 36f), TextAnchor.MiddleCenter);

        CreateActionButton(card.transform, font, "CHƠI LẠI", new Vector2(-120f, -85f), new Vector2(205f, 50f),
            new Color(0.18f, 0.62f, 0.30f, 1f), StartMatch);
        CreateActionButton(card.transform, font, "VỀ MENU", new Vector2(120f, -85f), new Vector2(205f, 50f),
            new Color(0.22f, 0.28f, 0.38f, 1f), ReturnToMainMenu);

        matchEndPanel.SetActive(false);
    }

    private Button CreateActionButton(Transform parent, Font font, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject($"Action_{label}");
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.color = bgColor;
        Button btn = obj.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        CreateText("Text", obj.transform, font, label, 20, FontStyle.Bold, Color.white, Vector2.zero, size, TextAnchor.MiddleCenter);
        return btn;
    }

    private Text CreateText(string name, Transform parent, Font font, string content, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size, TextAnchor align)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = align;
        txt.raycastTarget = false;
        return txt;
    }
}
