using System.Collections.Generic;
using UnityEngine;

// Conserve le palier courant de chaque batiment d'une scene a l'autre.
// Gere aussi la production idle globale : elle tourne en continu, meme dans
// une scene sans machines, donc le compteur de canards monte toujours.
// Expose des snapshots/restauration pour le systeme de sauvegarde (SaveManager).
public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance { get; private set; }

    // Cree le manager s'il n'existe pas encore (appele par Building et SaveManager).
    public static void EnsureExists()
    {
        if (Instance == null)
            new GameObject("BuildingManager").AddComponent<BuildingManager>();
    }

    // buildingId -> palier courant (-1 = pas encore construit)
    private readonly Dictionary<string, int> tiers = new Dictionary<string, int>();

    // buildingId -> production/seconde idle (persiste meme si le batiment est detruit)
    private readonly Dictionary<string, long> idleProduction = new Dictionary<string, long>();

    private float tickTimer;

    // Production idle totale par seconde (affichage HUD + calcul des gains hors-ligne).
    public long TotalIdlePerSecond
    {
        get
        {
            long total = 0;
            foreach (var prod in idleProduction.Values)
                total += prod;
            return total;
        }
    }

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

        long total = TotalIdlePerSecond;
        if (total > 0 && DuckCounter.Instance != null)
            DuckCounter.Instance.AddDucks(NeighborEvent.Apply(LootManager.ApplyProduction(RandomEventManager.Apply(total))) * ticks); // evenement + trophees + malus voisin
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

    // Copies de l'etat courant pour la sauvegarde (JsonUtility ne serialise pas les dictionnaires).
    public Dictionary<string, int> SnapshotTiers()
        => new Dictionary<string, int>(tiers);

    public Dictionary<string, long> SnapshotIdleRates()
        => new Dictionary<string, long>(idleProduction);

    // Restauration depuis la sauvegarde : les taux idle sont restaures aussi pour
    // que la production tourne avant meme d'avoir charge une scene avec machines.
    public void RestoreState(Dictionary<string, int> savedTiers, Dictionary<string, long> savedRates)
    {
        tiers.Clear();
        idleProduction.Clear();
        if (savedTiers != null)
            foreach (var kv in savedTiers) tiers[kv.Key] = kv.Value;
        if (savedRates != null)
            foreach (var kv in savedRates) idleProduction[kv.Key] = kv.Value;
    }

    public void ResetAll()
    {
        tiers.Clear();
        idleProduction.Clear();
    }
}
