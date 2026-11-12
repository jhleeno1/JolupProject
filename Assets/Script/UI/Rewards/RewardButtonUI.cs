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
    private ShopOfferData currentShopOffer;
    private Action<ShopOfferData> onClickShopOffer;
    private bool isShopMode;

    public TMP_Text TitleText => titleText;
    public TMP_Text DescriptionText => descriptionText;
    public Image IconImage => iconImage;
    public Button SelectButton => selectButton;
    /// <summary>상점 모드일 때 표시 중인 상품입니다. 보상 모드에서는 null입니다.</summary>
    public ShopOfferData CurrentShopOffer => isShopMode ? currentShopOffer : null;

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
        isShopMode = false;
        currentRewardData = rewardData;
        onClickReward = onClick;
        currentShopOffer = null;
        onClickShopOffer = null;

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

    public void SetupShop(ShopOfferData shopOffer, bool canPurchase, Action<ShopOfferData> onClick)
    {
        isShopMode = true;
        currentRewardData = null;
        onClickReward = null;
        currentShopOffer = shopOffer;
        onClickShopOffer = onClick;

        if (titleText != null)
            titleText.text = shopOffer != null ? shopOffer.DisplayTitle : "Shop Offer";

        if (descriptionText != null)
        {
            string description = shopOffer != null ? shopOffer.GetDisplayDescription() : string.Empty;
            if (!string.IsNullOrWhiteSpace(description))
                description += "\n";

            if (shopOffer != null)
                description += $"Cost: {shopOffer.BaseCost} Gold";

            if (shopOffer != null && !canPurchase)
                description += "\nUnavailable.";

            descriptionText.text = description;
        }

        if (iconImage != null)
        {
            iconImage.sprite = shopOffer != null ? shopOffer.Icon : null;
            iconImage.enabled = shopOffer != null && shopOffer.Icon != null;
        }

        if (selectButton != null)
            selectButton.interactable = shopOffer != null && canPurchase;
    }

    private void HandleClick()
    {
        if (isShopMode)
        {
            if (currentShopOffer == null)
                return;

            onClickShopOffer?.Invoke(currentShopOffer);
            return;
        }

        if (currentRewardData == null)
            return;

        onClickReward?.Invoke(currentRewardData);
    }
}
