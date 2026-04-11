using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Unit Visual Data", menuName = "ScriptableObjects/UnitVisualData")]
public class UnitVisualData : ScriptableObject
{
    [Header("Effect Settings (공통)")]
    [Tooltip("이펙트가 활성화된 후 자동으로 꺼지는(풀 반환) 시간입니다. 0이면 자동반환 무시")]
    public float effectDuration = 2.0f;
    [Tooltip("체크 시 이펙트가 캐릭터에 종속되어 함께 이동합니다. 체크 해제 시 스폰 당시의 월드 위치에 고정됩니다.")]
    public bool effectParentToUnit = false;

    [Header("Idle 상태 (통상) - 기본적으로 첫 번째 이미지를 씁니다.")]
    public List<Sprite> idleSprites = new List<Sprite>();
    [Tooltip("상태 진입 시 무작위로 재생될 이펙트 프리팹 리스트")]
    public List<GameObject> idleEffects = new List<GameObject>();

    [Header("Attack 상태 (공격) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> attackSprites = new List<Sprite>();
    public List<GameObject> attackEffects = new List<GameObject>();
    public bool useAttackPosAnim = true;
    public Vector3 attackPosOffset = new Vector3(0.5f, 0f, 0f);
    public float attackPosDuration = 0.15f;

    [Header("Hit 상태 (피격) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> hitSprites = new List<Sprite>();
    public List<GameObject> hitEffects = new List<GameObject>();
    public bool useHitPosAnim = true;
    public Vector3 hitPosOffset = new Vector3(-0.3f, 0f, 0f);
    public float hitPosDuration = 0.1f;

    [Header("Defend 상태 (수비) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> defendSprites = new List<Sprite>();
    public List<GameObject> defendEffects = new List<GameObject>();
    public bool useDefendPosAnim = false;
    public Vector3 defendPosOffset = new Vector3(0f, -0.1f, 0f);
    public float defendPosDuration = 0.15f;
}
