using System;

[Serializable]
public class RewardOption
{
    public RewardType rewardType;
    public string title;
    public string description;
    public int amount;
    public int secondaryAmount;
    public string resourceKey;

    public RewardOption(RewardType rewardType, string title, string description, int amount, int secondaryAmount = 0, string resourceKey = "")
    {
        this.rewardType = rewardType;
        this.title = title;
        this.description = description;
        this.amount = amount;
        this.secondaryAmount = secondaryAmount;
        this.resourceKey = resourceKey;
    }
}
