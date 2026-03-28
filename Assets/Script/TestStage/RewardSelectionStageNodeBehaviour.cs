using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "RewardSelectionStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Reward Selection")]
public class RewardSelectionStageNodeBehaviour : StageNodeBehaviour
{
    public override IEnumerator Execute(StageManager stageManager, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        yield return stageManager.ExecuteRewardSelectionNode(nodeDefinition, nodeData);
    }
}
