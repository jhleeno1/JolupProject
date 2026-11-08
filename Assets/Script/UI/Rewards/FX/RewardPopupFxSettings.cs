using UnityEngine;
using UnityEngine.VFX;

/// <summary>
/// 보상/상점 팝업 연출의 기본 에셋 묶음입니다.
/// Assets/Resources/RewardPopupFxSettings.asset 으로 두면, 씬에서 컨트롤러 필드를 비워 두어도
/// RewardPopupFxController가 실행 중 여기서 프리팹과 머티리얼을 불러옵니다. (씬 파일 수정 불필요)
/// </summary>
[CreateAssetMenu(fileName = "RewardPopupFxSettings", menuName = "ScriptableData/UI/Reward Popup FX Settings")]
public class RewardPopupFxSettings : ScriptableObject
{
    public const string ResourcePath = "RewardPopupFxSettings";

    [Tooltip("보상 선택 화면 부유 입자 VFX (rewardUseParticles를 켤 때만 사용)")]
    public VisualEffect rewardAuraVfxPrefab;

    [Tooltip("상점 빛길을 따라 흐르는 입자 VFX")]
    public VisualEffect shopPathVfxPrefab;

    [Tooltip("STS/UI/CausticAura 셰이더 머티리얼. 빌드에 셰이더를 포함시키기 위해 필요합니다.")]
    public Material causticMaterial;

    private static RewardPopupFxSettings cached;

    /// <summary>
    /// Resources에서 기본 설정을 불러옵니다. 없으면 null을 반환합니다.
    /// </summary>
    public static RewardPopupFxSettings LoadDefault()
    {
        if (cached == null)
            cached = Resources.Load<RewardPopupFxSettings>(ResourcePath);
        return cached;
    }
}
