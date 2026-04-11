/* ====================================================================
 * 스크립트명: ConversationEvent_ShowCharacter.cs
 * 역할: 특정 캐릭터 스프라이트를 지정된 위치에 즉시 나타나게 하는 이벤트.
 *
 * [기능 설명]
 * - ConversationUIController를 통해 캐릭터 이미지를 찾거나 생성(GetOrSpawnCharacter)합니다.
 * - 지정된 위치(Position)의 좌표를 얻어와 캐릭터의 위치를 설정하고 활성화합니다.
 * - 이 이벤트는 애니메이션(Tween)을 반환하지 않으므로, 즉시 완료됩니다.
 *
 * [외부에서 조작 시 사용법]
 * - JSON 파일의 commands 리스트에 eventName을 "ShowCharacter"로 추가합니다.
 * - eventParam: "스프라이트이름,위치이름" (예: "Test_Portrait_1,Left")
 *   - 위치이름을 생략하면 "Center"가 기본값입니다. (예: "Test_Portrait_1")
 * ==================================================================== */
using UnityEngine;
using DG.Tweening;

namespace Global.Story
{
    public class ConversationEvent_ShowCharacter : IConversationUIEvent
    {
        public Tween Execute(ConversationUIController controller, string param)
        {
            if (string.IsNullOrEmpty(param)) return null;

            string spriteName = param;
            string positionStr = "Center";
            int firstComma = param.IndexOf(',');
            if (firstComma != -1)
            {
                spriteName = param.Substring(0, firstComma);
                positionStr = param.Substring(firstComma + 1);
            }

            UnityEngine.UI.Image charImg = controller.GetOrSpawnCharacter(spriteName);
            if (charImg != null)
            {
                charImg.gameObject.SetActive(true);
                charImg.rectTransform.anchoredPosition = controller.GetPositionVector(positionStr);
                Debug.Log($"[ShowCharacter] '{spriteName}' 스프라이트를 '{positionStr}' 위치에 표시합니다.");
            }
            return null;
        }
    }
}