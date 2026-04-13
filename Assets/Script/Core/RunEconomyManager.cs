using UnityEngine;

public class RunEconomyManager : Singleton<RunEconomyManager>
{
    [SerializeField, Min(0)] private int currentGold;

    public int CurrentGold => currentGold;

    public event System.Action<int> OnGoldChanged;

    public void ResetRun()
    {
        SetGold(0);
    }

    public void InitializeFromLoad(int gold)
    {
        SetGold(gold);
    }

    public bool CanAfford(int amount)
    {
        return amount <= currentGold;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0)
            return;

        SetGold(currentGold + amount);
        Debug.Log($"[RunEconomyManager] Gained {amount} gold. Current gold: {currentGold}");
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0 || !CanAfford(amount))
            return false;

        SetGold(currentGold - amount);
        Debug.Log($"[RunEconomyManager] Spent {amount} gold. Current gold: {currentGold}");
        return true;
    }

    private void SetGold(int value)
    {
        int nextGold = Mathf.Max(0, value);
        currentGold = nextGold;
        OnGoldChanged?.Invoke(currentGold);
    }
}
