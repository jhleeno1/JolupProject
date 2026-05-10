using System;
using System.Collections.Generic;

[Serializable]
public class StageRouteSaveData
{
    public StageRouteMode routeMode;
    public string runId;
    public int seed;
    public string currentNodeUid;
    public List<StageNodeRuntimeData> generatedNodes = new List<StageNodeRuntimeData>();
    public Dictionary<string, string> providerState = new Dictionary<string, string>();
}
