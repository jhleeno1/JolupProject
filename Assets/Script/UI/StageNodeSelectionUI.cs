using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StageNodeSelectionUI : MonoBehaviour
{
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private Button nodeButtonPrefab;

    private readonly List<Button> buttons = new List<Button>();

    private void OnEnable()
    {
        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.OnRouteChanged += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        if (StageRouteManager.Instance != null)
            StageRouteManager.Instance.OnRouteChanged -= Refresh;

        ClearButtons();
    }

    private void Refresh()
    {
        ClearButtons();

        if (buttonContainer == null || nodeButtonPrefab == null || StageRouteManager.Instance == null)
            return;

        IReadOnlyList<StageNodeRuntimeData> selectableNodes = StageRouteManager.Instance.GetSelectableNextNodes();
        for (int i = 0; i < selectableNodes.Count; i++)
        {
            StageNodeRuntimeData node = selectableNodes[i];
            Button button = Instantiate(nodeButtonPrefab, buttonContainer);
            buttons.Add(button);

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = node.DisplayName;

            string nodeUid = node.NodeUid;
            button.onClick.AddListener(() => StageRouteManager.Instance.SelectNode(nodeUid));
        }
    }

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
