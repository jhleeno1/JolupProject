using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "BattleStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Battle")]
public class BattleStageNodeBehaviour : StageNodeBehaviour
{
    public override IEnumerator Execute(StageManager stageManager, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        yield return stageManager.ExecuteBattleNode(nodeDefinition, nodeData);
    }
}
