using UnityEngine;

/// <summary>
/// 유닛 데이터에 연결되는 숨겨진 패시브 정의의 공통 기반입니다.
/// 정의 에셋은 전투 시작 시 필요한 런타임 컴포넌트를 생성합니다.
/// </summary>
public abstract class HiddenPassiveDefinition : ScriptableObject
{
    /// <summary>
    /// 지정된 소유 유닛을 기준으로 숨겨진 패시브 런타임을 생성합니다.
    /// </summary>
    /// <param name="hostObject">런타임 컴포넌트를 추가할 호스트 오브젝트입니다.</param>
    /// <param name="owner">숨겨진 패시브를 보유한 유닛입니다.</param>
    /// <returns>생성된 숨겨진 패시브 런타임입니다.</returns>
    public abstract IHiddenPassiveRuntime CreateRuntime(GameObject hostObject, Unit owner);
}
