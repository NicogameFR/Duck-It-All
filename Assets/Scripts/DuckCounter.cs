using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DuckCounter : MonoBehaviour
{
    public static DuckCounter Instance { get; private set; }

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
    }

    public void AddDucks(long amount)
    {
        if (amount <= 0) return;
        duckCount += amount;
        totalProduced += amount;
        UpdateUI();
    }

    // Renvoie true si la depense a reussi (assez de canards), false sinon.
    public bool SpendDucks(long amount)
    {
        if (duckCount < amount)
            return false;

        duckCount -= amount;
        UpdateUI();
        return true;
    }

    // Verifie qu'on a assez de canards sans rien depenser.
    public bool CanAfford(long amount)
    {
        return duckCount >= amount;
    }

    public long GetCount() => duckCount;

    private void UpdateUI()
    {
        if (duckCountText != null)
            duckCountText.text = $"Ducks: {duckCount:N0}";
    }
}
