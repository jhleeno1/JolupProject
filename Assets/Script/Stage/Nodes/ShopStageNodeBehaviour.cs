using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Shop")]
public class ShopStageNodeBehaviour : StageNodeBehaviour
{
    /// <summary>
    /// 상점 실행 서비스를 통해 상점형 노드 흐름을 수행합니다.
    /// </summary>
    public override IEnumerator Execute(IStageExecutionContext executionContext, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        IStageShopExecutor executor = executionContext.GetService<IStageShopExecutor>();
        if (executor == null)
        {
            executionContext.UpdateDebugText("Shop executor is missing.");
            executionContext.CompleteCurrentNode();
            yield break;
        }

        yield return executor.ExecuteShopNode(nodeDefinition, nodeData);
    }
}
