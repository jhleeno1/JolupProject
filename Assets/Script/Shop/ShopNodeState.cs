using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ShopOfferStockState
{
    public string offerId;
    public int remainingStock;

    public ShopOfferStockState Clone()
    {
        return new ShopOfferStockState
        {
            offerId = offerId,
            remainingStock = remainingStock
        };
    }
}

[Serializable]
public class ShopNodeState
{
    public int stageNumber;
    public string nodeId;
    public bool isVisited;
    public List<string> rolledOfferIds = new List<string>();
    public List<string> purchasedOfferIds = new List<string>();
    public List<ShopOfferStockState> remainingStocks = new List<ShopOfferStockState>();

    public int GetRemainingStock(string offerId)
    {
        if (string.IsNullOrWhiteSpace(offerId))
            return 0;

        for (int i = 0; i < remainingStocks.Count; i++)
        {
            ShopOfferStockState stockState = remainingStocks[i];
            if (stockState != null && string.Equals(stockState.offerId, offerId, StringComparison.Ordinal))
                return Mathf.Max(0, stockState.remainingStock);
        }

        return 0;
    }

    public void SetRemainingStock(string offerId, int stock)
    {
        if (string.IsNullOrWhiteSpace(offerId))
            return;

        int nextStock = Mathf.Max(0, stock);

        for (int i = 0; i < remainingStocks.Count; i++)
        {
            ShopOfferStockState stockState = remainingStocks[i];
            if (stockState == null || !string.Equals(stockState.offerId, offerId, StringComparison.Ordinal))
                continue;

            stockState.remainingStock = nextStock;
            return;
        }

        remainingStocks.Add(new ShopOfferStockState
        {
            offerId = offerId,
            remainingStock = nextStock
        });
    }

    public bool HasPurchased(string offerId)
    {
        if (string.IsNullOrWhiteSpace(offerId))
            return false;

        for (int i = 0; i < purchasedOfferIds.Count; i++)
        {
            if (string.Equals(purchasedOfferIds[i], offerId, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    public void MarkPurchased(string offerId)
    {
        if (string.IsNullOrWhiteSpace(offerId) || HasPurchased(offerId))
            return;

        purchasedOfferIds.Add(offerId);
    }

    public ShopNodeState Clone()
    {
        ShopNodeState copy = new ShopNodeState
        {
            stageNumber = stageNumber,
            nodeId = nodeId,
            isVisited = isVisited
        };

        copy.rolledOfferIds.AddRange(rolledOfferIds);
        copy.purchasedOfferIds.AddRange(purchasedOfferIds);

        for (int i = 0; i < remainingStocks.Count; i++)
        {
            if (remainingStocks[i] != null)
                copy.remainingStocks.Add(remainingStocks[i].Clone());
        }

        return copy;
    }
}
