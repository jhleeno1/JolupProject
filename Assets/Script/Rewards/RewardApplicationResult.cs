using System;

[Serializable]
public class RewardApplicationResult
{
    public bool canApply;
    public string failureReason;
    public string successMessage;

    public bool CanApply => canApply;

    public static RewardApplicationResult Success(string successMessage = "")
    {
        return new RewardApplicationResult
        {
            canApply = true,
            successMessage = successMessage ?? string.Empty,
            failureReason = string.Empty
        };
    }

    public static RewardApplicationResult Failure(string failureReason)
    {
        return new RewardApplicationResult
        {
            canApply = false,
            failureReason = failureReason ?? string.Empty,
            successMessage = string.Empty
        };
    }
}
