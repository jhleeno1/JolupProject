using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class RewardUIManager : Singleton<RewardUIManager>
{
    private enum PopupMode
    {
        None,
        Reward,
        Shop
    }

    [Header("Popup Root")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;

    [Header("Reward Buttons")]
    [SerializeField] private List<RewardButtonUI> rewardButtons = new List<RewardButtonUI>();

    private System.Action<RewardData> onRewardSelected;
    private System.Action<ShopOfferData> onShopOfferSelected;
    private System.Action onShopClosed;
    private PopupMode popupMode = PopupMode.None;

    public bool IsReady => popupRoot != null && rewardButtons != null && rewardButtons.Count > 0;

    protected override void Awake()
    {
        base.Awake();

        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    private void Update()
    {
        if (popupMode != PopupMode.Shop || popupRoot == null || !popupRoot.activeSelf)
            return;

        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.wasPressedThisFrame ||
             Keyboard.current.enterKey.wasPressedThisFrame ||
             Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            CloseShopPopup();
    }

    public void ShowRewardPopup(IReadOnlyList<RewardData> rewardOptions, System.Action<RewardData> onSelected, string popupTitle = null, string popupMessage = null)
    {
        popupMode = PopupMode.Reward;
        onRewardSelected = onSelected;
        onShopOfferSelected = null;
        onShopClosed = null;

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

    public void ShowShopPopup(IReadOnlyList<ShopOfferData> shopOffers, int currentGold, System.Func<ShopOfferData, bool> canPurchase, System.Action<ShopOfferData> onSelected, System.Action onClosed, string popupTitle = null, string popupMessage = null)
    {
        popupMode = PopupMode.Shop;
        onRewardSelected = null;
        onShopOfferSelected = onSelected;
        onShopClosed = onClosed;

        if (!IsReady)
        {
            Debug.LogWarning("[RewardUIManager] Popup root or reward buttons are not assigned.");
            return;
        }

        popupRoot.SetActive(true);
        RefreshShopPopup(shopOffers, currentGold, canPurchase, popupTitle, popupMessage);
    }

    public void RefreshShopPopup(IReadOnlyList<ShopOfferData> shopOffers, int currentGold, System.Func<ShopOfferData, bool> canPurchase, string popupTitle = null, string popupMessage = null)
    {
        if (!IsReady)
            return;

        popupMode = PopupMode.Shop;

        if (titleText != null)
            titleText.text = string.IsNullOrWhiteSpace(popupTitle) ? "Shop" : popupTitle;

        if (messageText != null)
        {
            string baseMessage = string.IsNullOrWhiteSpace(popupMessage) ? "Spend gold on upgrades." : popupMessage;
            messageText.text = $"{baseMessage}\nGold: {currentGold}\nPress Enter or Esc to leave.";
        }

        for (int i = 0; i < rewardButtons.Count; i++)
        {
            RewardButtonUI buttonUI = rewardButtons[i];
            if (buttonUI == null)
                continue;

            bool canShow = shopOffers != null && i < shopOffers.Count;
            buttonUI.gameObject.SetActive(canShow);

            if (canShow)
            {
                ShopOfferData shopOffer = shopOffers[i];
                bool canBuy = canPurchase == null || canPurchase(shopOffer);
                buttonUI.SetupShop(shopOffer, canBuy, HandleShopSelected);
            }
        }
    }

    public void HideRewardPopup()
    {
        popupMode = PopupMode.None;
        onRewardSelected = null;
        onShopOfferSelected = null;
        onShopClosed = null;

        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    private void HandleRewardSelected(RewardData rewardData)
    {
        onRewardSelected?.Invoke(rewardData);
    }

    private void HandleShopSelected(ShopOfferData shopOffer)
    {
        onShopOfferSelected?.Invoke(shopOffer);
    }

    private void CloseShopPopup()
    {
        if (popupMode != PopupMode.Shop)
            return;

        System.Action closeCallback = onShopClosed;
        HideRewardPopup();
        closeCallback?.Invoke();
    }
}
