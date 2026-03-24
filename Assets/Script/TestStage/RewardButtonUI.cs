using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RewardButtonUI : MonoBehaviour
{
    [Header("UI 컴포넌트")]
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    private RewardOption currentRewardOption;
    private Action<RewardOption> onClickReward;

    private void Awake()
    {
        if (selectButton == null)
            selectButton = GetComponent<Button>();

        if (selectButton != null)
        {
            selectButton.onClick.RemoveListener(HandleClick);
            selectButton.onClick.AddListener(HandleClick);
        }
    }

    public void Setup(RewardOption rewardOption, Action<RewardOption> onClick)
    {
        currentRewardOption = rewardOption;
        onClickReward = onClick;

        if (titleText != null)
            titleText.text = rewardOption != null ? rewardOption.title : "보상 없음";

        if (descriptionText != null)
            descriptionText.text = rewardOption != null ? rewardOption.description : string.Empty;

        if (selectButton != null)
            selectButton.interactable = rewardOption != null;
    }

    private void HandleClick()
    {
        if (currentRewardOption == null) return;
        onClickReward?.Invoke(currentRewardOption);
    }
}
