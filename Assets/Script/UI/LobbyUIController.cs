using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyUIController : MonoBehaviour
{
    [Header("Stage Run Configurations")]
    [SerializeField] private List<StageRunConfiguration> stageRunConfigurations = new List<StageRunConfiguration>();

    [Header("UI Elements")]
    [SerializeField] private Button button_Chapter1;
    [SerializeField] private Button button_Tutorial;
    [SerializeField] private Button button_Continue;
    [SerializeField] private Transform stageButtonContainer;
    [SerializeField] private Button stageButtonPrefab;

    private readonly List<Button> generatedButtons = new List<Button>();

    private void OnEnable()
    {
        if (button_Chapter1 != null)
            button_Chapter1.onClick.AddListener(OnChapter1Selected);
        if (button_Tutorial != null)
            button_Tutorial.onClick.AddListener(OnTutorialSelected);
        if (button_Continue != null)
            button_Continue.onClick.AddListener(OnContinueSelected);

        BuildStageButtons();
        RefreshContinueButton();
    }

    private void OnDisable()
    {
        if (button_Chapter1 != null)
            button_Chapter1.onClick.RemoveListener(OnChapter1Selected);
        if (button_Tutorial != null)
            button_Tutorial.onClick.RemoveListener(OnTutorialSelected);
        if (button_Continue != null)
            button_Continue.onClick.RemoveListener(OnContinueSelected);

        ClearGeneratedButtons();
    }

    private void RefreshContinueButton()
    {
        if (button_Continue == null) return;

        bool hasSave = SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();
        button_Continue.interactable = hasSave;

        Debug.Log($"[LobbyUIController] Continue button: {(hasSave ? "enabled" : "disabled")}");
    }

    private void OnChapter1Selected()
    {
        StartMap(stageRunConfigurations.Count > 0 ? stageRunConfigurations[0] : null);
    }

    private void OnTutorialSelected()
    {
        StartMap(stageRunConfigurations.Count > 1 ? stageRunConfigurations[1] : null);
    }

    private void OnContinueSelected()
    {
        Debug.Log("[LobbyUIController] Continue selected. Loading save data.");

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.InGame);

        GameInitializer initializer = FindFirstObjectByType<GameInitializer>();
        if (initializer != null)
            initializer.InitializeGame(loadFromSave: true);
        else
            Debug.LogWarning("[LobbyUIController] GameInitializer was not found.");
    }

    private void StartMap(StageRunConfiguration config)
    {
        if (config == null)
        {
            Debug.LogWarning("[LobbyUIController] StageRunConfiguration is not assigned.");
            return;
        }

        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.SetRunConfiguration(config);

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.InGame);

        GameInitializer initializer = FindFirstObjectByType<GameInitializer>();
        if (initializer != null)
            initializer.InitializeGame(loadFromSave: false);
        else
            Debug.LogWarning("[LobbyUIController] GameInitializer was not found.");
    }

    private void BuildStageButtons()
    {
        ClearGeneratedButtons();

        if (stageButtonContainer == null || stageButtonPrefab == null)
            return;

        foreach (StageRunConfiguration config in stageRunConfigurations)
        {
            if (config == null)
                continue;

            Button button = Instantiate(stageButtonPrefab, stageButtonContainer);
            generatedButtons.Add(button);

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = config.name;

            StageRunConfiguration capturedConfig = config;
            button.onClick.AddListener(() => StartMap(capturedConfig));
        }
    }

    private void ClearGeneratedButtons()
    {
        foreach (Button button in generatedButtons)
        {
            if (button == null) continue;
            button.onClick.RemoveAllListeners();
            Destroy(button.gameObject);
        }

        generatedButtons.Clear();
    }
}
