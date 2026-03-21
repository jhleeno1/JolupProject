using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스테이지 진행도에 따라 배경(맵) 오브젝트를 관리하는 클래스입니다.
/// 전투 로직과는 독립적으로 시각적인 환경 변화만 책임집니다.
/// </summary>
public class MapManager : MonoBehaviour
{
    // 어디서든 MapManager.Instance로 접근할 수 있게 해주는 싱글톤 패턴입니다.
    public static MapManager Instance { get; private set; }

    [Header("맵 설정")]
    [Tooltip("인스펙터에서 배경으로 사용할 맵 오브젝트들을 순서대로 넣어주세요.")]
    public List<GameObject> mapObjects = new List<GameObject>();
    
    // 현재 활성화된 맵의 인덱스를 추적합니다. (-1은 아직 아무 맵도 설정되지 않음을 의미)
    private int currentMapIndex = -1;

    void Awake()
    {
        // 씬에 MapManager가 단 하나만 존재하도록 보장합니다.
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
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