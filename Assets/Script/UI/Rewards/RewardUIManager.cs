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

    [Header("FX")]
    [Tooltip("보상/상점 배경 연출 컨트롤러입니다. 비워두면 팝업 루트에서 찾습니다.")]
    [SerializeField] private RewardPopupFxController fxController;

    private System.Action<RewardData> onRewardSelected;
    private System.Action<ShopOfferData> onShopOfferSelected;
    private System.Action onShopClosed;
    private PopupMode popupMode = PopupMode.None;

    private readonly List<RewardData> shownRewards = new List<RewardData>();
    private readonly List<RectTransform> activeSlotRects = new List<RectTransform>();
    private readonly List<bool> activeSlotAvailability = new List<bool>();
    private int lastSelectedSlotIndex = -1;

    public bool IsReady => popupRoot != null && rewardButtons != null && rewardButtons.Count > 0;

    protected override void Awake()
    {
        base.Awake();

        if (fxController == null && popupRoot != null)
        {
            // 씬에서 연결하지 않았어도 팝업 루트에 연출 컨트롤러를 자동으로 붙입니다. (씬 파일 수정 불필요)
            fxController = popupRoot.GetComponent<RewardPopupFxController>();
            if (fxController == null)
                fxController = popupRoot.AddComponent<RewardPopupFxController>();
        }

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
        lastSelectedSlotIndex = -1;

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

        shownRewards.Clear();
        activeSlotRects.Clear();

        for (int i = 0; i < rewardButtons.Count; i++)
        {
            RewardButtonUI buttonUI = rewardButtons[i];
            if (buttonUI == null)
                continue;

            bool canShow = rewardOptions != null && i < rewardOptions.Count;
            buttonUI.gameObject.SetActive(canShow);

            if (canShow)
            {
                buttonUI.Setup(rewardOptions[i], HandleRewardSelected);
                shownRewards.Add(rewardOptions[i]);
                activeSlotRects.Add(buttonUI.transform as RectTransform);
            }
        }

        if (fxController != null)
            fxController.PlayReward(activeSlotRects);
    }

    public void ShowShopPopup(IReadOnlyList<ShopOfferData> shopOffers, int currentGold, System.Func<ShopOfferData, bool> canPurchase, System.Action<ShopOfferData> onSelected, System.Action onClosed, string popupTitle = null, string popupMessage = null)
    {
        popupMode = PopupMode.Shop;
        onRewardSelected = null;
        onShopOfferSelected = onSelected;
        onShopClosed = onClosed;
        lastSelectedSlotIndex = -1;

        if (!IsReady)
        {
            Debug.LogWarning("[RewardUIManager] Popup root or reward buttons are not assigned.");
            return;
        }

        popupRoot.SetActive(true);
        ApplyShopButtons(shopOffers, canPurchase, popupTitle, popupMessage);

        if (fxController != null)
            fxController.PlayShop(activeSlotRects, activeSlotAvailability);
    }

    public void RefreshShopPopup(IReadOnlyList<ShopOfferData> shopOffers, int currentGold, System.Func<ShopOfferData, bool> canPurchase, string popupTitle = null, string popupMessage = null)
    {
        if (!IsReady)
            return;

        ApplyShopButtons(shopOffers, canPurchase, popupTitle, popupMessage);

        if (fxController != null && popupRoot.activeSelf)
            fxController.UpdateShop(activeSlotRects, activeSlotAvailability);
    }

    private void ApplyShopButtons(IReadOnlyList<ShopOfferData> shopOffers, System.Func<ShopOfferData, bool> canPurchase, string popupTitle, string popupMessage)
    {
        popupMode = PopupMode.Shop;

        if (titleText != null)
            titleText.text = string.IsNullOrWhiteSpace(popupTitle) ? "Shop" : popupTitle;

        if (messageText != null)
        {
            string baseMessage = string.IsNullOrWhiteSpace(popupMessage) ? "Spend gold on upgrades." : popupMessage;
            messageText.text = $"{baseMessage}\nPress Enter or Esc to leave.";
        }

        activeSlotRects.Clear();
        activeSlotAvailability.Clear();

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
                activeSlotRects.Add(buttonUI.transform as RectTransform);
                activeSlotAvailability.Add(canBuy);
            }
        }
    }

    public void HideRewardPopup()
    {
        popupMode = PopupMode.None;
        onRewardSelected = null;
        onShopOfferSelected = null;
        onShopClosed = null;

        if (popupRoot == null)
            return;

        if (fxController != null && popupRoot.activeInHierarchy)
        {
            // 연출이 끝난 뒤 팝업을 닫습니다. 그 사이 새 팝업이 열리면 연출이 취소되고 이 콜백은 호출되지 않습니다.
            fxController.PlayOutro(lastSelectedSlotIndex, () =>
            {
                if (popupMode == PopupMode.None && popupRoot != null)
                    popupRoot.SetActive(false);
            });
            return;
        }

        popupRoot.SetActive(false);
    }

    private void HandleRewardSelected(RewardData rewardData)
    {
        if (popupMode != PopupMode.Reward)
            return;

        lastSelectedSlotIndex = shownRewards.IndexOf(rewardData);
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
        lastSelectedSlotIndex = -1;
        HideRewardPopup();
        closeCallback?.Invoke();
    }
}
