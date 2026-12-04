using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class WeaponShopUI : MonoBehaviour
{
    [Serializable]
    public struct ShopWeaponEntry
    {
        public string displayName;
        public string category;
        public string subtitle;
        public Sprite icon;
        public GameObject weaponPrefab;
    }

    [Header("6 Weapons in Shop")]
    public ShopWeaponEntry[] weapons;

    private PlayerShooting playerShooting;
    private PlayerLook playerLook;
    private GameObject shopPanel;
    private bool isOpen = false;

    void Start()
    {
        playerShooting = FindFirstObjectByType<PlayerShooting>();
        if (playerShooting != null)
        {
            playerLook = playerShooting.GetComponent<PlayerLook>();
        }

        BuildShopUI();
        SetShopOpen(false);
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            SetShopOpen(!isOpen);
            return;
        }

        if (isOpen)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetShopOpen(false);
                return;
            }

            if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectWeapon(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectWeapon(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame) SelectWeapon(2);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame) SelectWeapon(3);
            else if (Keyboard.current.digit5Key.wasPressedThisFrame) SelectWeapon(4);
            else if (Keyboard.current.digit6Key.wasPressedThisFrame) SelectWeapon(5);
        }
    }

    public void SetShopOpen(bool open)
    {
        isOpen = open;

        if (shopPanel != null) shopPanel.SetActive(isOpen);
        if (CrosshairUI.Instance != null) CrosshairUI.Instance.gameObject.SetActive(!isOpen);
        if (playerLook != null) playerLook.enabled = !isOpen;
        if (playerShooting != null) playerShooting.enabled = !isOpen;

        Cursor.lockState = isOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isOpen;
    }

    public void SelectWeapon(int index)
    {
        if (weapons == null || index < 0 || index >= weapons.Length)
            return;

        GameObject prefab = weapons[index].weaponPrefab;
        if (prefab == null)
            return;

        if (playerShooting == null)
        {
            playerShooting = FindFirstObjectByType<PlayerShooting>();
        }

        if (playerShooting == null || playerShooting.gunHolder == null)
            return;

        if (playerShooting.gun != null)
        {
            playerShooting.OnDrop();
        }

        GameObject newWeapon = Instantiate(prefab, playerShooting.gunHolder);
        playerShooting.gun = newWeapon.GetComponent<Gun>();

        SetShopOpen(false);
    }

    private void BuildShopUI()
    {
        Transform existing = transform.Find("WeaponShopPanel");
        if (existing != null)
        {
            Destroy(existing.gameObject);
        }

        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Fullscreen dark tactical backdrop
        shopPanel = new GameObject("WeaponShopPanel");
        shopPanel.layer = gameObject.layer;
        shopPanel.transform.SetParent(transform, false);

        RectTransform bgRt = shopPanel.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        Image bgImg = shopPanel.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.04f, 0.06f, 0.78f);

        // Main tactical container
        GameObject card = new GameObject("ShopCard");
        card.layer = gameObject.layer;
        card.transform.SetParent(shopPanel.transform, false);
        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(920f, 570f);
        cardRt.anchoredPosition = Vector2.zero;

        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.07f, 0.09f, 0.12f, 0.96f);

        Outline cardBorder = card.AddComponent<Outline>();
        cardBorder.effectColor = new Color(0.95f, 0.72f, 0.2f, 0.45f);
        cardBorder.effectDistance = new Vector2(2f, -2f);

        // Top gold accent bar
        GameObject accent = new GameObject("TopAccent");
        accent.layer = gameObject.layer;
        accent.transform.SetParent(card.transform, false);
        RectTransform accRt = accent.AddComponent<RectTransform>();
        accRt.anchorMin = new Vector2(0f, 1f);
        accRt.anchorMax = new Vector2(1f, 1f);
        accRt.pivot = new Vector2(0.5f, 1f);
        accRt.sizeDelta = new Vector2(0f, 4f);
        accRt.anchoredPosition = Vector2.zero;
        Image accImg = accent.AddComponent<Image>();
        accImg.color = new Color(0.96f, 0.74f, 0.2f, 1f);
        accImg.raycastTarget = false;

        // Header title & hint
        CreateText("Title", card.transform, uiFont, "ARMORY  //  SELECT WEAPON", 26, FontStyle.Bold,
            new Color(0.96f, 0.78f, 0.26f, 1f), new Vector2(-175f, 245f), new Vector2(500f, 42f), TextAnchor.MiddleLeft);

        CreateText("Hint", card.transform, uiFont, "Click or press [1-6]  |  [B / ESC] Close", 14, FontStyle.Normal,
            new Color(0.68f, 0.74f, 0.82f, 1f), new Vector2(215f, 245f), new Vector2(400f, 34f), TextAnchor.MiddleRight);

        // 2x3 Grid of 6 weapon cards
        int count = weapons != null ? Mathf.Min(weapons.Length, 6) : 0;
        for (int i = 0; i < count; i++)
        {
            int col = i % 3;
            int row = i / 3;
            float x = (col - 1) * 290f;
            float y = (row == 0 ? 85f : -145f);
            CreateWeaponCard(i, card.transform, uiFont, new Vector2(x, y));
        }
    }

    private void CreateWeaponCard(int index, Transform parent, Font font, Vector2 pos)
    {
        ShopWeaponEntry entry = weapons[index];

        GameObject btnObj = new GameObject($"WeaponCard_{index + 1}");
        btnObj.layer = gameObject.layer;
        btnObj.transform.SetParent(parent, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(272f, 212f);
        rt.anchoredPosition = pos;

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.12f, 0.16f, 0.21f, 0.98f);

        Outline border = btnObj.AddComponent<Outline>();
        border.effectColor = new Color(0.32f, 0.4f, 0.5f, 0.5f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = new Color(0.12f, 0.16f, 0.21f, 1f);
        cb.highlightedColor = new Color(0.20f, 0.28f, 0.38f, 1f);
        cb.pressedColor = new Color(0.85f, 0.65f, 0.18f, 1f);
        cb.selectedColor = cb.highlightedColor;
        btn.colors = cb;

        int capturedIndex = index;
        btn.onClick.AddListener(() => SelectWeapon(capturedIndex));

        // Top-left keybind badge
        GameObject badge = new GameObject("KeyBadge");
        badge.layer = gameObject.layer;
        badge.transform.SetParent(btnObj.transform, false);
        RectTransform badgeRt = badge.AddComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 1f);
        badgeRt.anchorMax = new Vector2(0f, 1f);
        badgeRt.pivot = new Vector2(0f, 1f);
        badgeRt.anchoredPosition = new Vector2(10f, -10f);
        badgeRt.sizeDelta = new Vector2(30f, 24f);
        Image badgeImg = badge.AddComponent<Image>();
        badgeImg.color = new Color(0.96f, 0.74f, 0.2f, 0.95f);
        badgeImg.raycastTarget = false;

        CreateText("KeyNum", badge.transform, font, (index + 1).ToString(), 14, FontStyle.Bold,
            new Color(0.06f, 0.08f, 0.1f, 1f), Vector2.zero, new Vector2(30f, 24f), TextAnchor.MiddleCenter);

        // Top-right category label
        string catText = string.IsNullOrEmpty(entry.category) ? "WEAPON" : entry.category.ToUpper();
        CreateText("Category", btnObj.transform, font, catText, 11, FontStyle.Bold,
            new Color(0.55f, 0.68f, 0.82f, 0.95f), new Vector2(50f, 84f), new Vector2(140f, 22f), TextAnchor.MiddleRight);

        // Icon showcase area
        GameObject iconBg = new GameObject("IconStage");
        iconBg.layer = gameObject.layer;
        iconBg.transform.SetParent(btnObj.transform, false);
        RectTransform stageRt = iconBg.AddComponent<RectTransform>();
        stageRt.anchorMin = new Vector2(0.5f, 0.5f);
        stageRt.anchorMax = new Vector2(0.5f, 0.5f);
        stageRt.anchoredPosition = new Vector2(0f, 12f);
        stageRt.sizeDelta = new Vector2(248f, 106f);
        Image stageImg = iconBg.AddComponent<Image>();
        stageImg.color = new Color(0.07f, 0.09f, 0.13f, 0.75f);
        stageImg.raycastTarget = false;

        if (entry.icon != null)
        {
            GameObject iconObj = new GameObject("WeaponIcon");
            iconObj.layer = gameObject.layer;
            iconObj.transform.SetParent(iconBg.transform, false);
            RectTransform iconRt = iconObj.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(232f, 96f);

            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = entry.icon;
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;
        }

        // Bottom weapon name & damage stats
        CreateText("Name", btnObj.transform, font, entry.displayName, 19, FontStyle.Bold,
            Color.white, new Vector2(0f, -60f), new Vector2(248f, 28f), TextAnchor.MiddleCenter);

        CreateText("Stats", btnObj.transform, font, entry.subtitle, 12, FontStyle.Normal,
            new Color(0.75f, 0.84f, 0.92f, 1f), new Vector2(0f, -84f), new Vector2(248f, 22f), TextAnchor.MiddleCenter);
    }

    private void CreateText(string name, Transform parent, Font font, string content, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size, TextAnchor align)
    {
        GameObject tObj = new GameObject(name);
        tObj.layer = gameObject.layer;
        tObj.transform.SetParent(parent, false);

        RectTransform rt = tObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text txt = tObj.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = align;
        txt.raycastTarget = false;
    }
}
