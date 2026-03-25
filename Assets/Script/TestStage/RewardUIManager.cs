using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class RewardUIManager : Singleton<RewardUIManager>
{
    [Header("팝업 루트")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;

    [Header("보상 버튼")]
    [SerializeField] private List<RewardButtonUI> rewardButtons = new List<RewardButtonUI>();

    private Action<RewardOption> onRewardSelected;
    public bool IsReady => popupRoot != null && rewardButtons != null && rewardButtons.Count > 0;

    protected override void Awake()
    {
        base.Awake();

        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    public void ShowRewardPopup(IReadOnlyList<RewardOption> rewardOptions, Action<RewardOption> onSelected)
    {
        onRewardSelected = onSelected;

        if (!IsReady)
        {
            Debug.LogWarning("[RewardUIManager] popupRoot 또는 rewardButtons 연결이 완료되지 않았습니다.");
            return;
        }

        if (popupRoot != null)
            popupRoot.SetActive(true);

        if (titleText != null)
            titleText.text = "보상 선택";

        if (messageText != null)
            messageText.text = "아래 보상 중 하나를 선택하세요.";

        for (int i = 0; i < rewardButtons.Count; i++)
        {
            RewardButtonUI buttonUI = rewardButtons[i];
            if (buttonUI == null) continue;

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

    private void HandleRewardSelected(RewardOption rewardOption)
    {
        onRewardSelected?.Invoke(rewardOption);
    }
}
