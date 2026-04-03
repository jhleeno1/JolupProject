using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Unit Visual Data", menuName = "ScriptableObjects/UnitVisualData")]
public class UnitVisualData : ScriptableObject
{
    [Header("Idle 상태 (통상) - 기본적으로 첫 번째 이미지를 씁니다.")]
    public List<Sprite> idleSprites = new List<Sprite>();

    [Header("Attack 상태 (공격) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> attackSprites = new List<Sprite>();

    [Header("Hit 상태 (피격) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> hitSprites = new List<Sprite>();

    [Header("Defend 상태 (수비) - 재생 시 무작위로 하나 선택")]
    public List<Sprite> defendSprites = new List<Sprite>();
}
