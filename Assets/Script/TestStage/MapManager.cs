using System.Collections.Generic;
using UnityEngine;

public enum NodeType
{
    NormalBattle,
    EliteBattle,
    Rest,
    Shop,
    Boss
}

[System.Serializable]
public class MapNode
{
    public int nodeIndex;
    public NodeType nodeType;
    // 추후 이 노드에서 등장할 적(UnitData) 등의 정보를 추가할 수 있습니다.
}

/// <summary>
/// 스테이지 진행도에 따라 배경(맵) 오브젝트를 관리하는 클래스입니다.
/// 전투 로직과는 독립적으로 맵의 노드 구조와 시각적인 환경 변화를 책임집니다.
/// </summary>
public class MapManager : Singleton<MapManager>
{
    // 전투/이벤트 노드에 진입했을 때 발생시킬 이벤트
    public event System.Action<MapNode> OnNodeEntered;

    [Header("맵 설정")]
    [Tooltip("인스펙터에서 배경으로 사용할 맵 오브젝트들을 순서대로 넣어주세요.")]
    public List<GameObject> mapObjects = new List<GameObject>();
    
    // 현재 활성화된 맵의 인덱스를 추적합니다. (-1은 아직 아무 맵도 설정되지 않음을 의미)
    private int currentMapIndex = -1;

    [Header("맵 노드 데이터")]
    public List<MapNode> mapNodes = new List<MapNode>();
    public int currentNodeIndex = 0;

    protected override void Awake()
    {
        base.Awake();
    }

    /// <summary>
    /// 일자형 노드 맵을 생성합니다. 게임 시작 시 한 번 호출해 줍니다.
    /// </summary>
    /// <param name="totalNodes">생성할 총 노드 수</param>
    public void GenerateLinearMap(int totalNodes = 10)
    {
        mapNodes.Clear();
        for (int i = 0; i < totalNodes; i++)
        {
            MapNode newNode = new MapNode();
            newNode.nodeIndex = i;
            
            // 간단한 일자형 맵 구성 로직 예시 (마지막은 보스, 중간중간 엘리트나 휴식)
            if (i == totalNodes - 1)
                newNode.nodeType = NodeType.Boss;
            else if (i > 0 && i % 4 == 0)
                newNode.nodeType = NodeType.Rest;
            else if (i > 0 && i % 3 == 0)
                newNode.nodeType = NodeType.EliteBattle;
            else
                newNode.nodeType = NodeType.NormalBattle;

            mapNodes.Add(newNode);
        }
        
        currentNodeIndex = 0;
        Debug.Log($"[MapManager] 총 {totalNodes}개의 일자형 맵 노드가 생성되었습니다.");
    }

    /// <summary>
    /// 현재 위치한 노드 정보를 반환합니다. StageManager가 이를 호출하여 사용할 수 있습니다.
    /// </summary>
    public MapNode GetCurrentNode()
    {
        if (currentNodeIndex >= 0 && currentNodeIndex < mapNodes.Count)
        {
            return mapNodes[currentNodeIndex];
        }
        return null;
    }

    /// <summary>
    /// 특정 인덱스의 노드로 강제 진입합니다.
    /// </summary>
    public void EnterNode(int index)
    {
        if (index < 0 || index >= mapNodes.Count) return;
        
        currentNodeIndex = index;
        MapNode node = mapNodes[currentNodeIndex];

        // 시각적인 맵 배경 업데이트
        UpdateMap(currentNodeIndex + 1);

        // 임시 로직: 휴식이나 상점은 로그만 띄우고 즉시 다음 스테이지로 넘어감
        if (node.nodeType == NodeType.Rest || node.nodeType == NodeType.Shop)
        {
            Debug.Log($"[MapManager] <color=green>{node.nodeType} 노드에 진입했습니다. (기능 구현 전: 자동 스킵)</color>");
            NodeFinished(); 
        }
        else // NormalBattle, EliteBattle, Boss 등
        {
            Debug.Log($"[MapManager] <color=red>{node.nodeType} 노드에 진입했습니다. 이벤트를 발생시킵니다.</color>");
            OnNodeEntered?.Invoke(node); // 스테이지 매니저 등이 이를 듣고 전투 시작
        }
    }

    /// <summary>
    /// 현재 노드에서의 모든 일과가 끝났을 때 외부에서 호출받아 다음 노드로 이동합니다.
    /// </summary>
    public void NodeFinished()
    {
        if (currentNodeIndex < mapNodes.Count - 1)
        {
            Debug.Log($"[MapManager] {currentNodeIndex}번 노드 완료. 다음 노드로 이동합니다...");
            EnterNode(currentNodeIndex + 1);
        }
        else
        {
            Debug.Log("[MapManager] 맵의 끝(보스)을 클리어했습니다! 런 종료.");
        }
    }

    /// <summary>
    /// 현재 스테이지에 맞춰 알맞은 맵을 활성화합니다.
    /// StageManager에서 스테이지가 바뀔 때마다 이 함수를 호출해 줍니다.
    /// </summary>
    /// <param name="stage">현재 진행 중인 스테이지(층수)</param>
    public void UpdateMap(int stage)
    {
        // 등록된 맵이 하나도 없다면 에러를 방지하기 위해 그냥 넘어갑니다.
        if (mapObjects == null || mapObjects.Count == 0) return;

        // 핵심 로직: 10스테이지 단위로 맵을 변경합니다.
        // 예: 1~10층 -> 인덱스 0 / 11~20층 -> 인덱스 1
        // % mapObjects.Count 를 사용하여 준비된 맵 리스트의 끝에 도달하면 다시 0번 맵으로 순환합니다.
        int targetMapIndex = ((stage - 1) / 10) % mapObjects.Count;

        // 이미 켜져 있는 맵과 켜야 할 맵이 같다면 불필요한 연산을 막기 위해 바로 종료합니다.
        if (currentMapIndex == targetMapIndex) return;

        // 일단 모든 맵을 끕니다. (이전 맵을 가리기 위함)
        for (int i = 0; i < mapObjects.Count; i++)
        {
            if (mapObjects[i] != null) mapObjects[i].SetActive(false);
        }

        // 계산된 타겟 맵 인덱스로 갱신하고, 해당 맵만 켭니다.
        currentMapIndex = targetMapIndex;
        if (mapObjects[currentMapIndex] != null)
        {
            mapObjects[currentMapIndex].SetActive(true);
            Debug.Log($"[MapManager] 맵이 변경되었습니다! (적용된 인덱스: {currentMapIndex})");
        }
    }
}