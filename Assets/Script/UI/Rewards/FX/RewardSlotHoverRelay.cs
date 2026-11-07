using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 보상/상점 버튼에 마우스가 올라가거나 선택됐을 때 연출 컨트롤러에 알려 해당 빛무리/빛길을 강조합니다.
/// RewardPopupFxController가 런타임에 자동으로 붙입니다.
/// </summary>
[DisallowMultipleComponent]
public class RewardSlotHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    private RewardPopupFxController owner;
    private int slotIndex;

    public void Bind(RewardPopupFxController controller, int index)
    {
        owner = controller;
        slotIndex = index;
    }

    public void OnPointerEnter(PointerEventData eventData) => Notify(true);
    public void OnPointerExit(PointerEventData eventData) => Notify(false);
    public void OnSelect(BaseEventData eventData) => Notify(true);
    public void OnDeselect(BaseEventData eventData) => Notify(false);

    private void OnDisable() => Notify(false);

    private void Notify(bool hovered)
    {
        if (owner != null)
            owner.SetHoveredSlot(slotIndex, hovered);
    }
}
