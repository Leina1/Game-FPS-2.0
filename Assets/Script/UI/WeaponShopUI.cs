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
        public int price;
    }

    [Header("6 Weapons in Shop")]
    public ShopWeaponEntry[] weapons;

    [Header("Grenade Prices")]
    public int nadePrice = 300;
    public int smokePrice = 200;

    private PlayerShooting playerShooting;
    private PlayerLook playerLook;
    private WeaponManager weaponManager;
    private GameObject shopPanel;
    private Text headerMoneyText;
    private Text headerTimerText;

    private Button[] weaponButtons = new Button[6];
    private Image[] weaponCardImages = new Image[6];
    private Text[] weaponPriceTexts = new Text[6];
    private Image[] weaponIconImages = new Image[6];

    private Button nadeBuyButton;
    private Text nadeBuyText;
    private Button smokeBuyButton;
    private Text smokeBuyText;
    private bool isOpen = false;

    // Track purchases made in the CURRENT round for 100% refund on re-click
    private int boughtPrimaryIndexThisRound = -1;
    private int boughtPrimaryPriceThisRound = 0;
    private bool boughtNadeThisRound = false;
    private bool boughtSmokeThisRound = false;

    public bool IsOpen => isOpen;
    public bool ClosedByEscThisFrame { get; private set; }

    void Start()
    {
        EnsureDefaultPrices();

        playerShooting = FindFirstObjectByType<PlayerShooting>();
        if (playerShooting != null)
        {
            playerLook = playerShooting.GetComponent<PlayerLook>();
            weaponManager = playerShooting.GetComponent<WeaponManager>();
        }

        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.OnMoneyChanged += HandleMoneyChanged;
        }

        BuildShopUI();
        SetShopOpen(false);
    }

    void OnDestroy()
    {
        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
        }
    }

    private void EnsureDefaultPrices()
    {
        if (weapons == null) return;
        int[] fallbackPrices = { 4200, 4000, 3500, 4000, 2000, 6500 };

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i].price > 0) continue;

            string n = (weapons[i].displayName ?? "").ToUpper();
            if (n.Contains("BARRETT")) weapons[i].price = 6500;
            else if (n.Contains("SKIN") || n.Contains("POLY")) weapons[i].price = 4000;
            else if (n.Contains("AK-47") || n.Contains("AK47")) weapons[i].price = 4200;
            else if (n.Contains("M4A1")) weapons[i].price = 4000;
            else if (n.Contains("M16A1")) weapons[i].price = 3500;
            else if (n.Contains("MP5")) weapons[i].price = 2000;
            else if (i < fallbackPrices.Length) weapons[i].price = fallbackPrices[i];
        }
    }

    public void OnNewRoundStarted()
    {
        boughtPrimaryIndexThisRound = -1;
        boughtPrimaryPriceThisRound = 0;
        boughtNadeThisRound = false;
        boughtSmokeThisRound = false;
        RefreshShopAffordability();
    }

    private void HandleMoneyChanged(int newMoney)
    {
        RefreshShopAffordability();
    }

    void Update()
    {
        ClosedByEscThisFrame = false;
        if (Keyboard.current == null) return;

        bool buyPhaseActive = MatchManager.Instance == null || MatchManager.Instance.IsBuyPhaseActive;

        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            if (!isOpen && !buyPhaseActive)
                return;

            SetShopOpen(!isOpen);
            return;
        }

        if (isOpen)
        {
            if (!buyPhaseActive)
            {
                SetShopOpen(false);
                return;
            }

            UpdateHeaderStatus();

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ClosedByEscThisFrame = true;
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
        if (open && MatchManager.Instance != null && !MatchManager.Instance.IsBuyPhaseActive)
        {
            open = false;
        }

        isOpen = open;

        if (shopPanel != null) shopPanel.SetActive(isOpen);
        if (CrosshairUI.Instance != null) CrosshairUI.Instance.gameObject.SetActive(!isOpen);
        if (playerLook != null) playerLook.enabled = !isOpen;
        if (playerShooting != null) playerShooting.enabled = !isOpen;

        Cursor.lockState = isOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isOpen;

        if (isOpen)
        {
            RefreshShopAffordability();
            UpdateHeaderStatus();
        }
    }

    public void SelectWeapon(int index)
    {
        if (weapons == null || index < 0 || index >= weapons.Length)
            return;

        if (MatchManager.Instance != null && !MatchManager.Instance.IsBuyPhaseActive)
        {
            SetShopOpen(false);
            return;
        }

        EnsureWeaponManager();
        if (playerShooting == null || playerShooting.gunHolder == null)
            return;

        // Re-click the exact weapon bought in THIS round -> 100% refund and remove from hand
        if (boughtPrimaryIndexThisRound == index)
        {
            if (weaponManager != null)
            {
                weaponManager.RemovePrimaryWithoutDrop();
            }
            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.RefundMoney(boughtPrimaryPriceThisRound);
            }
            boughtPrimaryIndexThisRound = -1;
            boughtPrimaryPriceThisRound = 0;
            RefreshShopAffordability();
            return;
        }

        GameObject prefab = weapons[index].weaponPrefab;
        if (prefab == null)
            return;

        int cost = weapons[index].price;
        if (MatchManager.Instance != null && !MatchManager.Instance.TrySpendMoney(cost))
        {
            RefreshShopAffordability();
            return;
        }

        if (weaponManager != null)
        {
            // Automatically drops any existing primary weapon as (Dropped) in front of Player
            weaponManager.EquipPrimaryFromShop(prefab);
        }
        else
        {
            if (playerShooting.gun != null) playerShooting.OnDrop();
            GameObject newWeapon = Instantiate(prefab, playerShooting.gunHolder);
            playerShooting.gun = newWeapon.GetComponent<Gun>();
        }

        boughtPrimaryIndexThisRound = index;
        boughtPrimaryPriceThisRound = cost;
        RefreshShopAffordability();
        SetShopOpen(false);
    }

    private void OnGrenadeClicked(bool isNade)
    {
        if (MatchManager.Instance != null && !MatchManager.Instance.IsBuyPhaseActive)
        {
            SetShopOpen(false);
            return;
        }

        EnsureWeaponManager();
        if (weaponManager == null) return;

        if (isNade)
        {
            if (boughtNadeThisRound)
            {
                weaponManager.RefundNade();
                MatchManager.Instance?.RefundMoney(nadePrice);
                boughtNadeThisRound = false;
            }
            else if (!weaponManager.HasNade)
            {
                if (MatchManager.Instance != null && !MatchManager.Instance.TrySpendMoney(nadePrice))
                    return;

                if (weaponManager.BuyNade())
                {
                    boughtNadeThisRound = true;
                }
                else
                {
                    MatchManager.Instance?.RefundMoney(nadePrice);
                }
            }
        }
        else
        {
            if (boughtSmokeThisRound)
            {
                weaponManager.RefundSmoke();
                MatchManager.Instance?.RefundMoney(smokePrice);
                boughtSmokeThisRound = false;
            }
            else if (!weaponManager.HasSmoke)
            {
                if (MatchManager.Instance != null && !MatchManager.Instance.TrySpendMoney(smokePrice))
                    return;

                if (weaponManager.BuySmoke())
                {
                    boughtSmokeThisRound = true;
                }
                else
                {
                    MatchManager.Instance?.RefundMoney(smokePrice);
                }
            }
        }

        RefreshShopAffordability();
    }

    private void UpdateHeaderStatus()
    {
        if (MatchManager.Instance == null) return;

        if (headerMoneyText != null)
        {
            headerMoneyText.text = $"${MatchManager.Instance.CurrentMoney}";
        }

        if (headerTimerText != null)
        {
            int secs = Mathf.CeilToInt(MatchManager.Instance.BuyTimeRemaining);
            headerTimerText.text = $"BUY TIME: {secs}s   |   [1-6] Buy / Refund   |   [B / ESC] Close";
        }
    }

    private void BuildShopUI()
    {
        Transform existing = transform.Find("WeaponShopPanel");
        if (existing != null)
        {
            Destroy(existing.gameObject);
        }

        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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

        GameObject card = new GameObject("ShopCard");
        card.layer = gameObject.layer;
        card.transform.SetParent(shopPanel.transform, false);
        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(920f, 590f);
        cardRt.anchoredPosition = Vector2.zero;

        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.07f, 0.09f, 0.12f, 0.96f);

        Outline cardBorder = card.AddComponent<Outline>();
        cardBorder.effectColor = new Color(0.95f, 0.72f, 0.2f, 0.45f);
        cardBorder.effectDistance = new Vector2(2f, -2f);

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

        CreateText("Title", card.transform, uiFont, "ARMORY  //  SELECT WEAPON", 24, FontStyle.Bold,
            new Color(0.96f, 0.78f, 0.26f, 1f), new Vector2(-235f, 255f), new Vector2(400f, 38f), TextAnchor.MiddleLeft);

        headerMoneyText = CreateText("HeaderMoney", card.transform, uiFont, "$2000", 24, FontStyle.Bold,
            new Color(0.28f, 0.94f, 0.48f, 1f), new Vector2(20f, 255f), new Vector2(160f, 38f), TextAnchor.MiddleCenter);

        headerTimerText = CreateText("Hint", card.transform, uiFont, "BUY TIME: 10.0s   |   [B / ESC] Close", 13, FontStyle.Normal,
            new Color(0.68f, 0.74f, 0.82f, 1f), new Vector2(235f, 255f), new Vector2(410f, 34f), TextAnchor.MiddleRight);

        int count = weapons != null ? Mathf.Min(weapons.Length, 6) : 0;
        for (int i = 0; i < count; i++)
        {
            int col = i % 3;
            int row = i / 3;
            float x = (col - 1) * 290f;
            float y = (row == 0 ? 105f : -120f);
            CreateWeaponCard(i, card.transform, uiFont, new Vector2(x, y));
        }

        CreateGrenadeButton(card.transform, uiFont, $"BUY NADE  ${nadePrice}  [SLOT 3]", new Vector2(-150f, -258f), true, out nadeBuyButton, out nadeBuyText);
        CreateGrenadeButton(card.transform, uiFont, $"BUY SMOKE  ${smokePrice}  [SLOT 4]", new Vector2(150f, -258f), false, out smokeBuyButton, out smokeBuyText);
        RefreshShopAffordability();
    }

    private void CreateGrenadeButton(Transform parent, Font font, string label, Vector2 pos, bool isNade, out Button btn, out Text txt)
    {
        GameObject obj = new GameObject(isNade ? "BuyNadeBtn" : "BuySmokeBtn");
        obj.layer = gameObject.layer;
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(272f, 40f);
        rt.anchoredPosition = pos;

        Image img = obj.AddComponent<Image>();
        img.color = new Color(0.14f, 0.22f, 0.18f, 0.98f);

        Outline border = obj.AddComponent<Outline>();
        border.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.6f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        btn = obj.AddComponent<Button>();
        btn.onClick.AddListener(() => OnGrenadeClicked(isNade));

        GameObject tObj = new GameObject("Label");
        tObj.layer = gameObject.layer;
        tObj.transform.SetParent(obj.transform, false);
        RectTransform tRt = tObj.AddComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = Vector2.zero;

        txt = tObj.AddComponent<Text>();
        txt.font = font;
        txt.text = label;
        txt.fontSize = 14;
        txt.fontStyle = FontStyle.Bold;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;
    }

    private void EnsureWeaponManager()
    {
        if (weaponManager == null)
        {
            if (playerShooting == null) playerShooting = FindFirstObjectByType<PlayerShooting>();
            if (playerShooting != null) weaponManager = playerShooting.GetComponent<WeaponManager>();
        }
    }

    private void RefreshShopAffordability()
    {
        EnsureWeaponManager();
        UpdateHeaderStatus();

        int count = weapons != null ? Mathf.Min(weapons.Length, 6) : 0;
        for (int i = 0; i < count; i++)
        {
            if (weaponButtons[i] == null) continue;

            int price = weapons[i].price;
            bool isBoughtThisRound = (boughtPrimaryIndexThisRound == i);
            bool canAfford = MatchManager.Instance == null || MatchManager.Instance.CanAfford(price);
            bool interactable = isBoughtThisRound || canAfford;

            weaponButtons[i].interactable = interactable;

            if (weaponCardImages[i] != null)
            {
                weaponCardImages[i].color = isBoughtThisRound
                    ? new Color(0.18f, 0.28f, 0.16f, 0.98f)
                    : (canAfford ? new Color(0.12f, 0.16f, 0.21f, 0.98f) : new Color(0.08f, 0.09f, 0.11f, 0.65f));
            }

            if (weaponIconImages[i] != null)
            {
                weaponIconImages[i].color = interactable ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.55f);
            }

            if (weaponPriceTexts[i] != null)
            {
                if (isBoughtThisRound)
                {
                    weaponPriceTexts[i].text = $"REFUND +${price}";
                    weaponPriceTexts[i].color = new Color(0.28f, 0.94f, 0.48f, 1f);
                }
                else
                {
                    weaponPriceTexts[i].text = $"${price}";
                    weaponPriceTexts[i].color = canAfford ? new Color(0.96f, 0.78f, 0.26f, 1f) : new Color(0.5f, 0.5f, 0.52f, 0.85f);
                }
            }
        }

        bool hasNade = weaponManager != null && weaponManager.HasNade;
        bool hasSmoke = weaponManager != null && weaponManager.HasSmoke;
        bool canAffordNade = MatchManager.Instance == null || MatchManager.Instance.CanAfford(nadePrice);
        bool canAffordSmoke = MatchManager.Instance == null || MatchManager.Instance.CanAfford(smokePrice);

        if (nadeBuyButton != null)
        {
            bool nadeInteractable = boughtNadeThisRound || (!hasNade && canAffordNade);
            nadeBuyButton.interactable = nadeInteractable;
            if (nadeBuyButton.TryGetComponent(out Image nImg))
            {
                nImg.color = boughtNadeThisRound
                    ? new Color(0.18f, 0.34f, 0.18f, 0.98f)
                    : (nadeInteractable ? new Color(0.14f, 0.22f, 0.18f, 0.98f) : new Color(0.10f, 0.11f, 0.13f, 0.65f));
            }
        }
        if (nadeBuyText != null)
        {
            nadeBuyText.text = boughtNadeThisRound
                ? $"NADE  [REFUND +${nadePrice}]"
                : (hasNade ? "NADE  [OWNED 1/1]" : $"BUY NADE  ${nadePrice}  [SLOT 3]");
            nadeBuyText.color = (boughtNadeThisRound || (!hasNade && canAffordNade)) ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.85f);
        }

        if (smokeBuyButton != null)
        {
            bool smokeInteractable = boughtSmokeThisRound || (!hasSmoke && canAffordSmoke);
            smokeBuyButton.interactable = smokeInteractable;
            if (smokeBuyButton.TryGetComponent(out Image sImg))
            {
                sImg.color = boughtSmokeThisRound
                    ? new Color(0.18f, 0.34f, 0.18f, 0.98f)
                    : (smokeInteractable ? new Color(0.14f, 0.22f, 0.18f, 0.98f) : new Color(0.10f, 0.11f, 0.13f, 0.65f));
            }
        }
        if (smokeBuyText != null)
        {
            smokeBuyText.text = boughtSmokeThisRound
                ? $"SMOKE  [REFUND +${smokePrice}]"
                : (hasSmoke ? "SMOKE  [OWNED 1/1]" : $"BUY SMOKE  ${smokePrice}  [SLOT 4]");
            smokeBuyText.color = (boughtSmokeThisRound || (!hasSmoke && canAffordSmoke)) ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.85f);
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
        weaponCardImages[index] = img;

        Outline border = btnObj.AddComponent<Outline>();
        border.effectColor = new Color(0.32f, 0.4f, 0.5f, 0.5f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.95f, 0.78f, 0.35f, 1f);
        cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.65f);
        cb.selectedColor = cb.highlightedColor;
        btn.colors = cb;
        weaponButtons[index] = btn;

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

        // Top-right price label
        weaponPriceTexts[index] = CreateText("Price", btnObj.transform, font, $"${entry.price}", 15, FontStyle.Bold,
            new Color(0.96f, 0.78f, 0.26f, 1f), new Vector2(40f, 84f), new Vector2(165f, 24f), TextAnchor.MiddleRight);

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
            weaponIconImages[index] = iconImg;
        }

        // Bottom weapon name & damage stats
        CreateText("Name", btnObj.transform, font, entry.displayName, 19, FontStyle.Bold,
            Color.white, new Vector2(0f, -60f), new Vector2(248f, 28f), TextAnchor.MiddleCenter);

        CreateText("Stats", btnObj.transform, font, entry.subtitle, 12, FontStyle.Normal,
            new Color(0.75f, 0.84f, 0.92f, 1f), new Vector2(0f, -84f), new Vector2(248f, 22f), TextAnchor.MiddleCenter);
    }

    private Text CreateText(string name, Transform parent, Font font, string content, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size, TextAnchor align)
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
        return txt;
    }
}
