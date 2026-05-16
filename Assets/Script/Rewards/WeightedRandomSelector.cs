using System;
using System.Collections.Generic;
using UnityEngine;

public static class WeightedRandomSelector
{
    public static int DrawIndex<T>(IReadOnlyList<T> candidates, Func<T, int> getWeight)
    {
        if (candidates == null || getWeight == null)
            return -1;

        int totalWeight = 0;
        for (int i = 0; i < candidates.Count; i++)
        {
            totalWeight += Mathf.Max(0, getWeight(candidates[i]));
        }

        if (totalWeight <= 0)
            return -1;

        int randomValue = UnityEngine.Random.Range(0, totalWeight);
        int cumulativeWeight = 0;

        for (int i = 0; i < candidates.Count; i++)
        {
            int weight = Mathf.Max(0, getWeight(candidates[i]));
            if (weight <= 0)
                continue;

            cumulativeWeight += weight;
            if (randomValue < cumulativeWeight)
                return i;
        }

        return -1;
    }
}
