using UnityEngine;

public class Machine : MonoBehaviour
{
    [Header("Production")]
    [SerializeField] private long ducksPerClick = 1;
    [SerializeField] private long autoDucksPerSecond = 0;

    [Header("Interaction")]
    [SerializeField] private KeyCode interactionKey = KeyCode.E;
    [SerializeField] private GameObject interactionPrompt;

    [Header("Sound")]
    [SerializeField] private AudioClip interactionSound;
    [SerializeField] private AudioClip clickUpgradeSound;
    [SerializeField] private AudioClip autoUpgradeSound;
    private AudioSource audioSource;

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

    public bool IsPlayerInRange => playerInRange;
    public long DucksPerClick => ducksPerClick;
    public long AutoDucksPerSecond => autoDucksPerSecond;
    public long GetClickUpgradeCost() => clickUpgradeBaseCost * (long)Mathf.Pow(2, clickUpgradeLevel);
    public long GetAutoUpgradeCost() => autoUpgradeBaseCost * (long)Mathf.Pow(2, autoUpgradeLevel);

    private void Start()
    {
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
        audioSource = GetComponent<AudioSource>();
    }

    private void Update()
    {
        if (playerInRange && Input.GetKeyDown(interactionKey))
            Interact();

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
        if (audioSource != null && interactionSound != null)
            audioSource.PlayOneShot(interactionSound, GameAudio.MachineInteract);
    }

    public bool BuyClickUpgrade()
    {
        long cost = GetClickUpgradeCost();
        if (DuckCounter.Instance.SpendDucks(cost))
        {
            ducksPerClick += clickUpgradeBonus;
            clickUpgradeLevel++;
            if (audioSource != null && clickUpgradeSound != null)
            audioSource.PlayOneShot(clickUpgradeSound, GameAudio.MachineUpgrade);
            return true;
        }
        return false;
    }

    public bool BuyAutoUpgrade()
    {
        long cost = GetAutoUpgradeCost();
        if (DuckCounter.Instance.SpendDucks(cost))
        {
            autoDucksPerSecond += autoUpgradeBonus;
            autoUpgradeLevel++;
            if (audioSource != null && autoUpgradeSound != null)
            audioSource.PlayOneShot(autoUpgradeSound, GameAudio.MachineUpgrade);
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