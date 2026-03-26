using System.Collections.Generic;
using UnityEngine;

public class MapManager : Singleton<MapManager>
{
    [Header("맵 설정")]
    [Tooltip("인스펙터에서 배경으로 사용할 맵 오브젝트들을 순서대로 넣어주세요.")]
    public List<GameObject> mapObjects = new List<GameObject>();

    private int currentMapIndex = -1;

    public event System.Action OnNodeEntered;
    public event System.Action<StageNodeRuntimeData> OnStageNodeEntered;

    protected override void Awake()
    {
        base.Awake();
    }

    public void UpdateMap(int stage)
    {
        UpdateMap(stage, null);
    }

    public void UpdateMap(StageNodeRuntimeData nodeData)
    {
        UpdateMap(nodeData != null ? nodeData.StageNumber : 1, nodeData);
    }

    private void UpdateMap(int stage, StageNodeRuntimeData nodeData)
    {
        if (mapObjects == null || mapObjects.Count == 0)
            return;

        int targetMapIndex = ((stage - 1) / 10) % mapObjects.Count;
        if (currentMapIndex == targetMapIndex)
        {
            OnStageNodeEntered?.Invoke(nodeData);
            OnNodeEntered?.Invoke();
            return;
        }

        for (int i = 0; i < mapObjects.Count; i++)
        {
            if (mapObjects[i] != null)
                mapObjects[i].SetActive(false);
        }

        currentMapIndex = targetMapIndex;
        if (mapObjects[currentMapIndex] != null)
        {
            mapObjects[currentMapIndex].SetActive(true);
            Debug.Log($"[MapManager] Map changed. Active index: {currentMapIndex}");
        }

        OnStageNodeEntered?.Invoke(nodeData);
        OnNodeEntered?.Invoke();
    }
}
