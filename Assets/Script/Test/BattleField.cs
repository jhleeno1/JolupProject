using System.Collections.Generic;

[System.Serializable]
public class BattleField
{
    public List<Unit> allies = new List<Unit>();
    public List<Unit> enemies = new List<Unit>();

    // 모든 생존 유닛 반환
    public List<Unit> GetAllAliveUnits()
    {
        List<Unit> aliveUnits = new List<Unit>();
        foreach (var unit in allies) { if (!unit.isDead) aliveUnits.Add(unit); }
        foreach (var unit in enemies) { if (!unit.isDead) aliveUnits.Add(unit); }
        return aliveUnits;
    }
}