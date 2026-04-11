/* ====================================================================
 * 스크립트명: ConversationEvent_HideCharacter.cs
 * 역할: 특정 캐릭터 스프라이트를 화면에서 보이지 않게 비활성화하는 이벤트.
 *
 * [기능 설명]
 * - ConversationUIController를 통해 캐릭터 이미지 오브젝트를 찾아 비활성화(SetAcive(false))합니다.
 * - 이 이벤트는 애니메이션(Tween)을 반환하지 않으므로, 즉시 완료됩니다.
 *
 * [외부에서 조작 시 사용법]
 * - JSON 파일의 commands 리스트에 eventName을 "HideCharacter"로 추가합니다.
 * - eventParam: "스프라이트이름" (예: "Test_Portrait_1")
 * ==================================================================== */
using UnityEngine;
using DG.Tweening;

namespace Global.Story
{
    public class ConversationEvent_HideCharacter : IConversationUIEvent
    {
        public Tween Execute(ConversationUIController controller, string param)
        {
            if (string.IsNullOrEmpty(param)) return null;

            string spriteName = param.Trim();
            UnityEngine.UI.Image charImg = controller.GetOrSpawnCharacter(spriteName);
            if (charImg != null)
            {
                charImg.gameObject.SetActive(false);
            }
            return null;
        }
    }
}