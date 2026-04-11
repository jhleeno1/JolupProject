/* ====================================================================
 * 스크립트명: DebugLogEvent.cs
 * 역할: 연출이나 UI 팝업 없이 단순히 Debug.Log 메시지만 화면에 출력하고 종료되는 테스트용 스토리 이벤트.
 * 
 * [새로운 요소를 추가/수정하려면?]
 * - 이벤트를 연결했는데 진짜로 발동하는지, 역색인이 정상 작동하는지 테스트하고 싶을 때
 *   이 에셋을 생성하여 간단하게 로그 창으로 파이프라인의 안전성을 검토할 수 있습니다.
 * ==================================================================== */

using System;
using UnityEngine;

namespace Global.Story
{
    [CreateAssetMenu(fileName = "NewDebugLogEvent", menuName = "Story/Events/Debug Log Event")]
    public class DebugLogEvent : StoryEvent
    {
        [Header("디버그 출력 세팅")]
        [Tooltip("이벤트가 실행될 때 유니티 콘솔 창과 로그에 띄울 메시지를 적어주세요.")]
        [TextArea(2, 5)]
        public string debugMessage = "디버그 스토리 이벤트가 정상적으로 실행되었습니다!";

        public override void Execute(System.Action onComplete)
        {
            // 인스펙터에 적어둔 문자열을 눈에 잘 띄게 청록색으로 출력합니다.
            Debug.Log($"<color=cyan><b>[디버그 이벤트 발동]</b></color> {debugMessage}\n<color=gray>(발동된 이벤트 ID: {eventID})</color>");

            onComplete?.Invoke();
        }
    }
}
