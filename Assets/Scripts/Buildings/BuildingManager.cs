using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Conserve le palier courant de chaque batiment d'une scene a l'autre.
// Gere aussi la production idle globale : elle tourne en continu, meme dans
// une scene sans machines, donc le compteur de canards monte toujours.
// Persistance : les paliers sont sauvegardes/recharges via SaveSystem (PlayerPrefs).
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
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    // Retour au menu = fin de session : on libere le manager pour repartir propre
    // (les paliers seront recharges depuis la sauvegarde a la prochaine partie).
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "mainMenu")
            Destroy(gameObject);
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
        if (tiers.TryGetValue(buildingId, out int t)) return t;
        // Chargement paresseux depuis la sauvegarde (mode "Continuer").
        if (SaveSystem.LoadRequested && SaveSystem.TryLoadTier(buildingId, out int saved))
        {
            tiers[buildingId] = saved;
            return saved;
        }
        return -1;
    }

    public void SetTier(string buildingId, int tier)
    {
        if (string.IsNullOrEmpty(buildingId)) return;
        tiers[buildingId] = tier;
        SaveSystem.SaveTier(buildingId, tier); // persiste sur disque
    }

    public bool HasState(string buildingId)
    {
        if (string.IsNullOrEmpty(buildingId)) return false;
        if (tiers.ContainsKey(buildingId)) return true;
        if (SaveSystem.LoadRequested && SaveSystem.TryLoadTier(buildingId, out int saved))
        {
            tiers[buildingId] = saved;
            return true;
        }
        return false;
    }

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
