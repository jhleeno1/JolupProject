using UnityEngine;

[CreateAssetMenu(fileName = "ShopOfferData", menuName = "ScriptableData/Shop/Shop Offer Data")]
public class ShopOfferData : ScriptableObject
{
    public RewardData rewardData;
    [Min(0)] public int goldCost = 1;

    public string DisplayTitle => rewardData != null ? rewardData.DisplayTitle : name;
    public Sprite Icon => rewardData != null ? rewardData.icon : null;

    public string GetDisplayDescription()
    {
        return rewardData != null ? rewardData.GetDisplayDescription() : string.Empty;
    }
}
