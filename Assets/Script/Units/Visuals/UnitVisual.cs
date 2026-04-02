using UnityEngine;

[RequireComponent(typeof(Animator))]
public class UnitVisual : MonoBehaviour
{
    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    /// <summary>
    /// 지정된 애니메이션(혹은 비주얼 상태) 이름/ID를 호출하여 시각 효과 변경
    /// </summary>
    /// <param name="motionStateName">재생할 모션 이름 (ex: "Idle", "Hit", "Attack_1")</param>
    public void PlayMotion(string motionStateName)
    {
        if (animator != null && !string.IsNullOrEmpty(motionStateName))
        {
            animator.Play(motionStateName);
        }
    }
}
