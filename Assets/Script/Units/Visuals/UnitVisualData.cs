using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 유닛 비주얼 상태의 표현 방식을 정의하는 열거형입니다.
/// </summary>
public enum UnitVisualMotionMode
{
    /// <summary>스프라이트 목록에서 이미지를 선택해 표시하는 방식입니다.</summary>
    Sprite,
    /// <summary>Animator Controller의 상태 이름을 직접 재생하는 방식입니다.</summary>
    AnimatorState,
    /// <summary>Animator Controller의 Trigger 파라미터를 호출하는 방식입니다.</summary>
    AnimatorTrigger
}

/// <summary>
/// 유닛의 특정 상태에서 사용할 비주얼 모션 데이터를 정의합니다.
/// 스프라이트와 애니메이터 기반 표현을 상태별로 선택할 수 있게 구성합니다.
/// </summary>
[System.Serializable]
public class UnitVisualMotionData
{
    /// <summary>이 모션 데이터의 적용 여부입니다.</summary>
    public bool enabled = false;

    /// <summary>상태 표현에 사용할 재생 방식입니다.</summary>
    public UnitVisualMotionMode motionMode = UnitVisualMotionMode.Sprite;

    /// <summary>스프라이트 방식에서 무작위 선택에 사용할 이미지 목록입니다.</summary>
    public List<Sprite> sprites = new List<Sprite>();

    /// <summary>이 모션에서 사용할 전용 비주얼 프리팹입니다.</summary>
    public GameObject visualPrefab;

    /// <summary>전용 비주얼 프리팹 인스턴스의 로컬 위치입니다.</summary>
    public Vector3 visualLocalPosition = Vector3.zero;

    /// <summary>전용 비주얼 프리팹 인스턴스의 로컬 회전값입니다.</summary>
    public Vector3 visualLocalEulerAngles = Vector3.zero;

    /// <summary>전용 비주얼 프리팹 인스턴스의 로컬 스케일입니다.</summary>
    public Vector3 visualLocalScale = Vector3.one;

    /// <summary>애니메이터 방식에서 적용할 Runtime Animator Controller입니다.</summary>
    public RuntimeAnimatorController animatorController;

    /// <summary>AnimatorState 방식에서 재생할 상태 이름입니다.</summary>
    public string animatorStateName;

    /// <summary>AnimatorTrigger 방식에서 호출할 Trigger 파라미터 이름입니다.</summary>
    public string animatorTriggerName;

    /// <summary>상태 진입 시 무작위로 재생할 이펙트 프리팹 목록입니다.</summary>
    public List<GameObject> effects = new List<GameObject>();

    /// <summary>상태 진입 시 위치 왕복 모션을 함께 사용할지 여부입니다.</summary>
    public bool usePositionAnimation = false;

    /// <summary>위치 왕복 모션에서 도달할 로컬 위치 오프셋입니다.</summary>
    public Vector3 positionOffset = Vector3.zero;

    /// <summary>위치 왕복 모션의 전체 재생 시간입니다.</summary>
    public float positionDuration = 0.15f;

    /// <summary>Idle 상태에서 기본 호흡 모션을 함께 사용할지 여부입니다.</summary>
    public bool useIdleBreathingAnimation = true;

    [Tooltip("이 모션을 표시한 뒤 자동으로 대기로 복귀합니다.")]
    public bool returnToIdle = false;

    [Min(0.01f)] public float displayDuration = 0.2f;

    [Tooltip("스프라이트의 높이와 발 위치를 대기 프리팹에 맞춥니다. 원본 이미지는 왼쪽을 향해야 합니다.")]
    public bool fitSpriteToIdlePrefab = false;

    [Tooltip("위치 오프셋의 X를 상대 방향 기준으로 적용합니다. 양수는 전진, 음수는 후퇴입니다.")]
    public bool positionRelativeToOpponent = false;
}

/// <summary>
/// 유닛의 상태별 비주얼 리소스와 공통 이펙트 설정을 보관하는 데이터입니다.
/// 기존 스프라이트 기반 데이터와 확장 모션 데이터를 함께 제공해 상태별 혼용을 지원합니다.
/// </summary>
[CreateAssetMenu(fileName = "New Unit Visual Data", menuName = "ScriptableObjects/UnitVisualData")]
public class UnitVisualData : ScriptableObject
{
    /// <summary>상태 이펙트가 활성화된 뒤 풀로 반환되는 시간입니다.</summary>
    [Header("Effect Settings (공통)")]
    [Tooltip("이펙트가 활성화된 후 자동으로 꺼지는(풀 반환) 시간입니다. 0이면 자동반환 무시")]
    public float effectDuration = 2.0f;

    /// <summary>상태 이펙트가 유닛 Transform을 부모로 삼을지 여부입니다.</summary>
    [Tooltip("체크 시 이펙트가 캐릭터에 종속되어 함께 이동합니다. 체크 해제 시 스폰 당시의 월드 위치에 고정됩니다.")]
    public bool effectParentToUnit = false;

    /// <summary>Idle 상태에서 사용할 확장 모션 데이터입니다.</summary>
    [Header("Motion Settings (상태별 확장 표현)")]
    public UnitVisualMotionData idleMotion = new UnitVisualMotionData();

    /// <summary>Attack 상태에서 사용할 확장 모션 데이터입니다.</summary>
    public UnitVisualMotionData attackMotion = new UnitVisualMotionData();

    /// <summary>Hit 상태에서 사용할 확장 모션 데이터입니다.</summary>
    public UnitVisualMotionData hitMotion = new UnitVisualMotionData();

    [Tooltip("피격 표현 후 자동으로 Idle 상태로 복귀합니다.")]
    public bool returnToIdleAfterHit = false;

    [Min(0.01f)]
    public float hitDisplayDuration = 0.2f;

    /// <summary>Defend 상태에서 사용할 확장 모션 데이터입니다.</summary>
    public UnitVisualMotionData defendMotion = new UnitVisualMotionData();

    [Tooltip("방어 시도 대신 성공 또는 동점 결과가 확정될 때만 방어 모션을 표시합니다.")]
    public bool defendOnResultOnly = false;

    /// <summary>Idle 상태에서 사용할 기존 스프라이트 후보 목록입니다.</summary>
    [Header("Idle 상태 (통상) - 기본적으로 첫 번째 이미지를 씁니다.")]
    public List<Sprite> idleSprites = new List<Sprite>();

    /// <summary>Idle 상태 진입 시 재생할 기존 이펙트 후보 목록입니다.</summary>
    [Tooltip("상태 진입 시 무작위로 재생될 이펙트 프리팹 리스트")]
    public List<GameObject> idleEffects = new List<GameObject>();

    /// <summary>Attack 상태에서 사용할 기존 스프라이트 후보 목록입니다.</summary>
    [Header("Attack 상태 (공격) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> attackSprites = new List<Sprite>();

    /// <summary>Attack 상태 진입 시 재생할 기존 이펙트 후보 목록입니다.</summary>
    public List<GameObject> attackEffects = new List<GameObject>();

    /// <summary>Attack 상태에서 기존 위치 왕복 모션을 사용할지 여부입니다.</summary>
    public bool useAttackPosAnim = true;

    /// <summary>Attack 상태의 기존 위치 왕복 모션 오프셋입니다.</summary>
    public Vector3 attackPosOffset = new Vector3(0.5f, 0f, 0f);

    /// <summary>Attack 상태의 기존 위치 왕복 모션 재생 시간입니다.</summary>
    public float attackPosDuration = 0.15f;

    /// <summary>Hit 상태에서 사용할 기존 스프라이트 후보 목록입니다.</summary>
    [Header("Hit 상태 (피격) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> hitSprites = new List<Sprite>();

    /// <summary>Hit 상태 진입 시 재생할 기존 이펙트 후보 목록입니다.</summary>
    public List<GameObject> hitEffects = new List<GameObject>();

    /// <summary>Hit 상태에서 기존 위치 왕복 모션을 사용할지 여부입니다.</summary>
    public bool useHitPosAnim = true;

    /// <summary>Hit 상태의 기존 위치 왕복 모션 오프셋입니다.</summary>
    public Vector3 hitPosOffset = new Vector3(-0.3f, 0f, 0f);

    /// <summary>Hit 상태의 기존 위치 왕복 모션 재생 시간입니다.</summary>
    public float hitPosDuration = 0.1f;

    /// <summary>Defend 상태에서 사용할 기존 스프라이트 후보 목록입니다.</summary>
    [Header("Defend 상태 (수비) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> defendSprites = new List<Sprite>();

    /// <summary>Defend 상태 진입 시 재생할 기존 이펙트 후보 목록입니다.</summary>
    public List<GameObject> defendEffects = new List<GameObject>();

    /// <summary>Defend 상태에서 기존 위치 왕복 모션을 사용할지 여부입니다.</summary>
    public bool useDefendPosAnim = false;

    /// <summary>Defend 상태의 기존 위치 왕복 모션 오프셋입니다.</summary>
    public Vector3 defendPosOffset = new Vector3(0f, -0.1f, 0f);

    /// <summary>Defend 상태의 기존 위치 왕복 모션 재생 시간입니다.</summary>
    public float defendPosDuration = 0.15f;
}
