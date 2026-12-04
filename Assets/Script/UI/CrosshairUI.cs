using UnityEngine;

public class CrosshairUI : MonoBehaviour
{
    public static CrosshairUI Instance { get; private set; }

    [Header("Crosshair Bars")]
    public RectTransform topBar;
    public RectTransform bottomBar;
    public RectTransform leftBar;
    public RectTransform rightBar;

    [Header("Dynamic Recoil Settings")]
    public float baseGap = 8f;
    public float expandPerShot = 7f;
    public float maxGap = 28f;
    public float returnSpeed = 12f;

    private float currentGap;

    void Awake()
    {
        Instance = this;
        currentGap = baseGap;
        ApplyGap(currentGap);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Update()
    {
        if (currentGap > baseGap)
        {
            currentGap = Mathf.Lerp(currentGap, baseGap, returnSpeed * Time.deltaTime);
            if (currentGap - baseGap < 0.05f)
            {
                currentGap = baseGap;
            }
            ApplyGap(currentGap);
        }
    }

    public static void NotifyShoot()
    {
        if (Instance != null)
        {
            Instance.Expand();
        }
    }

    public void Expand()
    {
        currentGap = Mathf.Min(maxGap, currentGap + expandPerShot);
        ApplyGap(currentGap);
    }

    private void ApplyGap(float gap)
    {
        if (topBar != null) topBar.anchoredPosition = new Vector2(0f, gap);
        if (bottomBar != null) bottomBar.anchoredPosition = new Vector2(0f, -gap);
        if (leftBar != null) leftBar.anchoredPosition = new Vector2(-gap, 0f);
        if (rightBar != null) rightBar.anchoredPosition = new Vector2(gap, 0f);
    }
}
