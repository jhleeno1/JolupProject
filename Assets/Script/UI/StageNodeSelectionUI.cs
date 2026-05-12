using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 선택 입력을 제공하는 스테이지 경로의 선택지를 버튼으로 표시합니다.
/// </summary>
public class StageNodeSelectionUI : MonoBehaviour
{
    /// <summary>
    /// 생성된 선택 버튼들이 배치될 부모 트랜스폼입니다.
    /// </summary>
    [SerializeField] private Transform buttonContainer;

    /// <summary>
    /// 선택지 하나를 표시할 버튼 프리팹입니다.
    /// </summary>
    [SerializeField] private Button nodeButtonPrefab;

    /// <summary>
    /// 현재 화면에 생성된 선택 버튼 목록입니다.
    /// </summary>
    private readonly List<Button> buttons = new List<Button>();

    /// <summary>
    /// UI 활성화 시 경로 변경 이벤트를 구독하고 선택지 목록을 갱신합니다.
    /// </summary>
    private void OnEnable()
    {
        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.OnRouteChanged += Refresh;

        Refresh();
    }

    /// <summary>
    /// UI 비활성화 시 이벤트 구독을 해제하고 생성된 버튼을 정리합니다.
    /// </summary>
    private void OnDisable()
    {
        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.OnRouteChanged -= Refresh;

        ClearButtons();
    }

    /// <summary>
    /// 현재 경로 제공자의 선택 기능에서 선택지 목록을 가져와 버튼을 다시 구성합니다.
    /// </summary>
    private void Refresh()
    {
        ClearButtons();

        if (buttonContainer == null || nodeButtonPrefab == null || StageRouteManager.Instance == null)
            return;

        IStageRouteChoiceProvider choiceProvider = StageRouteManager.Instance.GetRouteFeature<IStageRouteChoiceProvider>();
        if (choiceProvider == null)
            return;

        IReadOnlyList<StageRouteChoice> choices = choiceProvider.GetAvailableChoices();
        for (int i = 0; i < choices.Count; i++)
        {
            StageRouteChoice choice = choices[i];
            Button button = Instantiate(nodeButtonPrefab, buttonContainer);
            buttons.Add(button);

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = choice.DisplayName;

            string choiceId = choice.ChoiceId;
            button.onClick.AddListener(() =>
            {
                StageRouteProgressResult result = choiceProvider.ChooseRoute(choiceId);
                StageRouteManager.Instance.ApplyRouteProgress(result);
            });
        }
    }

    /// <summary>
    /// 생성된 버튼의 이벤트 연결과 게임 오브젝트를 정리합니다.
    /// </summary>
    private void ClearButtons()
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] == null)
                continue;

            buttons[i].onClick.RemoveAllListeners();
            Destroy(buttons[i].gameObject);
        }

        buttons.Clear();
    }
}
