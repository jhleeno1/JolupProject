using System.Collections;
using UnityEngine;

public abstract class StageNodeBehaviour : ScriptableObject
{
    /// <summary>
    /// 노드 실행 컨텍스트와 노드 정의를 사용해 실행 흐름을 수행합니다.
    /// </summary>
    public abstract IEnumerator Execute(IStageExecutionContext executionContext, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData);
}
