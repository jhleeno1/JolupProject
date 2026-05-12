using System.Collections;
using UnityEngine;

/// <summary>
/// 튜토리얼 스테이지 입장 시 튜토리얼 런타임 오브젝트를 생성하고 실행합니다.
/// 튜토리얼 완료 조건을 만족하면 스테이지 노드를 완료하고 생성한 런타임 오브젝트를 정리합니다.
/// </summary>
[CreateAssetMenu(fileName = "TutorialStageNodeBehaviour", menuName = "ScriptableData/Stage/Behaviours/Tutorial")]
public class TutorialStageNodeBehaviour : StageNodeBehaviour
{
    public override IEnumerator Execute(IStageExecutionContext executionContext, StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData)
    {
        TutorialStageNodeDefinition tutorialNode = nodeDefinition as TutorialStageNodeDefinition;
        if (tutorialNode == null || tutorialNode.TutorialDefinition == null)
        {
            Debug.LogWarning("[튜토리얼 스테이지] 튜토리얼 설정 데이터가 필요합니다.");
            executionContext.CompleteCurrentNode();
            yield break;
        }

        yield return null;

        GameObject runtimeObject = new GameObject("TutorialRuntimeController");
        TutorialRuntimeController controller = runtimeObject.AddComponent<TutorialRuntimeController>();
        controller.OnTutorialCompleted += () =>
        {
            executionContext.CompleteCurrentNode();

            if (runtimeObject != null)
                Destroy(runtimeObject);
        };

        if (!controller.StartTutorial(tutorialNode.TutorialDefinition))
        {
            Destroy(runtimeObject);
            executionContext.CompleteCurrentNode();
            yield break;
        }

        if (BattleUIManager.Instance != null)
            BattleUIManager.Instance.UpdateStageText(nodeData);

        Debug.Log($"[튜토리얼 스테이지] {nodeData.DisplayName} 튜토리얼을 시작했습니다.");
        yield break;
    }
}
