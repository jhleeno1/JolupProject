using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RewardButtonUI : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image iconImage;

    private RewardData currentRewardData;
    private Action<RewardData> onClickReward;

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

    public void Setup(RewardData rewardData, Action<RewardData> onClick)
    {
        currentRewardData = rewardData;
        onClickReward = onClick;

        if (titleText != null)
            titleText.text = rewardData != null ? rewardData.DisplayTitle : "보상 없음";

        if (descriptionText != null)
            descriptionText.text = rewardData != null ? rewardData.GetDisplayDescription() : string.Empty;

        if (iconImage != null)
        {
            iconImage.sprite = rewardData != null ? rewardData.icon : null;
            iconImage.enabled = rewardData != null && rewardData.icon != null;
        }

        if (selectButton != null)
            selectButton.interactable = rewardData != null;
    }

    private void HandleClick()
    {
        if (currentRewardData == null)
            return;

        onClickReward?.Invoke(currentRewardData);
    }
}
