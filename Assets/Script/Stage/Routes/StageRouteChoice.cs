/// <summary>
/// 선택형 경로 제공자가 UI에 전달하는 선택지 정보입니다.
/// </summary>
public readonly struct StageRouteChoice
{
    /// <summary>
    /// 선택지를 식별하는 고유 값입니다.
    /// </summary>
    public string ChoiceId { get; }

    /// <summary>
    /// 선택지에 연결된 노드 정보입니다.
    /// </summary>
    public StageNodeRuntimeData Node { get; }

    /// <summary>
    /// UI에 표시할 선택지 이름입니다.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// 선택지 값 객체를 생성합니다.
    /// </summary>
    public StageRouteChoice(string choiceId, StageNodeRuntimeData node, string displayName)
    {
        ChoiceId = choiceId;
        Node = node;
        DisplayName = displayName;
    }
}
