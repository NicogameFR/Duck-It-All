using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Gere le panneau d'amelioration d'un Building. Affiche le panneau quand le joueur
// est a portee et met a jour le titre / l'info / le bouton a chaque frame.
// A placer sur l'objet Canvas ; menuPanel est un enfant qu'on affiche ou cache.
public class BuildingUpgradeUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Building building;
    [SerializeField] private GameObject menuPanel;

    [Header("Interface")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionButtonText;

    private void Start()
    {
        if (actionButton != null)
            actionButton.onClick.AddListener(OnAction);
        if (menuPanel != null)
            menuPanel.SetActive(false);
    }

    private void Update()
    {
        if (building == null) return;
        bool show = building.IsPlayerInRange;
        if (menuPanel != null && menuPanel.activeSelf != show)
            menuPanel.SetActive(show);
        if (show) Refresh();
    }

    private void Refresh()
    {
        var data = building.Data;
        if (data == null) return;

        if (titleText != null) titleText.text = building.CurrentTierName();

        string unit = data.type == BuildingType.Manual ? "c/clic" : "c/s";

        if (!building.IsUnlocked)
        {
            // Affiche la progression vers le seuil pour donner un objectif clair.
            long total = DuckCounter.Instance != null ? DuckCounter.Instance.TotalProduced : 0;
            double pct = data.unlockThreshold > 0 ? (double)total / data.unlockThreshold * 100.0 : 100.0;
            if (infoText != null)
                infoText.text = $"Verrouille - {pct:0}%\nDebloque a {NumberFormatter.Format(data.unlockThreshold)} canards\n({NumberFormatter.Format(total)} produits)";
            SetButton("Verrouille", false);
            return;
        }

        if (building.IsMaxed)
        {
            if (infoText != null)
                infoText.text = $"Production : {NumberFormatter.Format(building.CurrentProduction())} {unit}\nNiveau maximum";
            SetButton("Niveau max", false);
            return;
        }

        long cost = building.NextCost();
        bool canAfford = DuckCounter.Instance != null && DuckCounter.Instance.CanAfford(cost);

        if (!building.IsBuilt)
        {
            if (infoText != null)
                infoText.text = $"Produit {NumberFormatter.Format(data.GetTier(0).production)} {unit}";
            SetButton($"Construire - {NumberFormatter.Format(cost)}", canAfford);
        }
        else
        {
            if (infoText != null)
                infoText.text = $"Production : {NumberFormatter.Format(building.CurrentProduction())} {unit}\n-> {building.NextTierName()}";
            SetButton($"Ameliorer - {NumberFormatter.Format(cost)}", canAfford);
        }
    }

    private void SetButton(string label, bool interactable)
    {
        if (actionButtonText != null) actionButtonText.text = label;
        if (actionButton != null) actionButton.interactable = interactable;
    }

    private void OnAction() => building.TryBuildOrUpgrade();
}
