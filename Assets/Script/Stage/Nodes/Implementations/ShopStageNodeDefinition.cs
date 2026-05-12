using UnityEngine;

[CreateAssetMenu(fileName = "ShopStageNode", menuName = "ScriptableData/Stage/Shop Stage Node")]
public class ShopStageNodeDefinition : StageNodeDefinition
{
    [Header("Shop")]
    [SerializeField] private string popupTitle = "Shop";
    [SerializeField] private string popupMessage = "Spend gold on upgrades.";
    [SerializeField] private ShopPoolData shopPoolOverride;

    public override ShopPoolData ResolveShopPool(IStageExecutionContext executionContext, int stageNumber)
    {
        return shopPoolOverride != null ? shopPoolOverride : base.ResolveShopPool(executionContext, stageNumber);
    }

    public override string ResolvePopupTitle()
    {
        return string.IsNullOrWhiteSpace(popupTitle) ? base.ResolvePopupTitle() : popupTitle;
    }

    public override string ResolvePopupMessage()
    {
        return string.IsNullOrWhiteSpace(popupMessage) ? base.ResolvePopupMessage() : popupMessage;
    }
}
