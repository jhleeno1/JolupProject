using System;
using System.Collections.Generic;

public class RunShopStateRepository : Singleton<RunShopStateRepository>
{
    private readonly List<ShopNodeState> shopStates = new List<ShopNodeState>();

    public void ResetRun()
    {
        shopStates.Clear();
    }

    public ShopNodeState GetOrCreateState(int stageNumber, string nodeId, ShopPoolData pool)
    {
        if (TryGetState(stageNumber, nodeId, out ShopNodeState existingState))
            return existingState;

        ShopNodeState state = new ShopNodeState
        {
            stageNumber = stageNumber,
            nodeId = nodeId ?? string.Empty,
            isVisited = false
        };

        shopStates.Add(state);
        return state;
    }

    public bool TryGetState(int stageNumber, string nodeId, out ShopNodeState state)
    {
        for (int i = 0; i < shopStates.Count; i++)
        {
            ShopNodeState current = shopStates[i];
            if (current == null)
                continue;

            if (current.stageNumber == stageNumber && current.nodeId == (nodeId ?? string.Empty))
            {
                state = current;
                return true;
            }
        }

        state = null;
        return false;
    }

    public bool HasOfferAppearedThisRun(string offerId)
    {
        if (string.IsNullOrWhiteSpace(offerId))
            return false;

        for (int i = 0; i < shopStates.Count; i++)
        {
            ShopNodeState current = shopStates[i];
            if (current == null)
                continue;

            for (int j = 0; j < current.rolledOfferIds.Count; j++)
            {
                if (string.Equals(current.rolledOfferIds[j], offerId, StringComparison.Ordinal))
                    return true;
            }
        }

        return false;
    }

    public List<ShopNodeState> ExportStates()
    {
        List<ShopNodeState> exportedStates = new List<ShopNodeState>(shopStates.Count);
        for (int i = 0; i < shopStates.Count; i++)
        {
            if (shopStates[i] != null)
                exportedStates.Add(shopStates[i].Clone());
        }

        return exportedStates;
    }

    public void ImportStates(List<ShopNodeState> states)
    {
        shopStates.Clear();

        if (states == null)
            return;

        for (int i = 0; i < states.Count; i++)
        {
            if (states[i] != null)
                shopStates.Add(states[i].Clone());
        }
    }
}
