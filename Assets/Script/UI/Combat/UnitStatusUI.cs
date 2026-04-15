using UnityEngine;
using TMPro;

public class UnitStatusUI : MonoBehaviour
{
    public TMP_Text statusText;
    private Unit unit;

    // 비주얼 재생 중 OnStatusChanged를 무시하기 위한 플래그
    private bool isInVisualPlayback = false;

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
            unit.OnStatusChanged += HandleStatusChanged; // 상태 변경 이벤트 구독
            UpdateUI(); // 초기 상태 반영을 위해 1회 수동 호출
        }

        // BattleVisualManager 이벤트 구독
        SubscribeVisualEvents();
    }

    void OnDestroy()
    {
        if (unit != null)
        {
            unit.OnStatusChanged -= HandleStatusChanged; // 메모리 누수 방지를 위한 구독 해제
        }

        UnsubscribeVisualEvents();
    }

    private void SubscribeVisualEvents()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.VisualManager != null)
        {
            var vm = BattleManager.Instance.VisualManager;
            vm.OnVisualsStarted += HandleVisualsStarted;
            vm.OnVisualsEnded += HandleVisualsEnded;
            vm.OnVisualStatusUpdate += HandleVisualStatusUpdate;
        }
    }

    private void UnsubscribeVisualEvents()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.VisualManager != null)
        {
            var vm = BattleManager.Instance.VisualManager;
            vm.OnVisualsStarted -= HandleVisualsStarted;
            vm.OnVisualsEnded -= HandleVisualsEnded;
            vm.OnVisualStatusUpdate -= HandleVisualStatusUpdate;
        }
    }

    private void HandleVisualsStarted()
    {
        isInVisualPlayback = true;
    }

    private void HandleVisualsEnded()
    {
        isInVisualPlayback = false;
        UpdateUI(); // 실제 Unit 값으로 강제 동기화
    }

    private void HandleVisualStatusUpdate(VisualEvent evt)
    {
        if (unit == null || statusText == null) return;

        // 이 유닛이 이벤트의 source 또는 target인 경우에만 갱신
        if (evt.sourceUnit == unit)
        {
            UpdateUIFromSnapshot(evt.sourceHp, evt.sourceFatigue, evt.sourceFlow);
        }
        else if (evt.targetUnit == unit)
        {
            UpdateUIFromSnapshot(evt.targetHp, evt.targetFatigue, evt.targetFlow);
        }
    }

    /// <summary>
    /// OnStatusChanged 핸들러: 비주얼 재생 중이면 무시합니다.
    /// </summary>
    private void HandleStatusChanged()
    {
        if (isInVisualPlayback) return;
        UpdateUI();
    }

    /// <summary>
    /// 스냅샷 값으로 UI를 직접 갱신합니다 (비주얼 재생 중 사용).
    /// </summary>
    private void UpdateUIFromSnapshot(int hp, int fatigue, int flow)
    {
        if (unit == null || statusText == null) return;

        string defendingText = unit.isDefending ? "\n<color=#FFD700>[Defending]</color>" : "";
        statusText.text = $"HP: {hp} / {unit.maxHp}\nFatigue: {fatigue} / {unit.maxFatigue}\nFlow: {Mathf.Max(0, flow)}{defendingText}";
    }

    void UpdateUI()
    {
        if (unit == null || statusText == null) return;

        string defendingText = unit.isDefending ? "\n<color=#FFD700>[Defending]</color>" : "";
        statusText.text = $"HP: {unit.currentHp} / {unit.maxHp}\nFatigue: {unit.currentFatigue} / {unit.maxFatigue}\nFlow: {Mathf.Max(0, unit.currentFlow)}{defendingText}";
    }
}
