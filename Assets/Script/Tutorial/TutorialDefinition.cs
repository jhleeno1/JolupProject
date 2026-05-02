using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 튜토리얼 전투 시작과 진행에 필요한 설정 데이터를 보관합니다.
/// 에셋 교체만으로 고정 유닛, 고정 적, 고정 덱, 안내 단계를 조정할 수 있습니다.
/// </summary>
[CreateAssetMenu(fileName = "TutorialDefinition", menuName = "ScriptableData/Tutorial/Tutorial Definition")]
public class TutorialDefinition : ScriptableObject
{
    [Header("고정 전투 설정")]
    public UnitData playerUnitData;
    public UnitData initialEnemyData;
    public bool replaceExistingAllies = true;
    public bool startBattleImmediately = true;

    [Header("고정 덱 설정")]
    public bool overridePlayerDeck;
    public List<Action> fixedAttackActions = new List<Action>();
    public List<Action> fixedDefenseActions = new List<Action>();

    [Header("안내 단계")]
    public List<TutorialStepDefinition> steps = new List<TutorialStepDefinition>();

    /// <summary>
    /// 하나 이상의 안내 단계가 설정되어 있는지 반환합니다.
    /// </summary>
    public bool HasSteps => steps != null && steps.Count > 0;
}
