using System.Collections.Generic;
using UnityEngine;

// Conserve le palier courant de chaque batiment d'une scene a l'autre.
// Chaque Building y stocke son palier ; quand une scene se recharge, le Building
// le relit, donc les ameliorations ne sont jamais perdues en changeant de scene.
public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance { get; private set; }

    // buildingId -> palier courant (-1 = pas encore construit)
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
