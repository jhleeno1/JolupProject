using UnityEngine;

/// <summary>
/// 전투 중 자원 회복, 행동 사용 비용, 흐름 손실 계산을 묶는 규칙 세트입니다.
/// 전투 진행 코드는 이 세트를 통해 계산 책임에 접근합니다.
/// </summary>
[CreateAssetMenu(fileName = "CombatRuleSet", menuName = "ScriptableObjects/Combat/Combat Rule Set")]
public class CombatRuleSet : ScriptableObject
{
    [SerializeField] private TurnResourceRule turnResourceRule;
    [SerializeField] private FlowRule flowRule;
    [SerializeField] private ActionUseCostRule actionUseCostRule;

    private static CombatRuleSet defaultRuntimeRuleSet;

    public TurnResourceRule TurnResourceRule => turnResourceRule != null ? turnResourceRule : Default.TurnResourceRule;
    public FlowRule FlowRule => flowRule != null ? flowRule : Default.FlowRule;
    public ActionUseCostRule ActionUseCostRule => actionUseCostRule != null ? actionUseCostRule : Default.ActionUseCostRule;

    /// <summary>
    /// 기본 전투에 적용되는 규칙 세트를 반환합니다.
    /// 기본 규칙은 런타임 객체로 구성되어 테스트와 전투에서 동일하게 사용할 수 있습니다.
    /// </summary>
    public static CombatRuleSet Default
    {
        get
        {
            if (defaultRuntimeRuleSet == null)
            {
                defaultRuntimeRuleSet = CreateInstance<CombatRuleSet>();
                defaultRuntimeRuleSet.name = "Default Runtime Combat Rule Set";
                defaultRuntimeRuleSet.turnResourceRule = CreateInstance<TurnResourceRule_FatigueRecoveryBySpentAmount>();
                defaultRuntimeRuleSet.flowRule = CreateInstance<LogFlowRule>();
                defaultRuntimeRuleSet.actionUseCostRule = CreateInstance<EscalatingActionUseCostRule>();
            }

            return defaultRuntimeRuleSet;
        }
    }
}
