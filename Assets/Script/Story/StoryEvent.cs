/* ====================================================================
 * 스크립트명: StoryEvent.cs
 * 역할: 스크립터블 오브젝트(ScriptableObject) 기반의 개별 스토리 이벤트 템플릿의 최상위 부모 클래스.
 * 
 * [변수 역할]
 * - eventID: 이벤트의 고유 이름. 1회성일 경우 자동으로 [이름_Done]이라는 완료 키 생성의 기준이 됨.
 * - triggerType: 이 이벤트를 언제(키 획득 즉시 / 씬 입장 시 등) 검사할 것인지 결정.
 * - executionMode: 이 이벤트를 대기열(Queue)에 올려 순서대로 틀 것인지, 조건이 맞자마자 즉시 실행시킬 것인지 결정.
 * - isOneTimeEvent: true로 체크하면 이벤트 로직이 완전히 종료된 직후에 [eventID_Done] 키를 자동 획득하게 하여 영원히 재실행을 방지함.
 * - requiredKeys: 여기에 적힌 Key를 플레이어가 모두 가지고 있어야만 실행 가능.
 * - excludedKeys: 여기에 적힌 Key 중 하나라도 플레이어가 가지고 있다면 절대 실행 배제.
 * 
 * [함수 역할]
 * - CanExecute(): Manager로부터 호출되어, 위에 설정한 requiredKeys와 excludedKeys 조건을 통과했는지 1차적으로 판별해주는 문지기 함수.
 * - Execute(): 조건이 맞아 이벤트가 발동할 때 호출되는 내용물. 자식 클래스가 덮어쓰도록(virtual) 설계됨.
 * 
 * [새로운 요소를 추가/수정하려면?]
 * - Q. "몬스터 스폰 이벤트", "화면 흔들림 이벤트" 등을 새로 추가하려면?
 *   => 이 클래스를 직접 수정하지 마세요. Project 창에서 새 C# 스크립트를 만들고 `public class SpawnEvent : StoryEvent` 처럼 상속받게 한 뒤, 그 파일 안에서 `Execute` 함수를 덮어쓰기(override)하여 연출 로직만 짜면 됩니다.
 * ==================================================================== */

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Global.Story
{
    [CreateAssetMenu(fileName = "NewStoryEvent", menuName = "Story/Story Event")]
    public class StoryEvent : ScriptableObject
    {
        [Header("이벤트 식별자")]
        [Tooltip("고유 ID. 1회성 이벤트인 경우 완료 시 이 ID를 이용해 [ID_Done] 키를 자동 발급합니다.")]
        public string eventID;

        [Header("실행 정책")]
        [Tooltip("이벤트가 평가되는 시점")]
        public EventTriggerType triggerType = EventTriggerType.OnKeyAcquired;

        [Tooltip("이벤트의 실행 방식 (백그라운드 즉시 vs 큐 순차실행)")]
        public EventExecutionMode executionMode = EventExecutionMode.Immediate;

        [Tooltip("체크 시 연출이 종료되면 [이벤트ID_Done] 네거티브 키를 세이브에 등록하여 다시는 발동하지 않게 합니다.")]
        public bool isOneTimeEvent = true;

        [Header("조건 설정")]
        [Tooltip("이 키들을 모두 보유하고 있어야 이벤트를 실행할 수 있습니다.")]
        public List<StoryKey> requiredKeys = new List<StoryKey>();
        
        [Tooltip("이 키들 중 하나라도 보유하고 있다면 절대로 이벤트를 실행하지 않습니다.")]
        public List<StoryKey> excludedKeys = new List<StoryKey>();

        /// <summary>
        /// 해당 이벤트가 현재 상황에서 실행 가능한(자격이 되는) 상태인지 검사합니다.
        /// </summary>
        public virtual bool CanExecute(StoryManager storyManager)
        {
            // 1. 1회성 이벤트인 경우 완료 이력(네거티브 키)이 있는지 최우선으로 검사 (무한 반복 원천 차단)
            if (isOneTimeEvent && storyManager.HasKey($"{eventID}_Done"))
            {
                return false;
            }

            // 2. 필수 키 검사
            foreach (var key in requiredKeys)
            {
                if (!storyManager.MatchKeyExact(key))
                {
                    return false;
                }
            }

            // 3. 배제 키 (네거티브 분기) 검사
            foreach (var key in excludedKeys)
            {
                if (storyManager.MatchKeyExact(key))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 실제 이벤트 실행 로직. 자식 클래스(ex: ConversationEvent, CinematicEvent 등)에서 오버라이드하여 구체적인 연출을 작성합니다.
        /// </summary>
        /// <param name="onComplete">이벤트 내 모든 연출이 종료된 후 반드시 호출해야 하는 매니저 알림 콜백</param>
        public virtual void Execute(System.Action onComplete)
        {
            Debug.Log($"[StoryEvent] '{eventID}' 이벤트 연출 시작!");
            
            // TODO: 기본 로직은 상속 전용이므로 곧바로 끝났다고 통보함
            onComplete?.Invoke();
        }
    }
}
