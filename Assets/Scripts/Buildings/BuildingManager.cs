using System.Collections.Generic;
using UnityEngine;

/// Keeps every building's current tier alive across scene changes.
/// Each Building stores its tier here; when a scene reloads, the Building
/// reads it back so upgrades are never lost when the player changes scene.
public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance { get; private set; }

    // buildingId -> current tier (-1 = not built yet)
    private readonly Dictionary<string, int> tiers = new Dictionary<string, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public int GetTier(string buildingId)
    {
        if (string.IsNullOrEmpty(buildingId)) return -1;
        return tiers.TryGetValue(buildingId, out int t) ? t : -1;
    }

    public void SetTier(string buildingId, int tier)
    {
        if (string.IsNullOrEmpty(buildingId)) return;
        tiers[buildingId] = tier;
    }

    public bool HasState(string buildingId)
        => !string.IsNullOrEmpty(buildingId) && tiers.ContainsKey(buildingId);

    public void ResetAll() => tiers.Clear();
}
