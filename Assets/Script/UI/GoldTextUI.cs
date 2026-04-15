using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[ExecuteAlways]
public class GoldTextUI : MonoBehaviour
{
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private string format = "Gold: {0}";

    private RunEconomyManager economyManager;

    private void Awake()
    {
        ResolveTargetText();
    }

    private void OnEnable()
    {
        TryBindEconomyManager();
        Refresh();
    }

    private void Update()
    {
        if (economyManager == null)
        {
            TryBindEconomyManager();

            if (economyManager != null)
                Refresh();
        }
    }

    private void OnDisable()
    {
        UnbindEconomyManager();
    }

    public void Refresh()
    {
        UpdateText(economyManager != null ? economyManager.CurrentGold : 0);
    }

    private void TryBindEconomyManager()
    {
        if (economyManager != null)
            return;

        RunEconomyManager foundEconomyManager = FindFirstObjectByType<RunEconomyManager>();
        if (foundEconomyManager == null)
            return;

        economyManager = foundEconomyManager;
        economyManager.OnGoldChanged += HandleGoldChanged;
    }

    private void UnbindEconomyManager()
    {
        if (economyManager == null)
            return;

        economyManager.OnGoldChanged -= HandleGoldChanged;
        economyManager = null;
    }

    private void HandleGoldChanged(int gold)
    {
        UpdateText(gold);
    }

    private void UpdateText(int gold)
    {
        ResolveTargetText();

        if (targetText == null)
            return;

        targetText.text = string.Format(format, gold);
    }

    private void ResolveTargetText()
    {
        if (targetText == null)
            targetText = GetComponent<TMP_Text>();
    }
}
