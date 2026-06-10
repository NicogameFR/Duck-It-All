using System.Collections.Generic;
using UnityEngine;

// Conserve le palier courant de chaque batiment d'une scene a l'autre.
// Gere aussi la production idle globale : elle tourne en continu, meme dans
// une scene sans machines, donc le compteur de canards monte toujours.
public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance { get; private set; }

    // buildingId -> palier courant (-1 = pas encore construit)
    private readonly Dictionary<string, int> tiers = new Dictionary<string, int>();

    // buildingId -> production/seconde idle (persiste meme si le batiment est detruit)
    private readonly Dictionary<string, long> idleProduction = new Dictionary<string, long>();

    private float tickTimer;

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

    private void Update()
    {
        // Production idle globale, independante de la scene chargee.
        tickTimer += Time.deltaTime;
        if (tickTimer < 1f) return;

        int ticks = Mathf.FloorToInt(tickTimer);
        tickTimer -= ticks;

        long total = 0;
        foreach (var prod in idleProduction.Values)
            total += prod;

        if (total > 0 && DuckCounter.Instance != null)
            DuckCounter.Instance.AddDucks(total * ticks);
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

    // Production/seconde idle d'un batiment (0 si manuel ou pas construit).
    public void SetIdleProduction(string buildingId, long perSecond)
    {
        if (string.IsNullOrEmpty(buildingId)) return;
        idleProduction[buildingId] = perSecond;
    }

    public void ResetAll()
    {
        tiers.Clear();
        idleProduction.Clear();
    }
}