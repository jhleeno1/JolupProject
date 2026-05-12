using System.Collections;

/// <summary>
/// 보상형 노드 실행과 보상 적용을 담당하는 서비스 계약입니다.
/// </summary>
public interface IStageRewardExecutor
{
    /// <summary>
    /// 보상 선택형 노드의 실행 흐름을 시작합니다.
    /// </summary>
    IEnumerator ExecuteRewardSelectionNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData);

    /// <summary>
    /// 스테이지 번호에 맞는 보상 풀을 반환합니다.
    /// </summary>
    RewardPoolData ResolveRewardPool(int stage);

    /// <summary>
    /// 보상 적용 가능 여부를 판단합니다.
    /// </summary>
    RewardApplicationResult CanApplyReward(RewardData rewardData);

    /// <summary>
    /// 보상을 실제 런 상태에 적용합니다.
    /// </summary>
    RewardApplicationResult ApplyReward(RewardData rewardData);
}
