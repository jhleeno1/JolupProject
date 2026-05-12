using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "RewardSelectionStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Reward Selection")]
public class RewardSelectionStageNodeBehaviour : StageNodeBehaviour
{
    /// <summary>
    /// 보상 실행 서비스를 통해 보상 선택형 노드 흐름을 수행합니다.
    /// </summary>
    public override IEnumerator Execute(IStageExecutionContext executionContext, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        IStageRewardExecutor executor = executionContext.GetService<IStageRewardExecutor>();
        if (executor == null)
        {
            executionContext.UpdateDebugText("Reward executor is missing.");
            executionContext.CompleteCurrentNode();
            yield break;
        }

        yield return executor.ExecuteRewardSelectionNode(nodeDefinition, nodeData);
    }
}
