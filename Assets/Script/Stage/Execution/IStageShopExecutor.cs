using System.Collections;

/// <summary>
/// 상점형 노드 실행과 상점 풀 해석을 담당하는 서비스 계약입니다.
/// </summary>
public interface IStageShopExecutor
{
    /// <summary>
    /// 상점형 노드의 실행 흐름을 시작합니다.
    /// </summary>
    IEnumerator ExecuteShopNode(StageNodeDefinition nodeDefinition, StageNodeRuntimeData nodeData);

    /// <summary>
    /// 스테이지 번호에 맞는 상점 풀을 반환합니다.
    /// </summary>
    ShopPoolData ResolveShopPool(int stage);
}
