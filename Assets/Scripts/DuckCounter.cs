using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DuckCounter : MonoBehaviour
{
    public static DuckCounter Instance { get; private set; }

    [SerializeField] private TMP_Text duckCountText;

    private long duckCount = 0;
    private long totalProduced = 0; // lifetime ducks produced (never decreases) - used for unlocks

    // Total ducks ever produced. Spending does not reduce it, so buildings stay unlocked.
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

    // Returns true if the spend succeeded (enough ducks), false otherwise.
    public bool SpendDucks(long amount)
    {
        if (duckCount < amount)
            return false;

        duckCount -= amount;
        UpdateUI();
        return true;
    }

    // Checks affordability without spending.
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
