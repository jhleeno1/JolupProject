using UnityEngine;
using TMPro;

public class TestUnitUI : MonoBehaviour
{
    public TMP_Text statusText;
    private Unit unit;

    void Start()
    {
        // 프리팹에 남아있는 파괴 대기 중인 기본 Unit 컴포넌트를 무시하고, 
        // 새로 추가(AddComponent)된 실제 유닛(Unit_Player 또는 Unit_Enemy)을 찾습니다.
        Unit[] units = GetComponentsInParent<Unit>();
        foreach (Unit u in units)
        {
            // 타입이 정확히 부모인 Unit이 아닌 하위 클래스인 것을 찾음
            if (u.GetType() != typeof(Unit))
            {
                unit = u;
                break;
            }
        }
        
        if (unit != null)
        {
            unit.OnStatusChanged += UpdateUI; // 상태 변경 이벤트 구독
            UpdateUI(); // 초기 상태 반영을 위해 1회 수동 호출
        }
    }

    void OnDestroy()
    {
        if (unit != null)
        {
            unit.OnStatusChanged -= UpdateUI; // 메모리 누수 방지를 위한 구독 해제
        }
    }

    void UpdateUI()
    {
        if (unit == null || statusText == null) return;

        string defendingText = unit.isDefending ? "\n<color=#FFD700>[Defending]</color>" : "";
        string shieldText = unit.currentShield > 0 ? $"\nShield: {unit.currentShield}" : "";
        statusText.text = $"HP: {unit.currentHp} / {unit.maxHp}\nFatigue: {unit.currentFatigue} / {unit.maxFatigue}\nFlow: {Mathf.Max(0, unit.currentFlow)}{shieldText}{defendingText}";
    }
}
