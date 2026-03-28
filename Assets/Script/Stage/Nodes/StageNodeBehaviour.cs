using System.Collections;
using UnityEngine;

public abstract class StageNodeBehaviour : ScriptableObject
{
    public abstract IEnumerator Execute(StageManager stageManager, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData);
}
