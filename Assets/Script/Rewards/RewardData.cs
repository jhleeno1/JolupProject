using System;
using UnityEngine;

[CreateAssetMenu(fileName = "RewardData", menuName = "ScriptableData/Rewards/Reward Data")]
public class RewardData : ScriptableObject
{
    [Header("Core")]
    public RewardType rewardType;
    public string title;

    [TextArea(2, 5)]
    public string description;

    [Header("Values")]
    public int amount;
    public int secondaryAmount;
    public string resourceKey;
    public Action actionReward;

    [Header("Presentation")]
    public Sprite icon;

    public string DisplayTitle => string.IsNullOrWhiteSpace(title) ? name : title;

    public string GetDisplayDescription()
    {
        if (string.IsNullOrWhiteSpace(description))
            return string.Empty;

        try
        {
            return string.Format(description, amount, secondaryAmount, resourceKey);
        }
        catch (FormatException)
        {
            return description;
        }
    }
}
