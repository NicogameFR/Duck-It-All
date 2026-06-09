using UnityEngine;

/// A building / machine driven by a BuildingData asset.
/// Handles unlocking, building, upgrading (single tier track), production
/// (manual click or idle auto), and persists its tier across scene changes
/// through BuildingManager.
[RequireComponent(typeof(AudioSource))]
public class Building : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private BuildingData data;

    [Header("Interaction")]
    [SerializeField] private KeyCode interactionKey = KeyCode.E;
    [SerializeField] private bool clickToProduce = true;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SpriteAnimator spriteAnimator;

    [Header("Sounds")]
    [SerializeField] private AudioClip produceSound;
    [SerializeField] private AudioClip upgradeSound;
    [SerializeField] private AudioClip unlockSound;

    private AudioSource audioSource;
    private int currentTier = -1; // -1 = not built
    private bool playerInRange;
    private float autoTimer;

    public BuildingData Data => data;
    public int CurrentTier => currentTier;
    public bool IsPlayerInRange => playerInRange;
    public bool IsBuilt => currentTier >= 0;
    public bool IsMaxed => data != null && currentTier >= data.MaxTier;
    public bool IsUnlocked => data == null || TotalProduced() >= data.unlockThreshold;

    private long TotalProduced()
        => DuckCounter.Instance != null ? DuckCounter.Instance.TotalProduced : 0;

    /// Cost of the next action (build if not built, else upgrade). -1 if maxed.
    public long NextCost()
    {
        if (data == null) return -1;
        if (currentTier < 0) return data.GetTier(0).upgradeCost;
        if (currentTier < data.MaxTier) return data.GetTier(currentTier + 1).upgradeCost;
        return -1;
    }

    public long CurrentProduction()
        => (data == null || currentTier < 0) ? 0 : data.GetTier(currentTier).production;

    public string CurrentTierName()
    {
        if (data == null) return "";
        return currentTier < 0 ? data.displayName : data.GetTier(currentTier).tierName;
    }

    public string NextTierName()
    {
        if (data == null || currentTier >= data.MaxTier) return "";
        return data.GetTier(currentTier + 1).tierName;
    }

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteAnimator == null) spriteAnimator = GetComponent<SpriteAnimator>();
    }

    private void Start()
    {
        EnsureManager();
        LoadState();
        ApplyVisual();
    }

    private static void EnsureManager()
    {
        if (BuildingManager.Instance == null)
        {
            var go = new GameObject("BuildingManager");
            go.AddComponent<BuildingManager>();
        }
    }

    private void LoadState()
    {
        if (data == null) return;
        var mgr = BuildingManager.Instance;
        if (mgr != null && mgr.HasState(data.buildingId))
        {
            currentTier = mgr.GetTier(data.buildingId);
        }
        else
        {
            // Auto-build buildings that are free & unlocked from the start (Quack-O-Matic).
            currentTier = (data.unlockThreshold <= 0 && data.GetTier(0).upgradeCost <= 0) ? 0 : -1;
            Save();
        }
    }

    private void Save()
    {
        if (data != null && BuildingManager.Instance != null)
            BuildingManager.Instance.SetTier(data.buildingId, currentTier);
    }

    private void Update()
    {
        if (data == null) return;

        if (data.type == BuildingType.Manual && IsBuilt && playerInRange
            && Input.GetKeyDown(interactionKey))
        {
            Produce();
        }

        if (data.type == BuildingType.Idle && IsBuilt)
        {
            autoTimer += Time.deltaTime;
            if (autoTimer >= 1f)
            {
                int ticks = Mathf.FloorToInt(autoTimer);
                autoTimer -= ticks;
                if (DuckCounter.Instance != null)
                    DuckCounter.Instance.AddDucks(CurrentProduction() * ticks);
            }
        }
    }

    private void OnMouseDown()
    {
        if (clickToProduce && data != null && data.type == BuildingType.Manual && IsBuilt)
            Produce();
    }

    private void Produce()
    {
        if (DuckCounter.Instance != null)
            DuckCounter.Instance.AddDucks(CurrentProduction());
        PlaySound(produceSound);
    }

    /// Called by the UI button: builds the building if not built, otherwise upgrades it.
    public bool TryBuildOrUpgrade()
    {
        if (data == null || !IsUnlocked || IsMaxed) return false;

        long cost = NextCost();
        if (DuckCounter.Instance == null || !DuckCounter.Instance.SpendDucks(cost))
            return false;

        bool wasBuilt = IsBuilt;
        currentTier = wasBuilt ? currentTier + 1 : 0;
        Save();
        ApplyVisual();
        PlaySound(wasBuilt ? upgradeSound : unlockSound);
        return true;
    }

    private void ApplyVisual()
    {
        if (data == null) return;
        int vt = Mathf.Max(0, currentTier); // show base look even before built
        var frames = data.GetTier(vt).frames;
        if (spriteAnimator != null)
        {
            spriteAnimator.SetFrames(frames);
        }
        else if (spriteRenderer != null && frames != null && frames.Length > 0 && frames[0] != null)
        {
            spriteRenderer.sprite = frames[0];
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInRange = false;
    }
}
