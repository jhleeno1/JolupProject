using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "AutoAdvanceStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Auto Advance")]
public class AutoAdvanceStageNodeBehaviour : StageNodeBehaviour
{
    public override IEnumerator Execute(StageManager stageManager, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        yield return stageManager.ExecuteAutoAdvanceNode(nodeDefinition, nodeData);
    }
}
