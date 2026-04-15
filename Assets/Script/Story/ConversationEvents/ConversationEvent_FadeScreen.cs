/* ====================================================================
 * 스크립트명: ConversationEvent_FadeScreen.cs
 * 역할: 화면 전체를 암전시키거나 다시 밝게 만드는 이벤트.
 * ==================================================================== */
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace Global.Story
{
    public class ConversationEvent_FadeScreen : IConversationUIEvent
    {
        public Tween Execute(ConversationUIController controller, string param)
        {
            float duration = 1f;
            float.TryParse(param, out duration);
            if (duration <= 0) duration = 1f;

            if (controller.screenCanvasGroup != null)
            {
                // 암전(Fade Out) 후 딜레이, 그리고 다시 원래대로(Fade In) 돌아오는 시퀀스
                Sequence seq = DOTween.Sequence();
                seq.Append(controller.screenCanvasGroup.DOFade(0f, duration / 2f));
                // 여기서는 간단하게 알파를 0으로 만들었다가 다시 1로 만드는 연출을 합니다.
                // 만약 실제로 검은 이미지를 덮는 것을 원한다면 검은 Image 패널의 알파를 통해 조정할 수도 있습니다.
                seq.Append(controller.screenCanvasGroup.DOFade(1f, duration / 2f));
                seq.SetUpdate(true);
                return seq;
            }
            return null;
        }
    }
}
