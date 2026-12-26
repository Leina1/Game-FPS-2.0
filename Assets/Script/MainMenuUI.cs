using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    private Button[] diffButtons = new Button[3];
    private Button[] bossCountButtons = new Button[3];
    private Button[] maxRoundsButtons = new Button[3];

    private static readonly Color ActiveBtnColor = new Color(0.96f, 0.74f, 0.2f, 1f);
    private static readonly Color InactiveBtnColor = new Color(0.14f, 0.18f, 0.24f, 0.98f);
    private static readonly Color ActiveTextColor = new Color(0.06f, 0.08f, 0.1f, 1f);
    private static readonly Color InactiveTextColor = Color.white;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        EnsureEventSystem();
        BuildMenuUI();
        RefreshOptionHighlights();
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

    public void OnPlayClicked()
    {
        GameMatchConfig.IsTrainingMode = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene("GameScene");
    }

    public void OnTrainingClicked()
    {
        GameMatchConfig.IsTrainingMode = true;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene("GameScene");
    }

    public void OnExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BuildMenuUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasObj = new GameObject("MainMenu_Canvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // Solid opaque dark tactical background (no game scene behind it)
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRt = bg.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.04f, 0.05f, 0.08f, 1f);

        GameObject card = new GameObject("MenuCard");
        card.transform.SetParent(bg.transform, false);
        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(660f, 560f);
        cardRt.anchoredPosition = Vector2.zero;

        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.07f, 0.09f, 0.12f, 1f);

        Outline cardBorder = card.AddComponent<Outline>();
        cardBorder.effectColor = new Color(0.96f, 0.74f, 0.2f, 0.6f);
        cardBorder.effectDistance = new Vector2(2f, -2f);

        CreateText("Title", card.transform, font, "TACTICAL FPS  //  MAIN MENU", 32, FontStyle.Bold,
            new Color(0.96f, 0.78f, 0.26f, 1f), new Vector2(0f, 220f), new Vector2(600f, 48f), TextAnchor.MiddleCenter);

        // 1. Difficulty
        CreateText("DiffLabel", card.transform, font, "ĐỘ KHÓ (BOSS HP)", 15, FontStyle.Bold,
            new Color(0.75f, 0.84f, 0.92f, 1f), new Vector2(0f, 148f), new Vector2(540f, 26f), TextAnchor.MiddleLeft);
        diffButtons[0] = CreateOptionButton(card.transform, font, "EASY (100 HP)", new Vector2(-180f, 108f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedDifficulty = GameMatchConfig.Difficulty.Easy; RefreshOptionHighlights(); });
        diffButtons[1] = CreateOptionButton(card.transform, font, "MEDIUM (150 HP)", new Vector2(0f, 108f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedDifficulty = GameMatchConfig.Difficulty.Medium; RefreshOptionHighlights(); });
        diffButtons[2] = CreateOptionButton(card.transform, font, "HARD (200 HP)", new Vector2(180f, 108f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedDifficulty = GameMatchConfig.Difficulty.Hard; RefreshOptionHighlights(); });

        // 2. Boss Count
        CreateText("BossLabel", card.transform, font, "SỐ LƯỢNG BOSS", 15, FontStyle.Bold,
            new Color(0.75f, 0.84f, 0.92f, 1f), new Vector2(0f, 45f), new Vector2(540f, 26f), TextAnchor.MiddleLeft);
        bossCountButtons[0] = CreateOptionButton(card.transform, font, "3 BOSS", new Vector2(-180f, 5f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedBossCount = 3; RefreshOptionHighlights(); });
        bossCountButtons[1] = CreateOptionButton(card.transform, font, "5 BOSS", new Vector2(0f, 5f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedBossCount = 5; RefreshOptionHighlights(); });
        bossCountButtons[2] = CreateOptionButton(card.transform, font, "7 BOSS", new Vector2(180f, 5f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedBossCount = 7; RefreshOptionHighlights(); });

        // 3. Max Rounds
        CreateText("RoundLabel", card.transform, font, "SỐ ROUND THẮNG TỐI ĐA", 15, FontStyle.Bold,
            new Color(0.75f, 0.84f, 0.92f, 1f), new Vector2(0f, -58f), new Vector2(540f, 26f), TextAnchor.MiddleLeft);
        maxRoundsButtons[0] = CreateOptionButton(card.transform, font, "5 ROUNDS", new Vector2(-180f, -98f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedMaxRounds = 5; RefreshOptionHighlights(); });
        maxRoundsButtons[1] = CreateOptionButton(card.transform, font, "7 ROUNDS", new Vector2(0f, -98f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedMaxRounds = 7; RefreshOptionHighlights(); });
        maxRoundsButtons[2] = CreateOptionButton(card.transform, font, "9 ROUNDS", new Vector2(180f, -98f), new Vector2(170f, 44f), () => { GameMatchConfig.SelectedMaxRounds = 9; RefreshOptionHighlights(); });

        // Play, Training & Exit
        CreateActionButton(card.transform, font, "CHƠI", new Vector2(-190f, -195f), new Vector2(175f, 56f),
            new Color(0.18f, 0.62f, 0.30f, 1f), OnPlayClicked);
        CreateActionButton(card.transform, font, "PHÒNG TẬP", new Vector2(0f, -195f), new Vector2(180f, 56f),
            new Color(0.18f, 0.45f, 0.72f, 1f), OnTrainingClicked);
        CreateActionButton(card.transform, font, "THOÁT", new Vector2(190f, -195f), new Vector2(175f, 56f),
            new Color(0.68f, 0.18f, 0.18f, 1f), OnExitClicked);
    }

    private void RefreshOptionHighlights()
    {
        SetButtonSelected(diffButtons[0], GameMatchConfig.SelectedDifficulty == GameMatchConfig.Difficulty.Easy);
        SetButtonSelected(diffButtons[1], GameMatchConfig.SelectedDifficulty == GameMatchConfig.Difficulty.Medium);
        SetButtonSelected(diffButtons[2], GameMatchConfig.SelectedDifficulty == GameMatchConfig.Difficulty.Hard);

        SetButtonSelected(bossCountButtons[0], GameMatchConfig.SelectedBossCount == 3);
        SetButtonSelected(bossCountButtons[1], GameMatchConfig.SelectedBossCount == 5);
        SetButtonSelected(bossCountButtons[2], GameMatchConfig.SelectedBossCount == 7);

        SetButtonSelected(maxRoundsButtons[0], GameMatchConfig.SelectedMaxRounds == 5);
        SetButtonSelected(maxRoundsButtons[1], GameMatchConfig.SelectedMaxRounds == 7);
        SetButtonSelected(maxRoundsButtons[2], GameMatchConfig.SelectedMaxRounds == 9);
    }

    private void SetButtonSelected(Button btn, bool selected)
    {
        if (btn == null) return;
        if (btn.TryGetComponent(out Image img)) img.color = selected ? ActiveBtnColor : InactiveBtnColor;
        Text txt = btn.GetComponentInChildren<Text>();
        if (txt != null) txt.color = selected ? ActiveTextColor : InactiveTextColor;
    }

    private Button CreateOptionButton(Transform parent, Font font, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject($"Btn_{label}");
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.color = InactiveBtnColor;
        Outline border = obj.AddComponent<Outline>();
        border.effectColor = new Color(0.45f, 0.55f, 0.65f, 0.5f);
        border.effectDistance = new Vector2(1f, -1f);

        Button btn = obj.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        CreateText("Text", obj.transform, font, label, 15, FontStyle.Bold, Color.white, Vector2.zero, size, TextAnchor.MiddleCenter);
        return btn;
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
