using UnityEngine;

/// <summary>
/// 유닛이 전투에 진입할 때 사용하는 기본 전투 스탯 묶음입니다.
/// 캐릭터, 적, 난이도별 시작 체력과 피로도 자원을 독립적으로 조정하기 위한 데이터입니다.
/// </summary>
[CreateAssetMenu(fileName = "UnitStatProfile", menuName = "ScriptableObjects/Combat/Unit Stat Profile")]
public class UnitStatProfile : ScriptableObject
{
    [Min(1)] public int startingMaxHp = 80;
    [Min(1)] public int maxFatigue = 40;
    [Min(0)] public int fatigueRecovery = 13;

    private static UnitStatProfile defaultRuntimeProfile;

    /// <summary>
    /// 기본 스탯 프로필을 생성합니다.
    /// 런타임 기본값을 한 곳에 모아 전투 규칙과 캐릭터 스탯의 책임을 분리합니다.
    /// </summary>
    public static UnitStatProfile CreateDefaultRuntimeProfile()
    {
        if (defaultRuntimeProfile == null)
        {
            defaultRuntimeProfile = CreateInstance<UnitStatProfile>();
            defaultRuntimeProfile.name = "Default Runtime Unit Stat Profile";
            defaultRuntimeProfile.startingMaxHp = 80;
            defaultRuntimeProfile.maxFatigue = 40;
            defaultRuntimeProfile.fatigueRecovery = 13;
        }

        return defaultRuntimeProfile;
    }
}
