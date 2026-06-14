using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sauvegarde / chargement de la partie en JSON :
//   %AppData%/../LocalLow/<Company>/<Product>/duckitall_save.json
// - Auto-save toutes les 30 s + a la fermeture (OnApplicationQuit / OnApplicationPause).
// - Gains hors-ligne au chargement : production idle sauvegardee x temps ecoule,
//   plafonne a 4 h, appliques via AddDucks (les deblocages franchis sont annonces).
// - Reset cache pour les tests : Ctrl+Shift+R (efface tout + recharge la scene).
// JSON prefere a PlayerPrefs : long supporte nativement, lisible, debuggable.
// Singleton auto-cree au lancement : rien a placer dans les scenes.
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    // (gains, secondes ecoulees) emis apres application des gains hors-ligne.
    public static event Action<long, double> OnOfflineProgressApplied;

    private const string FileName = "duckitall_save.json";
    private const float AutosaveInterval = 30f;       // periodicite de l'auto-save (s)
    private const double OfflineCapSeconds = 4 * 3600; // plafond des gains hors-ligne : 4 h

    private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        // Le manager des batiments doit exister avant la restauration des paliers.
        BuildingManager.EnsureExists();
        if (Instance == null)
            new GameObject("SaveManager").AddComponent<SaveManager>();
    }

    private SaveData loaded;        // donnees lues sur disque (null si aucune sauvegarde)
    private bool offlineApplied;    // garde : gains hors-ligne appliques une seule fois par session
    private float autosaveTimer;
    private double playTimeSeconds; // temps de jeu cumule, sauvegarde
    private long cachedCount;       // derniers totaux connus, au cas ou DuckCounter
    private long cachedTotal;       // serait absent de la scene au moment du Save()

    public double PlayTimeSeconds => playTimeSeconds;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Load();

        DuckCounter.OnInstanceReady += HandleCounterReady;
        DuckCounter.OnDuckCountChanged += HandleCountChanged;
        DuckCounter.OnTotalProducedChanged += HandleTotalChanged;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        DuckCounter.OnInstanceReady -= HandleCounterReady;
        DuckCounter.OnDuckCountChanged -= HandleCountChanged;
        DuckCounter.OnTotalProducedChanged -= HandleTotalChanged;
    }

    private void Start()
    {
        // Tous les singletons bootstrappes existent desormais : pousse les valeurs
        // chargees dont l'ordre de creation ne permettait pas la restauration en Awake.
        if (loaded != null && ClickController.Instance != null)
            ClickController.Instance.ClickMultiplier = Math.Max(1L, loaded.clickMultiplier);

        if (loaded != null && LootManager.Instance != null)
            LootManager.Instance.RestoreState(loaded.lootOpenCount, loaded.lootObtained);
    }

    private void Update()
    {
        playTimeSeconds += Time.unscaledDeltaTime;

        autosaveTimer += Time.unscaledDeltaTime;
        if (autosaveTimer >= AutosaveInterval)
        {
            autosaveTimer = 0f;
            Save();
        }

        // Raccourci de reset cache pour les tests : Ctrl+Shift+R.
        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (ctrl && shift && Input.GetKeyDown(KeyCode.R))
            ResetSave();
    }

    private void OnApplicationQuit() => Save();

    private void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    // ====== Chargement ======

    private void Load()
    {
        try
        {
            if (!File.Exists(SavePath)) return;
            loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager] Sauvegarde illisible, partie neuve : {e.Message}");
            loaded = null;
        }
        if (loaded == null) return;

        playTimeSeconds = loaded.playTimeSeconds;
        cachedCount = loaded.duckCount;
        cachedTotal = loaded.totalProduced;

        // Restaure paliers + taux idle : la production tourne des maintenant,
        // meme avant d'avoir charge une scene contenant des machines.
        var tiers = new Dictionary<string, int>();
        var rates = new Dictionary<string, long>();
        if (loaded.buildingIds != null)
        {
            for (int i = 0; i < loaded.buildingIds.Length; i++)
            {
                string id = loaded.buildingIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                if (loaded.buildingTiers != null && i < loaded.buildingTiers.Length)
                    tiers[id] = loaded.buildingTiers[i];
                if (loaded.idleRates != null && i < loaded.idleRates.Length)
                    rates[id] = loaded.idleRates[i];
            }
        }
        if (BuildingManager.Instance != null)
            BuildingManager.Instance.RestoreState(tiers, rates);
    }

    // Appele par l'evenement OnInstanceReady : le compteur de la scene vient d'exister.
    private void HandleCounterReady(DuckCounter counter)
    {
        if (loaded == null) return;

        // Baseline AVANT SetState : les seuils deja franchis ne sont pas re-annonces.
        if (UnlockManager.Instance != null)
            UnlockManager.Instance.InitializeBaseline(loaded.totalProduced);

        counter.SetState(loaded.duckCount, loaded.totalProduced);
        ApplyOfflineProgress(counter);
    }

    private void ApplyOfflineProgress(DuckCounter counter)
    {
        if (offlineApplied || loaded == null) return;
        offlineApplied = true;

        double elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - loaded.lastSaveUnix;
        elapsed = Math.Clamp(elapsed, 0d, OfflineCapSeconds);

        long idlePerSecond = BuildingManager.Instance != null ? BuildingManager.Instance.TotalIdlePerSecond : 0;
        long gains = (long)(idlePerSecond * elapsed);
        if (gains <= 0) return;

        // AddDucks (et non SetState) : les seuils franchis hors-ligne declenchent leurs annonces.
        counter.AddDucks(gains);
        OnOfflineProgressApplied?.Invoke(gains, elapsed);
    }

    private void HandleCountChanged(long count) => cachedCount = count;
    private void HandleTotalChanged(long total) => cachedTotal = total;

    // ====== Ecriture ======

    public void Save()
    {
        var data = new SaveData
        {
            duckCount = DuckCounter.Instance != null ? DuckCounter.Instance.GetCount() : cachedCount,
            totalProduced = DuckCounter.Instance != null ? DuckCounter.Instance.TotalProduced : cachedTotal,
            playTimeSeconds = playTimeSeconds,
            lastSaveUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            clickMultiplier = ClickController.Instance != null ? ClickController.Instance.ClickMultiplier : 1,
        };

        // JsonUtility ne serialise pas les dictionnaires : tableaux paralleles.
        var tiers = BuildingManager.Instance != null ? BuildingManager.Instance.SnapshotTiers() : new Dictionary<string, int>();
        var rates = BuildingManager.Instance != null ? BuildingManager.Instance.SnapshotIdleRates() : new Dictionary<string, long>();
        var ids = new List<string>(tiers.Keys);
        foreach (var id in rates.Keys)
            if (!ids.Contains(id)) ids.Add(id);

        data.buildingIds = ids.ToArray();
        data.buildingTiers = new int[ids.Count];
        data.idleRates = new long[ids.Count];
        for (int i = 0; i < ids.Count; i++)
        {
            data.buildingTiers[i] = tiers.TryGetValue(ids[i], out int tier) ? tier : -1;
            data.idleRates[i] = rates.TryGetValue(ids[i], out long rate) ? rate : 0;
        }

        if (LootManager.Instance != null)
        {
            data.lootOpenCount = LootManager.Instance.OpenCount;
            data.lootObtained = LootManager.Instance.GetObtainedFlags();
        }

        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveManager] Echec de sauvegarde : {e.Message}");
        }
    }

    // ====== Reset (tests) ======

    // Existence d'une sauvegarde sur disque (pour griser le bouton "Continuer").
    public static bool HasSave() => File.Exists(SavePath);

    // Menu "Continuer" : relit le fichier et l'applique au compteur s'il existe deja en scene.
    public void ReloadSave()
    {
        offlineApplied = false;
        Load();
        if (loaded != null && DuckCounter.Instance != null)
            HandleCounterReady(DuckCounter.Instance);
    }

    // Menu "Nouvelle partie" : efface la sauvegarde et remet tout a zero, SANS recharger de scene.
    public void StartNewGame()
    {
        try { if (File.Exists(SavePath)) File.Delete(SavePath); }
        catch (Exception e) { Debug.LogWarning($"[SaveManager] Echec de suppression : {e.Message}"); }

        loaded = null;
        playTimeSeconds = 0;
        autosaveTimer = 0f;
        cachedCount = 0;
        cachedTotal = 0;
        offlineApplied = false;

        if (BuildingManager.Instance != null) BuildingManager.Instance.ResetAll();
        if (UnlockManager.Instance != null) UnlockManager.Instance.ResetAll();
        if (ClickController.Instance != null) ClickController.Instance.ClickMultiplier = 1;
        if (LootManager.Instance != null) LootManager.Instance.ResetAll();
        if (DuckCounter.Instance != null) DuckCounter.Instance.SetState(0, 0);

        PlayerPrefs.DeleteKey(VictoryScreen.SeenKey); // l'ecran de victoire pourra se redeclencher
        AmbientActivity.Reset();                      // pas d'animation d'ambiance "bloquee" heritee
    }

    // Reset de test (Ctrl+Shift+R) : comme une nouvelle partie + rechargement de la scene active.
    public void ResetSave()
    {
        StartNewGame();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        Debug.Log("[SaveManager] Sauvegarde reinitialisee (Ctrl+Shift+R).");
    }
}

// Schema du fichier JSON. Tableaux paralleles indexes par batiment.
[Serializable]
public class SaveData
{
    public int version = 1;
    public long duckCount;          // solde depensable
    public long totalProduced;      // cumul historique (deblocages, objectif 8 Md)
    public double playTimeSeconds;  // temps de jeu total
    public long lastSaveUnix;       // horodatage Unix (calcul des gains hors-ligne)
    public long clickMultiplier = 1;
    public string[] buildingIds;
    public int[] buildingTiers;     // palier courant (-1 = pas construit)
    public long[] idleRates;        // production idle/s au moment du save
    public int lootOpenCount;       // nombre d'ouvertures de lootbox (cout croissant)
    public int[] lootObtained;      // trophees obtenus (1/0), indexe comme LootManager.Loots
}
