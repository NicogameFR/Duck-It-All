using UnityEngine;

public enum BuildingType
{
    Manual, // produces on click / interaction (Quack-O-Matic)
    Idle    // produces automatically over time
}

[System.Serializable]
public struct BuildingTier
{
    public string tierName;   // displayed name of this tier
    public long upgradeCost;  // cost to reach this tier (tier 0 = build cost)
    public long production;    // c/clic if Manual, c/s if Idle
    public Sprite[] frames;    // animation frames for this tier (played in loop)
}

[CreateAssetMenu(fileName = "BuildingData", menuName = "DuckItAll/Building Data")]
public class BuildingData : ScriptableObject
{
    [Tooltip("Unique key used to save/restore the tier across scenes. Must differ for each building.")]
    public string buildingId;

    public string displayName;
    public BuildingType type = BuildingType.Idle;

    [Tooltip("Total ducks PRODUCED before this building becomes available.")]
    public long unlockThreshold;

    [Tooltip("6 tiers expected: palier 0 (build) + 5 upgrades. Each tier has its own animation frames.")]
    public BuildingTier[] tiers;

    public int MaxTier => tiers != null && tiers.Length > 0 ? tiers.Length - 1 : 0;

    public BuildingTier GetTier(int index)
    {
        if (tiers == null || tiers.Length == 0) return default;
        index = Mathf.Clamp(index, 0, tiers.Length - 1);
        return tiers[index];
    }
}
