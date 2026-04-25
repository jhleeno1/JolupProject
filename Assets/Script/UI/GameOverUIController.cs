using UnityEngine;
using UnityEngine.UI;

public class GameOverUIController : MonoBehaviour
{
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button button_ReturnToHub;
    [SerializeField] private Button button_RestartStage;

    private bool listenersRegistered;

    public static GameOverUIController CreateRuntimeInstance()
    {
        GameObject canvasObject = new GameObject("Runtime Game Over Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject panel = new GameObject("Game Over Panel");
        panel.transform.SetParent(canvasObject.transform, false);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.72f);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Text title = CreateText(panel.transform, "Game Over", 34, TextAnchor.MiddleCenter);
        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.25f, 0.58f);
        titleRect.anchorMax = new Vector2(0.75f, 0.72f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        Button returnButton = CreateButton(panel.transform, "Return to Hub", new Vector2(0.35f, 0.42f), new Vector2(0.65f, 0.52f));
        Button restartButton = CreateButton(panel.transform, "Restart Same Stage", new Vector2(0.35f, 0.28f), new Vector2(0.65f, 0.38f));

        GameOverUIController controller = canvasObject.AddComponent<GameOverUIController>();
        controller.panelRoot = panel;
        controller.button_ReturnToHub = returnButton;
        controller.button_RestartStage = restartButton;
        controller.RegisterButtonListeners();
        return controller;
    }

    private void Awake()
    {
        Hide();
    }

    private void OnEnable()
    {
        RegisterButtonListeners();
    }

    private void OnDisable()
    {
        UnregisterButtonListeners();
    }

    public void Show()
    {
        RegisterButtonListeners();

        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void ReturnToHub()
    {
        Hide();
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ReturnToLobby();
    }

    private void RestartStage()
    {
        Hide();
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.RestartCurrentRun();
    }

    private void RegisterButtonListeners()
    {
        if (listenersRegistered)
            return;

        if (button_ReturnToHub == null && button_RestartStage == null)
            return;

        if (button_ReturnToHub != null)
            button_ReturnToHub.onClick.AddListener(ReturnToHub);

        if (button_RestartStage != null)
            button_RestartStage.onClick.AddListener(RestartStage);

        listenersRegistered = true;
    }

    private void UnregisterButtonListeners()
    {
        if (!listenersRegistered)
            return;

        if (button_ReturnToHub != null)
            button_ReturnToHub.onClick.RemoveListener(ReturnToHub);

        if (button_RestartStage != null)
            button_RestartStage.onClick.RemoveListener(RestartStage);

        listenersRegistered = false;
    }

    private static Button CreateButton(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.92f, 0.92f, 0.92f, 1f);
        Button button = buttonObject.AddComponent<Button>();

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text text = CreateText(buttonObject.transform, label, 18, TextAnchor.MiddleCenter);
        text.color = Color.black;
        RectTransform textRect = text.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return button;
    }

    private static Text CreateText(Transform parent, string text, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(text + " Text");
        textObject.transform.SetParent(parent, false);
        Text label = textObject.AddComponent<Text>();
        label.text = text;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.color = Color.white;
        return label;
    }
}
