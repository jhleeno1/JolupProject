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

    /// <summary>위 목록과 별개로, 상태 진입 시 항상 모두 함께 재생할 이펙트 목록입니다.</summary>
    [Tooltip("effects 목록(무작위 1개)과 별개로 상태 진입 시 항상 전부 함께 재생합니다. 예: 공격 시 베기 잔광")]
    public List<GameObject> extraEffects = new List<GameObject>();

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
/// <summary>특정 스프라이트가 선택됐을 때만 함께 재생할 이펙트 묶음입니다. (예: 베기 포즈 → 베기 VFX, 찌르기 포즈 → 찌르기 VFX)</summary>
[System.Serializable]
public class SpriteEffectBinding
{
    public Sprite sprite;
    public List<GameObject> effects = new List<GameObject>();
}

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

    /// <summary>Idle에서 다른 모션으로 바뀔 때 흐릿함에서 선명함으로 단계 전환하는 연출의 사용 여부입니다.</summary>
    [Header("Motion Transition Blur (모션 전환 흐림 → 선명)")]
    [Tooltip("Idle에서 다른 모션으로 바뀔 때 잔상이 겹친 흐릿한 상태에서 단계적으로 선명해지는 연출을 재생합니다.")]
    public bool useTransitionBlur = true;

    /// <summary>같은 행동 모션이 다시 재생되면서 다른 스프라이트로 바뀔 때도 흐림 연출을 재생할지 여부입니다.</summary>
    [Tooltip("Idle을 거치지 않고 같은 행동 모션(예: 공격 → 공격)이 이어질 때, 표시 스프라이트가 바뀌면 흐림 연출을 재생합니다.")]
    public bool transitionBlurOnSpriteChange = true;

    /// <summary>흐릿한 상태에서 완전히 선명해질 때까지 걸리는 시간입니다.</summary>
    [Tooltip("흐릿함에서 완전히 선명해질 때까지 걸리는 시간(초)입니다.")]
    [Min(0.01f)] public float transitionBlurDuration = 0.12f;

    /// <summary>선명해지는 단계 수입니다.</summary>
    [Tooltip("선명해지는 단계 수입니다. 적을수록 딱딱 끊기는 느낌이 강해집니다.")]
    [Range(1, 6)] public int transitionBlurSteps = 3;

    /// <summary>스프라이트 하나당 겹쳐 그릴 잔상 개수입니다.</summary>
    [Tooltip("스프라이트 하나당 겹쳐 그릴 잔상 개수입니다.")]
    [Range(2, 12)] public int transitionBlurGhostCount = 6;

    /// <summary>첫 단계에서 잔상이 퍼지는 거리입니다. 캐릭터 높이에 대한 비율입니다.</summary>
    [Tooltip("첫 단계에서 잔상이 퍼지는 거리입니다. 캐릭터 높이에 대한 비율입니다.")]
    [Range(0f, 0.2f)] public float transitionBlurSpread = 0.025f;

    /// <summary>잔상의 불투명도입니다.</summary>
    [Tooltip("잔상의 불투명도입니다.")]
    [Range(0f, 1f)] public float transitionBlurAlpha = 0.35f;

    /// <summary>같은 모션을 다시 재생할 때 직전과 다른 스프라이트를 고를 확률입니다.</summary>
    [Header("Sprite Variation (스프라이트 무작위 선택)")]
    [Tooltip("같은 모션을 다시 재생할 때 직전에 나온 스프라이트를 피해서 다른 스프라이트를 고를 확률입니다. 0이면 완전 무작위, 1이면 항상 다른 스프라이트입니다.")]
    [Range(0f, 1f)] public float differentSpriteChance = 0.85f;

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

    /// <summary>Attack 상태에서 무작위 이펙트와 별개로 항상 함께 재생할 이펙트 목록입니다.</summary>
    [Tooltip("attackEffects(무작위 1개)와 별개로 공격할 때 항상 전부 함께 재생합니다. 예: 베기 잔광")]
    public List<GameObject> attackExtraEffects = new List<GameObject>();

    /// <summary>선택된 Attack 스프라이트에 따라 추가로 재생할 이펙트입니다.</summary>
    [Tooltip("공격 스프라이트별 전용 이펙트. 선택된 스프라이트와 같은 항목의 이펙트만 재생합니다. 예: 베기 포즈 → 베기 VFX, 찌르기 포즈 → 찌르기 VFX")]
    public List<SpriteEffectBinding> attackSpriteEffects = new List<SpriteEffectBinding>();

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

    /// <summary>Hit 상태에서 무작위 이펙트와 별개로 항상 함께 재생할 이펙트 목록입니다.</summary>
    [Tooltip("hitEffects(무작위 1개)와 별개로 피격될 때 항상 전부 함께 재생합니다.")]
    public List<GameObject> hitExtraEffects = new List<GameObject>();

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

    /// <summary>Defend 상태에서 무작위 이펙트와 별개로 항상 함께 재생할 이펙트 목록입니다.</summary>
    [Tooltip("defendEffects(무작위 1개)와 별개로 방어할 때 항상 전부 함께 재생합니다.")]
    public List<GameObject> defendExtraEffects = new List<GameObject>();

    /// <summary>Defend 상태에서 기존 위치 왕복 모션을 사용할지 여부입니다.</summary>
    public bool useDefendPosAnim = false;

    /// <summary>Defend 상태의 기존 위치 왕복 모션 오프셋입니다.</summary>
    public Vector3 defendPosOffset = new Vector3(0f, -0.1f, 0f);

    /// <summary>Defend 상태의 기존 위치 왕복 모션 재생 시간입니다.</summary>
    public float defendPosDuration = 0.15f;
}
