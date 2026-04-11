/* ====================================================================
 * 스크립트명: DialogueData.cs
 * 역할: JSON 형태로 작성된 대화 스크립트 파일의 데이터를 담아두기 위한 C# 자료구조 클래스 모음.
 * 
 * [구조 및 설명]
 * 이 스크립트는 MonoBehaviour를 상속받지 않으며, 오로지 데이터를 보관하는 역할을 합니다.
 * 유니티의 내장 JsonUtility가 원활하게 직렬화(Serialize)할 수 있도록 [Serializable] 속성이 붙어 있습니다.
 * 
 * - DialogueDatabase : 최상위 래퍼(Wrapper) 클래스입니다. 여러 개의 대화 세트를 리스트로 가집니다.
 * - DialogueData   : 단일 대화 이벤트 정보입니다. "Talk_01"과 같은 고유 ID와 세부 대사 줄을 포함합니다.
 * - DialogueLine   : 개별 대사 1줄 입니다. 누가(speaker) 무슨 말(text)을 했는지 저장합니다.
 * 
 * [외부에서의 사용법]
 * - 이 스크립트를 직접 Instantiate하거나 생성할 필요는 거의 없습니다.
 * - ConversationManager가 Json 파일을 읽어들여 이 클래스의 형태로 메모리에 저장하고 변환할 때 사용합니다.
 * ==================================================================== */

using System;
using System.Collections.Generic;

namespace Global.Story
{
    [Serializable]
    public class DialogueDatabase
    {
        [UnityEngine.Tooltip("모든 대화 묶음들의 리스트")]
        public List<DialogueData> conversations;
    }

    [Serializable]
    public class DialogueData
    {
        [UnityEngine.Tooltip("대화 이벤트의 고유 식별자 (예: 'Talk_TEST_01')")]
        public string conversationID;
        
        [UnityEngine.Tooltip("해당 대화 이벤트에 포함된 대사 줄들의 리스트")]
        public List<DialogueLine> lines;
    }

    [Serializable]
    public class DialogueLine
    {
        [UnityEngine.Tooltip("발화자의 이름")]
        public string speaker;
        
        [UnityEngine.Tooltip("발화자가 하는 대사 텍스트")]
        public string text;

        [UnityEngine.Tooltip("출력할 캐릭터 스프라이트 이름 (예: 빈칸이면 숨김, 'King_Happy' 등)")]
        public string spriteName;

        [UnityEngine.Tooltip("이 대사 출력 시 동시에 실행할 연출 명령(이벤트)들")]
        public List<DialogueCommand> commands;
    }

    [Serializable]
    public class DialogueCommand
    {
        [UnityEngine.Tooltip("실행할 연출 이벤트 (예: ShakeScreen, ShakeCharacter, MoveCharacter)")]
        public string eventName;
        
        [UnityEngine.Tooltip("이벤트 매개변수 (흔들림 강도, 혹은 x,y 좌표 등)")]
        public string eventParam;
    }
}
