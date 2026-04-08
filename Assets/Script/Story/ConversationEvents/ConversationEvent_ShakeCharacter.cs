/* ====================================================================
 * 스크립트명: ConversationEvent_ShakeCharacter.cs
 * 역할: 특정 캐릭터 스프라이트를 제자리에서 흔드는 이벤트.
 *
 * [기능 설명]
 * - ConversationUIController를 통해 캐릭터 이미지 오브젝트를 찾습니다.
 * - DOTween의 DOShakeAnchorPos를 사용해 흔들림 애니메이션을 실행합니다.
 * - 실행된 DOTween 애니메이션(Tween) 객체를 반환합니다.
 *
 * [외부에서 조작 시 사용법]
 * - JSON 파일의 commands 리스트에 eventName을 "ShakeCharacter"로 추가합니다.
 * - eventParam: "스프라이트이름,강도" (예: "Test_Portrait_1,1.5")
 *   - 강도를 생략하면 1.0이 기본값입니다. (예: "Test_Portrait_1")
 * ==================================================================== */
using UnityEngine;
using DG.Tweening;

namespace Global.Story
{
    public class ConversationEvent_ShakeCharacter : IConversationUIEvent
    {
        public Tween Execute(ConversationUIController controller, string param)
        {
            if (string.IsNullOrEmpty(param)) return null;

            string spriteName = param;
            float intensity = 1f;
            int firstComma = param.IndexOf(',');
            if (firstComma != -1)
            {
                spriteName = param.Substring(0, firstComma);
                float.TryParse(param.Substring(firstComma + 1), out intensity);
            }

            if (intensity <= 0) intensity = 1f;

            UnityEngine.UI.Image charImg = controller.GetOrSpawnCharacter(spriteName);
            if (charImg != null && charImg.gameObject.activeSelf)
            {
                return charImg.rectTransform.DOShakeAnchorPos(0.5f, 15f * intensity, 20, 90f, false, true).SetUpdate(true);
            }
            return null;
        }
    }
}