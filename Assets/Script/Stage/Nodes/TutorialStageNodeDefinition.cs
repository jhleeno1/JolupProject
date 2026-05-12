using UnityEngine;

/// <summary>
/// 튜토리얼 스테이지에서 사용할 튜토리얼 설정 데이터를 제공하는 노드 정의입니다.
/// 스테이지 데이터에서 튜토리얼 전투 구성을 선택할 수 있도록 합니다.
/// </summary>
[CreateAssetMenu(fileName = "TutorialStageNode", menuName = "ScriptableData/Stage/Tutorial Stage Node")]
public class TutorialStageNodeDefinition : StageNodeDefinition
{
    [Header("튜토리얼")]
    [SerializeField] private TutorialDefinition tutorialDefinition;

    /// <summary>
    /// 이 노드에서 실행할 튜토리얼 설정 데이터를 반환합니다.
    /// </summary>
    public TutorialDefinition TutorialDefinition => tutorialDefinition;
}
