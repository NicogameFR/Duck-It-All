using System;
using System.Collections.Generic;
using UnityEngine;

// Surveille le total de canards produits et ANNONCE le deblocage des batiments
// (popup, son, changement de palier visuel cote feedback).
// La verite "debloque / verrouille" reste calculee depuis totalProduced (monotone,
// ne diminue jamais) : ce manager ne gere que les notifications - une seule par
// batiment - et l'info "prochain deblocage" pour la barre de progression du HUD.
// Les BuildingData sont decouverts via Resources (Assets/Resources/Buildings).
public class UnlockManager : MonoBehaviour
{
    public static UnlockManager Instance { get; private set; }

    // Emis une seule fois par batiment, au franchissement de son seuil.
    public static event Action<BuildingData> OnBuildingUnlocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("UnlockManager").AddComponent<UnlockManager>();
    }

    private BuildingData[] allBuildings = Array.Empty<BuildingData>();
    private readonly HashSet<string> announced = new HashSet<string>();
    private long lastCheckedTotal;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        allBuildings = Resources.LoadAll<BuildingData>("");
    }

    private void OnEnable() => DuckCounter.OnTotalProducedChanged += HandleTotalProduced;
    private void OnDisable() => DuckCounter.OnTotalProducedChanged -= HandleTotalProduced;

    // Fixe le point de depart des annonces : les seuils deja atteints par une partie
    // chargee ne redeclenchent pas de popup (appele par SaveManager a la restauration).
    public void InitializeBaseline(long totalProduced)
    {
        lastCheckedTotal = Math.Max(0L, totalProduced);
    }

    public void ResetAll()
    {
        lastCheckedTotal = 0;
        announced.Clear();
    }

    private void HandleTotalProduced(long total)
    {
        foreach (var data in allBuildings)
        {
            if (data == null || string.IsNullOrEmpty(data.buildingId)) continue;
            // Seuil strictement franchi depuis le dernier controle -> annonce unique.
            // (Les seuils a 0, debloques d'origine, ne sont jamais annonces.)
            if (data.unlockThreshold > lastCheckedTotal
                && data.unlockThreshold <= total
                && announced.Add(data.buildingId))
            {
                OnBuildingUnlocked?.Invoke(data);
            }
        }
        if (total > lastCheckedTotal) lastCheckedTotal = total;
    }

    // Prochain batiment encore verrouille (pour la barre de progression du HUD).
    public bool TryGetNextUnlock(long totalProduced, out BuildingData next)
    {
        next = null;
        long best = long.MaxValue;
        foreach (var data in allBuildings)
        {
            if (data == null) continue;
            if (data.unlockThreshold > totalProduced && data.unlockThreshold < best)
            {
                best = data.unlockThreshold;
                next = data;
            }
        }
        return next != null;
    }
}
