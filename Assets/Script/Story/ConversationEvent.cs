/* ====================================================================
 * 스크립트명: ConversationEvent.cs
 * 역할: 대화창을 띄우고 스크립트를 재생하는 구체적인 스토리 이벤트 파생(자식) 클래스.
 * 
 * [변수 역할]
 * - conversationID: UI 시스템이나 대화 매니저에게 넘겨줄 "실제 대화 대본 번호(ID)". (예: "Tuto_King_01")
 * 
 * [함수 역할]
 * - Execute(): 부모(StoryEvent)로부터 실행 하달을 받았을 때 발동하는 연출 본체.
 * 
 * [새로운 요소를 추가/수정하려면?]
 * - Q. "이 때 캐릭터의 표정 이미지(Sprite)나 더빙 음성(AudioClip)도 툴에서 넣고 싶다면?"
 *   => public Sprite characterPortrait; 또는 public AudioClip voiceClip; 변수를 새로 선언하시면 됩니다!
 *   그 뒤 Execute 함수 안에서 사운드 매니저에게 해당 voiceClip을 틀어달라고 코드 한 줄만 추가하시면 완벽합니다.
 * ==================================================================== */

using System;
using UnityEngine;

namespace Global.Story
{
    [CreateAssetMenu(fileName = "NewConversationEvent", menuName = "Story/Events/Conversation Event")]
    public class ConversationEvent : StoryEvent
    {
        [Header("대화 연출 세팅")]
        [Tooltip("출력할 대화 텍스트의 데이터 ID (예: 'Dialog_King_01')")]
        public string conversationID;

        /// <summary>
        /// 조건이 만족되어 StoryManager가 해당 이벤트를 실행할 때 호출됩니다.
        /// </summary>
        /// <param name="onComplete">대화 연출이 다 끝나고 넘어가야 할 때 매니저에게 알리는 콜백</param>
        public override void Execute(System.Action onComplete)
        {
            // 1. 대화창 애니메이션 및 데이터 로드 시작
            Debug.Log($"[ConversationEvent] 대화 이벤트({eventID}) 실행됨! 대상 대화: {conversationID}");

            // 2. 외부 대화 시스템과의 실제 연동용 로직
            if (ConversationManager.Instance != null)
            {
                ConversationManager.Instance.StartConversation(conversationID, onDialogFinished: () => 
                {
                    // 대화 UI가 완전히 닫히면 부모에게 완료를 알림.
                    onComplete?.Invoke();
                });
            }
            else
            {
                Debug.LogWarning("[ConversationEvent] ConversationManager 인스턴스를 찾을 수 없습니다. 대화를 즉시 스킵합니다.");
                onComplete?.Invoke();
            }
        }
    }
}
