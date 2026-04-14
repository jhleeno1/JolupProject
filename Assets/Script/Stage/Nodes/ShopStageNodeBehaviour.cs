using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Shop")]
public class ShopStageNodeBehaviour : StageNodeBehaviour
{
    public override IEnumerator Execute(StageManager stageManager, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        yield return stageManager.ExecuteShopNode(nodeDefinition, nodeData);
    }
}
