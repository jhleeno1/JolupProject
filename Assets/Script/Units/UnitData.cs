using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Unit Data", menuName = "ScriptableObjects/UnitData")]
public class UnitData : ScriptableObject
{
    public string unitName;
    public int maxHp;
    public int fatigue;
    public int speed;
    public List<Action> attackActions = new List<Action>();
    public List<Action> defenseActions = new List<Action>();
    public List<UnitSpecialEffect> specialEffects = new List<UnitSpecialEffect>();
}
