using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Relic", menuName = "ScriptableObjects/Relic/RelicData")]
public class Relic : ScriptableObject
{
    public string relicName;
    
    [TextArea]
    public string description;
    
    public Sprite relicIcon;

    // 이 유물이 보유한 효과들 (하나의 유물이 다수의 효과/타이밍을 가질 수 있음)
    public List<RelicEffect> effects = new List<RelicEffect>();
}