using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "ShopOfferData", menuName = "ScriptableData/Shop/Shop Offer Data")]
public class ShopOfferData : ScriptableObject
{
    public string offerId;
    [FormerlySerializedAs("rewardData")] public RewardData reward;
    [FormerlySerializedAs("goldCost"), Min(0)] public int baseCost = 1;
    [Min(1)] public int stock = 1;
    [Min(0)] public int weight = 1;
    public bool isUnique;
    public bool canAppearOncePerRun;
    public List<string> stageTags = new List<string>();

    public string OfferId => string.IsNullOrWhiteSpace(offerId) ? name : offerId;
    public RewardData Reward => reward;
    public int BaseCost => Mathf.Max(0, baseCost);
    public int Stock => Mathf.Max(1, stock);
    public int Weight => Mathf.Max(0, weight);
    public bool IsUnique => isUnique;
    public bool CanAppearOncePerRun => canAppearOncePerRun;

    public string DisplayTitle => reward != null ? reward.DisplayTitle : name;
    public Sprite Icon => reward != null ? reward.icon : null;

    public string GetDisplayDescription()
    {
        return reward != null ? reward.GetDisplayDescription() : string.Empty;
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(offerId))
            offerId = name;

        baseCost = Mathf.Max(0, baseCost);
        stock = Mathf.Max(1, stock);
        weight = Mathf.Max(0, weight);
    }
}
