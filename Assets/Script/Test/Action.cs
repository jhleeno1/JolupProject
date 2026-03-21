using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public enum ActionType 
{ 
    Attack, 
    Defend 
}

[CreateAssetMenu(fileName = "New Action", menuName = "ScriptableObjects/Action")]
public class Action : ScriptableObject
{
    public ActionType type;
    public int value; // 공격일 땐 공격 값(데미지), 방어일 땐 수비 값
    public int cost = 1; // 행동을 사용할 때 소모되는 피로도 코스트

    // 이 행동이 가진 특수 효과들 (다형성 지원을 위해 SerializeReference 사용)
    [SerializeReference]
    public List<ActionEffect> effects = new List<ActionEffect>();
}