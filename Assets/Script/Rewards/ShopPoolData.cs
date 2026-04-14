using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopPoolData", menuName = "ScriptableData/Shop/Shop Pool Data")]
public class ShopPoolData : ScriptableObject
{
    public string poolName;
    [Min(1)] public int drawCount = 3;
    public List<ShopOfferData> offers = new List<ShopOfferData>();

    public string DisplayName => string.IsNullOrWhiteSpace(poolName) ? name : poolName;
}
