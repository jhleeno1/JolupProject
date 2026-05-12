/// <summary>
/// 전투형 노드가 사용할 기본 적 데이터를 제공하는 서비스 계약입니다.
/// </summary>
public interface IStageBattleEnemyProvider
{
    /// <summary>
    /// 일반 전투 노드에서 사용할 기본 적 데이터입니다.
    /// </summary>
    UnitData DefaultBattleEnemyData { get; }

    /// <summary>
    /// 보스 전투 노드에서 사용할 기본 적 데이터입니다.
    /// </summary>
    UnitData DefaultBossEnemyData { get; }
}
