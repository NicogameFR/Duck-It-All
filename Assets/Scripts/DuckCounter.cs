using UnityEngine;
using UnityEngine.UI;
using TMPro; // si tu utilises TextMeshPro (recommandé)

public class DuckCounter : MonoBehaviour
{
    public static DuckCounter Instance { get; private set; }

    [SerializeField] private TMP_Text duckCountText; // glisse le Text du HUD ici
    // Si tu utilises l'ancien UI Text : remplace TMP_Text par Text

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

    public long GetCount() => duckCount;

    private void UpdateUI()
    {
        if (duckCountText != null)
            duckCountText.text = $"Ducks: {duckCount:N0}";
    }
}