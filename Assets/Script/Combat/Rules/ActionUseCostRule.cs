using UnityEngine;

/// <summary>
/// 행동이 실제로 사용되는 순간의 피로도 소모량을 계산하는 규칙의 기반 클래스입니다.
/// 예정 단계의 비용과 실행 단계의 지불 비용을 분리하기 위한 계산 책임을 가집니다.
/// </summary>
public abstract class ActionUseCostRule : ScriptableObject
{
    public abstract int CalculateUseCost(ActionInstance actionInstance, Unit user, int useIndex);
}

/// <summary>
/// 한 턴의 실제 행동 사용 순서가 기준치를 넘으면 뒤쪽 행동의 비용을 점점 증가시키는 기본 규칙입니다.
/// 많은 행동을 한 턴에 몰아 쓰는 선택에 누적 부담을 부여합니다.
/// </summary>
public class EscalatingActionUseCostRule : ActionUseCostRule
{
    [SerializeField, Min(1)] private int freeUseCount = 7;
    [SerializeField, Min(0)] private int extraCostPerOveruseStep = 2;

    public override int CalculateUseCost(ActionInstance actionInstance, Unit user, int useIndex)
    {
        if (actionInstance == null)
            return 0;

        int overuseCount = Mathf.Max(0, useIndex - freeUseCount);
        return actionInstance.currentCost + overuseCount * extraCostPerOveruseStep;
    }
}
