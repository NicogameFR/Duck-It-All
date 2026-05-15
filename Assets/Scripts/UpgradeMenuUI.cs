using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeMenuUI : MonoBehaviour
{
    [Header("Référence machine")]
    [SerializeField] private Machine machine;

    [Header("UI")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private Button clickUpgradeButton;
    [SerializeField] private TMP_Text clickUpgradeText;
    [SerializeField] private Button autoUpgradeButton;
    [SerializeField] private TMP_Text autoUpgradeText;

    private void Start()
    {
        // Connecte les boutons à leurs méthodes
        clickUpgradeButton.onClick.AddListener(OnClickUpgrade);
        autoUpgradeButton.onClick.AddListener(OnAutoUpgrade);

        // Cache le menu au départ
        menuPanel.SetActive(false);
    }

    private void Update()
    {
        // Affiche le menu seulement si Player est proche
        bool shouldShow = machine.IsPlayerInRange;
        if (menuPanel.activeSelf != shouldShow)
        {
            menuPanel.SetActive(shouldShow);
        }

        // Met à jour les textes des boutons et leur état
        if (shouldShow)
        {
            UpdateButtons();
        }
    }

    private void UpdateButtons()
    {
        long clickCost = machine.GetClickUpgradeCost();
        long autoCost = machine.GetAutoUpgradeCost();

       clickUpgradeText.text = $"Upgrade Clic ({clickCost} ducks)\n+{machine.DucksPerClick} par clic actuel";
       autoUpgradeText.text = $"Upgrade Auto ({autoCost} ducks)\n{machine.AutoDucksPerSecond}/sec actuel";

        // Grise les boutons si on ne peut pas se les payer
        clickUpgradeButton.interactable = DuckCounter.Instance.CanAfford(clickCost);
        autoUpgradeButton.interactable = DuckCounter.Instance.CanAfford(autoCost);
    }

    private void OnClickUpgrade()
    {
        machine.BuyClickUpgrade();
    }

    private void OnAutoUpgrade()
    {
        machine.BuyAutoUpgrade();
    }
}