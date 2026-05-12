using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "AutoAdvanceStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Auto Advance")]
public class AutoAdvanceStageNodeBehaviour : StageNodeBehaviour
{
    /// <summary>
    /// 자동 진행형 노드의 메시지, 회복, 지연 완료 흐름을 수행합니다.
    /// </summary>
    public override IEnumerator Execute(IStageExecutionContext executionContext, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        if (nodeDefinition.ShouldFullHealAlliesOnEnter())
            executionContext.GetService<IStageBattleExecutor>()?.FullHealLivingAllies();

        executionContext.UpdateDebugText(nodeDefinition.ResolveEnterMessage(nodeData));
        yield return new WaitForSeconds(Mathf.Max(0f, nodeDefinition.ResolveAutoAdvanceDelay()));

        executionContext.CompleteCurrentNode();
    }
}
