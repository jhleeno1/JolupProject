/// <summary>
/// 런타임에 생성되는 숨겨진 패시브 스크립트가 구현하는 공통 실행 계약입니다.
/// </summary>
public interface IHiddenPassiveRuntime
{
    /// <summary>
    /// 패시브 런타임 동작과 생성물을 정리합니다.
    /// </summary>
    void Deactivate();

    /// <summary>
    /// 패시브 소유 유닛입니다.
    /// </summary>
    Unit Owner { get; }
}
