using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerHealthHUD : MonoBehaviour
{
    private PlayerHealth playerHealth;
    private Image healthFillBar;
    private Text hpValueText;
    private Image bloodOverlay;
    private GameObject gameOverPanel;

    private float lastHealth = -1f;
    private float targetFill = 1f;
    private float currentFill = 1f;
    private float bloodAlpha = 0f;
    private bool isGameOver = false;

    private ColorAdjustments colorAdjustments;
    private float originalSaturation = 0f;
    private bool hadColorAdjustments = false;

    private static Sprite cachedBloodSprite;

    private static readonly Color HealthyColor = new Color(0.22f, 0.85f, 0.42f, 1f);
    private static readonly Color MidColor = new Color(0.96f, 0.72f, 0.18f, 1f);
    private static readonly Color CriticalColor = new Color(0.92f, 0.2f, 0.2f, 1f);

    private static bool hookRegistered = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        if (!hookRegistered)
        {
            hookRegistered = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        EnsureAttached();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureAttached();
    }

    private static void EnsureAttached()
    {
        if (FindFirstObjectByType<PlayerHealthHUD>() != null)
            return;

        Canvas canvas = null;
        GameObject hudObj = GameObject.Find("HUD_Canvas");
        if (hudObj != null) canvas = hudObj.GetComponent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();

        if (canvas != null)
        {
            canvas.gameObject.AddComponent<PlayerHealthHUD>();
        }
    }

    void Start()
    {
        Time.timeScale = 1f;
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        BuildUI();

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += HandleHealthChanged;
            playerHealth.OnDeath += HandlePlayerDeath;

            float cur = playerHealth.CurrentHealth > 0f || playerHealth.IsDead ? playerHealth.CurrentHealth : playerHealth.maxHealth;
            lastHealth = cur;
            UpdateHealthBarVisuals(cur, playerHealth.maxHealth, instant: true);
        }
    }

    void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= HandleHealthChanged;
            playerHealth.OnDeath -= HandlePlayerDeath;
        }

        // Restore URP Global Volume saturation if modified
        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.value = originalSaturation;
            if (!hadColorAdjustments)
            {
                colorAdjustments.saturation.overrideState = false;
            }
        }
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (healthFillBar != null)
        {
            currentFill = Mathf.Lerp(currentFill, targetFill, 10f * Time.unscaledDeltaTime);
            healthFillBar.rectTransform.anchorMax = new Vector2(currentFill, 1f);
        }

        if (bloodOverlay != null && bloodAlpha > 0f)
        {
            bloodAlpha = Mathf.MoveTowards(bloodAlpha, 0f, 0.9f * Time.unscaledDeltaTime);
            bloodOverlay.color = new Color(1f, 1f, 1f, bloodAlpha);
        }

        if (isGameOver && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            RestartGame();
        }
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (lastHealth >= 0f && current < lastHealth)
        {
            // Trigger blood screen flash when taking damage
            bloodAlpha = Mathf.Clamp01(bloodAlpha + 0.78f);
            if (bloodOverlay != null)
            {
                bloodOverlay.color = new Color(1f, 1f, 1f, bloodAlpha);
            }
        }

        lastHealth = current;
        UpdateHealthBarVisuals(current, max, instant: false);
    }

    private void UpdateHealthBarVisuals(float current, float max, bool instant)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        targetFill = ratio;
        if (instant)
        {
            currentFill = ratio;
            if (healthFillBar != null)
                healthFillBar.rectTransform.anchorMax = new Vector2(currentFill, 1f);
        }

        if (hpValueText != null)
        {
            hpValueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        if (healthFillBar != null)
        {
            healthFillBar.color = ratio > 0.5f ? HealthyColor : (ratio > 0.25f ? MidColor : CriticalColor);
        }
    }

    private void HandlePlayerDeath()
    {
        if (MatchManager.Instance != null) return;
        if (isGameOver) return;
        isGameOver = true;

        // Turn 3D camera view monochrome gray via URP Global Volume
        ApplyGrayscaleVolume();

        // Close weapon shop if open & hide crosshair
        WeaponShopUI shop = FindFirstObjectByType<WeaponShopUI>();
        if (shop != null)
        {
            shop.SetShopOpen(false);
            shop.enabled = false;
        }
        if (CrosshairUI.Instance != null)
        {
            CrosshairUI.Instance.gameObject.SetActive(false);
        }

        // Disable player controls
        if (playerHealth != null)
        {
            if (playerHealth.TryGetComponent(out PlayerMovement move)) move.enabled = false;
            if (playerHealth.TryGetComponent(out PlayerLook look)) look.enabled = false;
            if (playerHealth.TryGetComponent(out PlayerShooting shoot)) shoot.enabled = false;

            SniperScope scope = playerHealth.GetComponentInChildren<SniperScope>();
            if (scope != null) scope.ExitScope();
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }

    private void ApplyGrayscaleVolume()
    {
        Volume vol = FindFirstObjectByType<Volume>();
        if (vol == null || vol.profile == null) return;

        if (!vol.profile.TryGet(out colorAdjustments))
        {
            colorAdjustments = vol.profile.Add<ColorAdjustments>(true);
            hadColorAdjustments = false;
        }
        else
        {
            hadColorAdjustments = colorAdjustments.saturation.overrideState;
        }

        originalSaturation = colorAdjustments.saturation.value;
        colorAdjustments.active = true;
        colorAdjustments.saturation.overrideState = true;
        colorAdjustments.saturation.value = -100f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void BuildUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 1. Fullscreen Blood Vignette Overlay (behind HUD cards, non-blocking)
        GameObject bloodObj = new GameObject("BloodOverlay");
        bloodObj.layer = gameObject.layer;
        bloodObj.transform.SetParent(transform, false);
        bloodObj.transform.SetAsFirstSibling();

        RectTransform bloodRt = bloodObj.AddComponent<RectTransform>();
        bloodRt.anchorMin = Vector2.zero;
        bloodRt.anchorMax = Vector2.one;
        bloodRt.offsetMin = Vector2.zero;
        bloodRt.offsetMax = Vector2.zero;

        bloodOverlay = bloodObj.AddComponent<Image>();
        bloodOverlay.sprite = GetOrCreateBloodSprite();
        bloodOverlay.color = new Color(1f, 1f, 1f, 0f);
        bloodOverlay.raycastTarget = false;

        // 2. Bottom-Center Tactical Health Bar
        GameObject panel = new GameObject("HealthHUDPanel");
        panel.layer = gameObject.layer;
        panel.transform.SetParent(transform, false);

        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 28f);
        rt.sizeDelta = new Vector2(360f, 54f);

        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.08f, 0.11f, 0.86f);
        bg.raycastTarget = false;

        Outline border = panel.AddComponent<Outline>();
        border.effectColor = new Color(0.95f, 0.74f, 0.2f, 0.4f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        // Top row: "HP" left + "100 / 100" right
        CreateText("HPLabel", panel.transform, font, "+ HP", 14, FontStyle.Bold,
            new Color(0.96f, 0.78f, 0.26f, 1f), new Vector2(14f, 28f), new Vector2(80f, 22f), TextAnchor.MiddleLeft);

        hpValueText = CreateText("HPValue", panel.transform, font, "100 / 100", 15, FontStyle.Bold,
            Color.white, new Vector2(210f, 28f), new Vector2(136f, 22f), TextAnchor.MiddleRight);

        // Bar track
        GameObject track = new GameObject("HealthBarTrack");
        track.layer = gameObject.layer;
        track.transform.SetParent(panel.transform, false);
        RectTransform trackRt = track.AddComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(0f, 0f);
        trackRt.anchorMax = new Vector2(1f, 0f);
        trackRt.pivot = new Vector2(0.5f, 0f);
        trackRt.offsetMin = new Vector2(14f, 10f);
        trackRt.offsetMax = new Vector2(-14f, 24f);

        Image trackImg = track.AddComponent<Image>();
        trackImg.color = new Color(0.16f, 0.19f, 0.24f, 0.95f);
        trackImg.raycastTarget = false;

        // Bar fill
        GameObject fill = new GameObject("HealthBarFill");
        fill.layer = gameObject.layer;
        fill.transform.SetParent(track.transform, false);
        RectTransform fillRt = fill.AddComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        healthFillBar = fill.AddComponent<Image>();
        healthFillBar.color = HealthyColor;
        healthFillBar.raycastTarget = false;

        // 3. Gray Game Over Overlay (topmost, hidden until death)
        gameOverPanel = new GameObject("GameOverPanel");
        gameOverPanel.layer = gameObject.layer;
        gameOverPanel.transform.SetParent(transform, false);
        gameOverPanel.transform.SetAsLastSibling();

        RectTransform goRt = gameOverPanel.AddComponent<RectTransform>();
        goRt.anchorMin = Vector2.zero;
        goRt.anchorMax = Vector2.one;
        goRt.offsetMin = Vector2.zero;
        goRt.offsetMax = Vector2.zero;

        Image goBg = gameOverPanel.AddComponent<Image>();
        goBg.color = new Color(0.18f, 0.18f, 0.18f, 0.68f);

        CreateCenteredText("DeathTitle", gameOverPanel.transform, font, "YOU DIED", 64, FontStyle.Bold,
            new Color(0.92f, 0.22f, 0.22f, 1f), new Vector2(0f, 55f), new Vector2(600f, 80f));

        CreateCenteredText("GameOverSub", gameOverPanel.transform, font, "GAME OVER", 22, FontStyle.Bold,
            new Color(0.85f, 0.85f, 0.85f, 0.95f), new Vector2(0f, 0f), new Vector2(400f, 36f));

        // Restart Button
        GameObject btnObj = new GameObject("RestartButton");
        btnObj.layer = gameObject.layer;
        btnObj.transform.SetParent(gameOverPanel.transform, false);
        RectTransform btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0.5f);
        btnRt.anchorMax = new Vector2(0.5f, 0.5f);
        btnRt.anchoredPosition = new Vector2(0f, -72f);
        btnRt.sizeDelta = new Vector2(220f, 48f);

        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0.16f, 0.18f, 0.22f, 0.95f);

        Outline btnOutline = btnObj.AddComponent<Outline>();
        btnOutline.effectColor = new Color(0.95f, 0.74f, 0.2f, 0.8f);
        btnOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Button restartBtn = btnObj.AddComponent<Button>();
        restartBtn.onClick.AddListener(RestartGame);

        CreateCenteredText("BtnLabel", btnObj.transform, font, "PLAY AGAIN  [R]", 18, FontStyle.Bold,
            Color.white, Vector2.zero, new Vector2(210f, 40f));

        gameOverPanel.SetActive(false);
    }

    private Text CreateText(string name, Transform parent, Font font, string content, int size, FontStyle style, Color color, Vector2 pos, Vector2 box, TextAnchor align)
    {
        GameObject obj = new GameObject(name);
        obj.layer = gameObject.layer;
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;

        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = align;
        txt.raycastTarget = false;
        return txt;
    }

    private void CreateCenteredText(string name, Transform parent, Font font, string content, int size, FontStyle style, Color color, Vector2 pos, Vector2 box)
    {
        GameObject obj = new GameObject(name);
        obj.layer = gameObject.layer;
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;

        Text txt = obj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;
    }

    private static Sprite GetOrCreateBloodSprite()
    {
        if (cachedBloodSprite != null) return cachedBloodSprite;

        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = size * 0.5f;
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);

                // Soft red tint in center, intense crimson blood vignette around screen edges
                float edge = Mathf.Clamp01((dist - 0.35f) / 0.85f);
                float alpha = Mathf.Clamp01(0.12f + edge * edge * 0.88f);
                byte r = (byte)Mathf.Lerp(210, 150, edge);
                byte g = (byte)Mathf.Lerp(20, 5, edge);
                byte b = (byte)Mathf.Lerp(20, 5, edge);
                byte a = (byte)(alpha * 255f);

                pixels[y * size + x] = new Color32(r, g, b, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        cachedBloodSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cachedBloodSprite;
    }
}
