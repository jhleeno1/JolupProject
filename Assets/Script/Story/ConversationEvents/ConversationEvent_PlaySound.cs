/* ====================================================================
 * 스크립트명: ConversationEvent_PlaySound.cs
 * 역할: 대화 중 효과음이나 소리를 재생하는 이벤트.
 * ==================================================================== */
using UnityEngine;
using DG.Tweening;

namespace Global.Story
{
    public class ConversationEvent_PlaySound : IConversationUIEvent
    {
        public Tween Execute(ConversationUIController controller, string param)
        {
            // 여기서는 실제 오디오 매니저가 있다면 연결할 수 있도록 임시 구현을 합니다.
            // 예: SoundManager.Instance.PlaySFX(param);
            Debug.Log($"[Sound Event] 오디오 재생 명령: {param}");
            
            // Sound 재생 자체가 애니메이션 Tween을 반환하진 않으므로, 
            // DOTween.Sequence()의 빈 요소나 아주 짧은 지연시간을 반환할 수 있습니다.
            return DOVirtual.DelayedCall(0.1f, () => {}).SetUpdate(true);
        }
    }
}
