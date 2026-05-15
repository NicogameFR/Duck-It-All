using UnityEngine;

public class Machine : MonoBehaviour
{
    [Header("Production")]
    [SerializeField] private long ducksPerClick = 1;
    [SerializeField] private long autoDucksPerSecond = 0;

    [Header("Interaction")]
    [SerializeField] private KeyCode interactionKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;

    [Header("Upgrades - Clic")]
    [SerializeField] private long clickUpgradeBaseCost = 10;
    [SerializeField] private long clickUpgradeBonus = 2;
    private int clickUpgradeLevel = 0;

    [Header("Upgrades - Auto")]
    [SerializeField] private long autoUpgradeBaseCost = 50;
    [SerializeField] private long autoUpgradeBonus = 1;
    private int autoUpgradeLevel = 0;

    private bool playerInRange = false;
    private float autoTimer = 0f;

    // Accès public pour le menu UI
    public bool IsPlayerInRange => playerInRange;
    public long DucksPerClick => ducksPerClick;
    public long AutoDucksPerSecond => autoDucksPerSecond;
    public long GetClickUpgradeCost() => clickUpgradeBaseCost * (long)Mathf.Pow(2, clickUpgradeLevel);
    public long GetAutoUpgradeCost() => autoUpgradeBaseCost * (long)Mathf.Pow(2, autoUpgradeLevel);

    private void Start()
    {
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }

    private void Update()
    {
        // Interaction manuelle avec E
        if (playerInRange && Input.GetKeyDown(interactionKey))
        {
            Interact();
        }

        // Production automatique
        if (autoDucksPerSecond > 0)
        {
            autoTimer += Time.deltaTime;
            if (autoTimer >= 1f)
            {
                DuckCounter.Instance.AddDucks(autoDucksPerSecond);
                autoTimer = 0f;
            }
        }
    }

    private void Interact()
    {
        DuckCounter.Instance.AddDucks(ducksPerClick);
    }

    // Appelé par le bouton "Upgrade clic"
    public bool BuyClickUpgrade()
    {
        long cost = GetClickUpgradeCost();
        if (DuckCounter.Instance.SpendDucks(cost))
        {
            ducksPerClick += clickUpgradeBonus;
            clickUpgradeLevel++;
            return true;
        }
        return false;
    }

    // Appelé par le bouton "Upgrade auto"
    public bool BuyAutoUpgrade()
    {
        long cost = GetAutoUpgradeCost();
        if (DuckCounter.Instance.SpendDucks(cost))
        {
            autoDucksPerSecond += autoUpgradeBonus;
            autoUpgradeLevel++;
            return true;
        }
        return false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            if (interactionPrompt != null)
                interactionPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
        }
    }
}