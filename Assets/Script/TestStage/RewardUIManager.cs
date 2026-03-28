using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class RewardUIManager : Singleton<RewardUIManager>
{
    [Header("Popup Root")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;

    [Header("Reward Buttons")]
    [SerializeField] private List<RewardButtonUI> rewardButtons = new List<RewardButtonUI>();

    private Action<RewardData> onRewardSelected;

    public bool IsReady => popupRoot != null && rewardButtons != null && rewardButtons.Count > 0;

    protected override void Awake()
    {
        base.Awake();

        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    public void ShowRewardPopup(IReadOnlyList<RewardData> rewardOptions, Action<RewardData> onSelected, string popupTitle = null, string popupMessage = null)
    {
        onRewardSelected = onSelected;

        if (!IsReady)
        {
            Debug.LogWarning("[RewardUIManager] Popup root or reward buttons are not assigned.");
            return;
        }

        popupRoot.SetActive(true);

        if (titleText != null)
            titleText.text = string.IsNullOrWhiteSpace(popupTitle) ? "보상 선택" : popupTitle;

        if (messageText != null)
            messageText.text = string.IsNullOrWhiteSpace(popupMessage) ? "아래 보상 중 하나를 선택하세요." : popupMessage;

        for (int i = 0; i < rewardButtons.Count; i++)
        {
            RewardButtonUI buttonUI = rewardButtons[i];
            if (buttonUI == null)
                continue;

            bool canShow = rewardOptions != null && i < rewardOptions.Count;
            buttonUI.gameObject.SetActive(canShow);

            if (canShow)
                buttonUI.Setup(rewardOptions[i], HandleRewardSelected);
        }
    }

    public void HideRewardPopup()
    {
        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    private void HandleRewardSelected(RewardData rewardData)
    {
        onRewardSelected?.Invoke(rewardData);
    }
}
