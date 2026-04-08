/* ====================================================================
 * 스크립트명: ConversationEvent_MoveCharacter.cs
 * 역할: 특정 캐릭터 스프라이트를 지정된 위치로 부드럽게 이동시키는 이벤트.
 *
 * [기능 설명]
 * - ConversationUIController를 통해 캐릭터 이미지를 찾거나 생성(GetOrSpawnCharacter)합니다.
 * - 지정된 위치(Position)의 좌표를 얻어와 DOTween의 DOAnchorPos를 사용해 애니메이션을 실행합니다.
 * - 실행된 DOTween 애니메이션(Tween) 객체를 반환하여, ConversationUIController가 스킵 등의 후처리를 할 수 있도록 합니다.
 *
 * [외부에서 조작 시 사용법]
 * - JSON 파일의 commands 리스트에 eventName을 "MoveCharacter"로 추가합니다.
 * - eventParam: "스프라이트이름,위치이름" (예: "Test_Portrait_1,Right")
 * ==================================================================== */
using UnityEngine;
using DG.Tweening;

namespace Global.Story
{
    public class ConversationEvent_MoveCharacter : IConversationUIEvent
    {
        public Tween Execute(ConversationUIController controller, string param)
        {
            if (string.IsNullOrEmpty(param)) return null;

            int firstComma = param.IndexOf(',');
            if (firstComma == -1) return null; // "스프라이트명,포지션" 형태여야 함

            string spriteName = param.Substring(0, firstComma);
            string positionStr = param.Substring(firstComma + 1);

            UnityEngine.UI.Image charImg = controller.GetOrSpawnCharacter(spriteName);
            if (charImg != null)
            {
                charImg.gameObject.SetActive(true);
                Vector2 targetPos = controller.GetPositionVector(positionStr);
                return charImg.rectTransform.DOAnchorPos(targetPos, 0.5f).SetEase(Ease.OutQuad).SetUpdate(true);
            }
            return null;
        }
    }
}