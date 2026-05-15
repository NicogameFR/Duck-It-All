using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DuckCounter : MonoBehaviour
{
    public static DuckCounter Instance { get; private set; }

    [SerializeField] private TMP_Text duckCountText;

    private long duckCount = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        UpdateUI();
    }

    public void AddDucks(long amount)
    {
        duckCount += amount;
        UpdateUI();
    }

    // Retourne true si la dépense a réussi (assez de canards), false sinon
    public bool SpendDucks(long amount)
    {
        if (duckCount < amount)
            return false;

        duckCount -= amount;
        UpdateUI();
        return true;
    }

    // Vérifie si on a assez sans rien dépenser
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