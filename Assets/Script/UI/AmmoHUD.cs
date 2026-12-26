using UnityEngine;
using UnityEngine.UI;

public class AmmoHUD : MonoBehaviour
{
    private PlayerShooting playerShooting;
    private WeaponManager weaponManager;
    private GameObject panelObj;
    private Text weaponNameText;
    private Text currentAmmoText;
    private Text maxAmmoText;
    private Text grenadeStatusText;
    private Image ammoFillBar;

    private static readonly Color NormalColor = Color.white;
    private static readonly Color LowAmmoColor = new Color(0.98f, 0.72f, 0.18f, 1f);
    private static readonly Color EmptyColor = new Color(0.95f, 0.25f, 0.22f, 1f);

    void Start()
    {
        playerShooting = FindFirstObjectByType<PlayerShooting>();
        if (playerShooting != null) weaponManager = playerShooting.GetComponent<WeaponManager>();
        BuildHUD();
    }

    void Update()
    {
        if (playerShooting == null)
        {
            playerShooting = FindFirstObjectByType<PlayerShooting>();
            if (playerShooting == null) return;
        }
        if (weaponManager == null) weaponManager = playerShooting.GetComponent<WeaponManager>();

        if (grenadeStatusText != null && weaponManager != null)
        {
            string nStr = weaponManager.HasNade ? "[3] NADE: 1" : "[3] NADE: 0";
            string sStr = weaponManager.HasSmoke ? "[4] SMOKE: 1" : "[4] SMOKE: 0";
            grenadeStatusText.text = $"{nStr}   |   {sStr}";
        }

        Gun gun = playerShooting.gun;
        if (gun == null)
        {
            if (weaponManager != null && (weaponManager.CurrentSlot == 3 || weaponManager.CurrentSlot == 4))
            {
                if (panelObj != null && !panelObj.activeSelf) panelObj.SetActive(true);
                weaponNameText.text = weaponManager.CurrentSlot == 3 ? "FRAG NADE  •  [Q] THROW" : "SMOKE GRENADE  •  [Q] THROW";
                currentAmmoText.text = "1";
                currentAmmoText.color = NormalColor;
                maxAmmoText.text = "/ 1";
                ammoFillBar.color = new Color(0.96f, 0.74f, 0.2f, 1f);
                ammoFillBar.rectTransform.anchorMax = new Vector2(1f, 1f);
                return;
            }

            if (panelObj != null && panelObj.activeSelf) panelObj.SetActive(false);
            return;
        }

        if (panelObj != null && !panelObj.activeSelf) panelObj.SetActive(true);

        string cleanName = gun.gameObject.name.Replace("(Clone)", "").Replace("PolyOne_", "").Replace("_", " ").ToUpper();
        weaponNameText.text = gun.IsReloading ? $"{cleanName}  •  RELOADING..." : cleanName;

        int cur = gun.CurrentAmmo;
        int max = Mathf.Max(1, gun.magSize);
        float ratio = Mathf.Clamp01((float)cur / max);

        currentAmmoText.text = cur.ToString();
        maxAmmoText.text = $"/ {max}";

        Color stateColor = (cur <= 0 || gun.IsReloading)
            ? EmptyColor
            : (ratio <= 0.3f ? LowAmmoColor : NormalColor);

        currentAmmoText.color = stateColor;
        ammoFillBar.color = ratio <= 0.3f ? stateColor : new Color(0.96f, 0.74f, 0.2f, 1f);
        ammoFillBar.rectTransform.anchorMax = new Vector2(ratio, 1f);
    }

    private void BuildHUD()
    {
        Transform existing = transform.Find("AmmoHUDPanel");
        if (existing != null) Destroy(existing.gameObject);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Bottom-left tactical card
        panelObj = new GameObject("AmmoHUDPanel");
        panelObj.layer = gameObject.layer;
        panelObj.transform.SetParent(transform, false);

        RectTransform rt = panelObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(28f, 28f);
        rt.sizeDelta = new Vector2(230f, 88f);

        Image bg = panelObj.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.08f, 0.11f, 0.84f);
        bg.raycastTarget = false;

        Outline border = panelObj.AddComponent<Outline>();
        border.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.45f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        // Left gold vertical accent stripe
        GameObject stripe = new GameObject("LeftAccent");
        stripe.layer = gameObject.layer;
        stripe.transform.SetParent(panelObj.transform, false);
        RectTransform sRt = stripe.AddComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 0f);
        sRt.anchorMax = new Vector2(0f, 1f);
        sRt.pivot = new Vector2(0f, 0.5f);
        sRt.sizeDelta = new Vector2(4f, 0f);
        sRt.anchoredPosition = Vector2.zero;
        Image sImg = stripe.AddComponent<Image>();
        sImg.color = new Color(0.96f, 0.74f, 0.2f, 1f);
        sImg.raycastTarget = false;

        // Weapon name label (top)
        weaponNameText = CreateText("WeaponName", panelObj.transform, font, "WEAPON", 12, FontStyle.Bold,
            new Color(0.96f, 0.78f, 0.26f, 0.95f), new Vector2(14f, 60f), new Vector2(204f, 20f), TextAnchor.MiddleLeft);

        // Current ammo (big bold left number)
        currentAmmoText = CreateText("CurrentAmmo", panelObj.transform, font, "30", 38, FontStyle.Bold,
            Color.white, new Vector2(14f, 14f), new Vector2(96f, 46f), TextAnchor.MiddleRight);

        // Max mag size ("/ 30" right side)
        maxAmmoText = CreateText("MaxAmmo", panelObj.transform, font, "/ 30", 22, FontStyle.Bold,
            new Color(0.65f, 0.72f, 0.8f, 0.95f), new Vector2(116f, 14f), new Vector2(98f, 38f), TextAnchor.MiddleLeft);

        // Bottom thin ammo progress bar
        GameObject barBg = new GameObject("AmmoBarBg");
        barBg.layer = gameObject.layer;
        barBg.transform.SetParent(panelObj.transform, false);
        RectTransform barBgRt = barBg.AddComponent<RectTransform>();
        barBgRt.anchorMin = new Vector2(0f, 0f);
        barBgRt.anchorMax = new Vector2(1f, 0f);
        barBgRt.pivot = new Vector2(0.5f, 0f);
        barBgRt.offsetMin = new Vector2(12f, 6f);
        barBgRt.offsetMax = new Vector2(-12f, 10f);
        Image barBgImg = barBg.AddComponent<Image>();
        barBgImg.color = new Color(0.2f, 0.24f, 0.3f, 0.8f);
        barBgImg.raycastTarget = false;

        GameObject barFill = new GameObject("AmmoBarFill");
        barFill.layer = gameObject.layer;
        barFill.transform.SetParent(barBg.transform, false);
        RectTransform fillRt = barFill.AddComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        ammoFillBar = barFill.AddComponent<Image>();
        ammoFillBar.color = new Color(0.96f, 0.74f, 0.2f, 1f);
        ammoFillBar.raycastTarget = false;

        grenadeStatusText = CreateText("GrenadeStatus", panelObj.transform, font, "[3] NADE: 0   |   [4] SMOKE: 0", 11, FontStyle.Bold,
            new Color(0.75f, 0.84f, 0.92f, 0.95f), new Vector2(14f, 92f), new Vector2(215f, 18f), TextAnchor.MiddleLeft);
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
}
