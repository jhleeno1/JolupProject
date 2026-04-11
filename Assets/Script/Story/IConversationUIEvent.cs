/* ====================================================================
 * 스크립트명: IConversationUIEvent.cs
 * 역할: 대화 중 발생하는 모든 시각적 연출(이벤트) 스크립트들이 따라야 할 공통 규격(인터페이스).
 *
 * [기능 설명]
 * - 모든 이벤트 클래스는 반드시 Execute(controller, param) 메소드를 구현해야 합니다.
 * - 이를 통해 ConversationUIController는 이벤트의 구체적인 내용(화면 흔들기, 이동 등)을 몰라도
 *   일관된 방식으로 '실행'을 명령할 수 있습니다. (전략 패턴, Strategy Pattern)
 *
 * [외부에서 조작 시 사용법]
 * - 새로운 연출을 추가하고 싶을 때, 이 인터페이스를 상속받는 새 클래스를 만들면 됩니다.
 *   (예: public class ConversationEvent_FadeOut : IConversationUIEvent { ... })
 * ==================================================================== */
using DG.Tweening;

namespace Global.Story
{
    /// <summary>
    /// 대화 UI 연출 이벤트가 공통으로 가져야 할 인터페이스입니다.
    /// </summary>
    public interface IConversationUIEvent
    {
        Tween Execute(ConversationUIController controller, string param);
    }
}
