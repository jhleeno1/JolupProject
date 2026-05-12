using UnityEngine;

/// <summary>
/// 공격과 방어의 충돌 결과에서 흐름 손실량을 계산하는 규칙의 기반 클래스입니다.
/// 전투별 흐름 공식을 교체하기 위한 계산 책임을 가집니다.
/// </summary>
public abstract class FlowRule : ScriptableObject
{
    public abstract int CalculateFlowLoss(int attackValue, int defenseValue);

    /// <summary>
    /// 흐름 손실 계산 방식을 디버그 로그에 표시할 문장으로 반환합니다.
    /// 규칙 구현이 자신의 계산 의도를 전투 로그에 함께 제공하기 위한 정보입니다.
    /// </summary>
    public virtual string GetDebugFormula(int attackValue, int defenseValue)
    {
        return $"{GetType().Name}.CalculateFlowLoss(attackValue: {attackValue}, defenseValue: {defenseValue})";
    }
}

/// <summary>
/// 방어 우위 차이를 로그 함수로 변환해 흐름 손실을 계산하는 기본 규칙입니다.
/// 작은 우위에는 명확한 손실을 주고 큰 차이는 완만하게 증가시키는 의도로 사용합니다.
/// </summary>
public class LogFlowRule : FlowRule
{
    [SerializeField, Min(0)] private int minimumLoss = 20;
    [SerializeField, Min(0)] private int maximumLoss = 45;
    [SerializeField, Min(1)] private int lossScale = 10;
    [SerializeField, Min(2)] private int logBaseDifference = 5;

    public override int CalculateFlowLoss(int attackValue, int defenseValue)
    {
        int difference = defenseValue - attackValue;
        if (difference <= 0)
            return 0;

        float rawLoss = minimumLoss + lossScale * Mathf.Log(difference) / Mathf.Log(logBaseDifference);
        int roundedLoss = Mathf.RoundToInt(rawLoss);
        return Mathf.Clamp(roundedLoss, minimumLoss, maximumLoss);
    }

    public override string GetDebugFormula(int attackValue, int defenseValue)
    {
        int difference = defenseValue - attackValue;
        if (difference <= 0)
            return $"방어값({defenseValue}) <= 공격값({attackValue}) 이므로 흐름 손실 0";

        return $"diff={difference}, round({minimumLoss} + {lossScale} * log(diff) / log({logBaseDifference})), clamp {minimumLoss}~{maximumLoss}";
    }
}
