/* ====================================================================
 * 스크립트명: ConversationEvent_ShakeScreen.cs
 * 역할: 화면 전체를 흔드는 이벤트.
 *
 * [기능 설명]
 * - ConversationUIController에 연결된 screenRect를 대상으로 DOTween의 DOShakeAnchorPos를 실행합니다.
 * - 실행된 DOTween 애니메이션(Tween) 객체를 반환합니다.
 *
 * [외부에서 조작 시 사용법]
 * - JSON 파일의 commands 리스트에 eventName을 "ShakeScreen"로 추가합니다.
 * - eventParam: "강도" (예: "1.5")
 *   - 강도를 생략하거나 0 이하로 적으면 1.0이 기본값입니다.
 * ==================================================================== */
using UnityEngine;
using DG.Tweening;

namespace Global.Story
{
    public class ConversationEvent_ShakeScreen : IConversationUIEvent
    {
        public Tween Execute(ConversationUIController controller, string param)
        {
            float intensity = 1f;
            float.TryParse(param, out intensity);
            if (intensity <= 0) intensity = 1f;

            if (controller.screenRect != null)
            {
                return controller.screenRect.DOShakeAnchorPos(0.5f, 20f * intensity, 20, 90f, false, true).SetUpdate(true);
            }
            return null;
        }
    }
}