using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "BattleStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Battle")]
public class BattleStageNodeBehaviour : StageNodeBehaviour
{
    /// <summary>
    /// 전투 실행 서비스를 통해 전투형 노드 흐름을 수행합니다.
    /// </summary>
    public override IEnumerator Execute(IStageExecutionContext executionContext, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        IStageBattleExecutor executor = executionContext.GetService<IStageBattleExecutor>();
        if (executor == null)
        {
            executionContext.UpdateDebugText("Battle executor is missing.");
            executionContext.CompleteCurrentNode();
            yield break;
        }

        yield return executor.ExecuteBattleNode(nodeDefinition, nodeData);
    }
}
