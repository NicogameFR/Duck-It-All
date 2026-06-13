using System;
using UnityEngine;
using TMPro;

// Compteur global de canards (singleton persistant, DontDestroyOnLoad).
// - `long` obligatoire : le score depasse les 2 milliards (overflow int).
// - duckCount = solde depensable ; totalProduced = cumul historique qui ne diminue
//   jamais (il sert aux seuils de deblocage et a l'objectif des 8 milliards).
// - Les evenements statiques notifient l'UI et les systemes (sauvegarde, deblocages)
//   sans les coupler au cycle de vie de l'instance.
public class DuckCounter : MonoBehaviour
{
    public static DuckCounter Instance { get; private set; }

    // Notifie chaque changement du solde depensable (UI, boutons d'achat).
    public static event Action<long> OnDuckCountChanged;
    // Notifie chaque changement du total produit (systeme de deblocage, barre de progression).
    public static event Action<long> OnTotalProducedChanged;
    // Emis quand l'instance persistante est prete (la sauvegarde s'y abonne pour restaurer l'etat).
    public static event Action<DuckCounter> OnInstanceReady;

    [SerializeField] private TMP_Text duckCountText;

    private long duckCount = 0;
    private long totalProduced = 0; // total de canards produits (ne diminue jamais) - sert aux deblocages

    // Total de canards produits depuis le debut. Depenser n'enleve rien, donc les batiments restent debloques.
    public long TotalProduced => totalProduced;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        UpdateUI();
        OnInstanceReady?.Invoke(this);
    }

    public void AddDucks(long amount)
    {
        if (amount <= 0) return;
        duckCount += amount;
        totalProduced += amount;
        UpdateUI();
        OnDuckCountChanged?.Invoke(duckCount);
        OnTotalProducedChanged?.Invoke(totalProduced);
    }

    // Renvoie true si la depense a reussi (assez de canards), false sinon.
    public bool SpendDucks(long amount)
    {
        if (duckCount < amount)
            return false;

        duckCount -= amount;
        UpdateUI();
        OnDuckCountChanged?.Invoke(duckCount);
        return true;
    }

    // Verifie qu'on a assez de canards sans rien depenser.
    public bool CanAfford(long amount)
    {
        return duckCount >= amount;
    }

    public long GetCount() => duckCount;

    // Ecrase l'etat sans passer par AddDucks : utilise par la sauvegarde (restauration)
    // et le reset de test. Ne declenche aucun feedback de gain, mais notifie l'UI.
    public void SetState(long count, long total)
    {
        duckCount = Math.Max(0L, count);
        totalProduced = Math.Max(0L, total);
        UpdateUI();
        OnDuckCountChanged?.Invoke(duckCount);
        OnTotalProducedChanged?.Invoke(totalProduced);
    }

    private void UpdateUI()
    {
        if (duckCountText != null)
            duckCountText.text = $"Ducks : {NumberFormatter.Format(duckCount)}";
    }
}
