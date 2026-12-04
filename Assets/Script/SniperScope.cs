using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SniperScope : MonoBehaviour
{
    [Header("Zoom Settings (Right Click: Off -> 1x -> 2x -> Off)")]
    public float scopedFOV1 = 28f;
    public float scopedFOV2 = 14f;
    public float zoomSpeed = 14f;

    [Header("Mouse Sensitivity Multiplier")]
    public float sensitivityMultiplier1 = 0.45f;
    public float sensitivityMultiplier2 = 0.25f;

    private int zoomLevel = 0; // 0 = off, 1 = zoom1, 2 = zoom2
    private Camera mainCam;
    private PlayerLook playerLook;
    private Gun gun;
    private MeshRenderer[] weaponRenderers;
    private float defaultFOV = 60f;
    private float defaultSensitivity = 50f;
    private bool initialized = false;

    private static GameObject scopeOverlay;
    private static Sprite cachedScopeSprite;

    void Start()
    {
        InitReferences();
    }

    private void InitReferences()
    {
        if (initialized) return;

        playerLook = GetComponentInParent<PlayerLook>();
        gun = GetComponent<Gun>();
        mainCam = Camera.main;
        if (mainCam == null && playerLook != null && playerLook.cam != null)
        {
            mainCam = playerLook.cam.GetComponent<Camera>();
        }

        if (mainCam != null) defaultFOV = mainCam.fieldOfView;
        if (playerLook != null) defaultSensitivity = playerLook.mouseSensitivity;

        weaponRenderers = GetComponentsInChildren<MeshRenderer>(true);
        EnsureScopeOverlay();
        initialized = true;
    }

    void Update()
    {
        if (!initialized) InitReferences();

        if (gun != null && gun.IsReloading)
        {
            if (zoomLevel > 0) ExitScope();
            return;
        }

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            zoomLevel = (zoomLevel + 1) % 3;
            ApplyScopeState();
        }

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && zoomLevel > 0)
        {
            ExitScope();
        }

        if (mainCam != null)
        {
            float targetFOV = zoomLevel == 1 ? scopedFOV1 : (zoomLevel == 2 ? scopedFOV2 : defaultFOV);
            mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, targetFOV, zoomSpeed * Time.deltaTime);
        }
    }

    private void ApplyScopeState()
    {
        bool scoped = zoomLevel > 0;

        if (scopeOverlay != null)
        {
            scopeOverlay.SetActive(scoped);
        }

        if (CrosshairUI.Instance != null)
        {
            CrosshairUI.Instance.gameObject.SetActive(!scoped);
        }

        if (weaponRenderers != null)
        {
            foreach (MeshRenderer mr in weaponRenderers)
            {
                if (mr != null) mr.enabled = !scoped;
            }
        }

        if (playerLook != null)
        {
            float mult = zoomLevel == 1 ? sensitivityMultiplier1 : (zoomLevel == 2 ? sensitivityMultiplier2 : 1f);
            playerLook.mouseSensitivity = defaultSensitivity * mult;
        }
    }

    public void ExitScope()
    {
        zoomLevel = 0;
        ApplyScopeState();
        if (mainCam != null)
        {
            mainCam.fieldOfView = defaultFOV;
        }
    }

    void OnDisable()
    {
        if (initialized) ExitScope();
    }

    void OnDestroy()
    {
        if (initialized) ExitScope();
    }

    private static void EnsureScopeOverlay()
    {
        if (scopeOverlay != null) return;

        Canvas hudCanvas = null;
        GameObject hudObj = GameObject.Find("HUD_Canvas");
        if (hudObj != null) hudCanvas = hudObj.GetComponent<Canvas>();
        if (hudCanvas == null) hudCanvas = FindFirstObjectByType<Canvas>();
        if (hudCanvas == null) return;

        scopeOverlay = new GameObject("SniperScopeOverlay");
        scopeOverlay.layer = hudCanvas.gameObject.layer;
        scopeOverlay.transform.SetParent(hudCanvas.transform, false);

        RectTransform rootRt = scopeOverlay.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // Scope vignette mask texture (clear circle center + solid black outside + crisp crosshairs)
        Image scopeImg = scopeOverlay.AddComponent<Image>();
        scopeImg.sprite = GetOrCreateScopeSprite();
        scopeImg.color = Color.white;
        scopeImg.preserveAspect = false;
        scopeImg.raycastTarget = false;

        // Center red dot
        GameObject dot = new GameObject("ScopeDot");
        dot.layer = hudCanvas.gameObject.layer;
        dot.transform.SetParent(scopeOverlay.transform, false);
        RectTransform dotRt = dot.AddComponent<RectTransform>();
        dotRt.anchorMin = new Vector2(0.5f, 0.5f);
        dotRt.anchorMax = new Vector2(0.5f, 0.5f);
        dotRt.sizeDelta = new Vector2(5f, 5f);
        Image dotImg = dot.AddComponent<Image>();
        dotImg.color = new Color(1f, 0.15f, 0.15f, 0.95f);
        dotImg.raycastTarget = false;

        scopeOverlay.SetActive(false);
    }

    private static Sprite GetOrCreateScopeSprite()
    {
        if (cachedScopeSprite != null) return cachedScopeSprite;

        const int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = size * 0.5f;
        float radius = size * 0.42f;
        Color32 black = new Color32(0, 0, 0, 255);
        Color32 clear = new Color32(0, 0, 0, 0);
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - half;
                float dy = y - half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                bool outsideCircle = dist > radius;
                bool isCrosshair = (Mathf.Abs(dx) < 1.2f || Mathf.Abs(dy) < 1.2f);
                bool isTick = (Mathf.Abs(dx) < 6f && Mathf.Abs(dy) > 30f && Mathf.Abs(dy) < radius && ((int)Mathf.Abs(dy) % 35 < 2))
                           || (Mathf.Abs(dy) < 6f && Mathf.Abs(dx) > 30f && Mathf.Abs(dx) < radius && ((int)Mathf.Abs(dx) % 35 < 2));

                pixels[y * size + x] = (outsideCircle || isCrosshair || isTick) ? black : clear;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        cachedScopeSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cachedScopeSprite;
    }
}
