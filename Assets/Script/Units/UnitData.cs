using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Unit Data", menuName = "ScriptableObjects/UnitData")]
public class UnitData : ScriptableObject
{
    public string unitName;
    [Header("Visuals")]
    public UnitVisualData visualData;

    [Header("Rewards")]
    [Min(0)] public int goldReward;

    /// <summary>
    /// 내부 전투 처리용 숨겨진 패시브 정의 목록입니다.
    /// 각 패시브의 의미와 실행 방식은 정의 에셋과 런타임 스크립트가 담당합니다.
    /// </summary>
    [Header("Hidden Passives")]
    [Tooltip("내부 전투 처리용 숨겨진 패시브 정의 목록입니다.")]
    public List<HiddenPassiveDefinition> hiddenPassives = new List<HiddenPassiveDefinition>();

    [Header("Combat Stats")]
    public UnitStatProfile statProfile;

    /// <summary>
    /// 이 유닛이 전투에서 사용할 자동 행동 패턴 에셋입니다.
    /// 적 유닛이 생성될 때 런타임 패턴 인스턴스로 복제되어 공격과 방어 행동 계획에 사용됩니다.
    /// </summary>
    [Header("Action Pattern")]
    public UnitActionPatternBase actionPattern;
    
    public int speed;
    public List<Action> attackActions = new List<Action>();
    public List<Action> defenseActions = new List<Action>();
}
