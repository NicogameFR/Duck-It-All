using System;
using System.Collections.Generic;
using UnityEngine;

// Une machine de production posee dans une scene.
// - Manual (Quack-O-Matic) : produit via ClickController (clic souris / touche E).
// - Idle : produit en continu via BuildingManager, meme hors-scene.
// Le batiment n'a AUCUN code d'input : il expose ProduceManual() et des evenements
// statiques que le feedback et l'UI consomment.
[RequireComponent(typeof(AudioSource))]
public class Building : MonoBehaviour
{
    // Registre des batiments presents dans la scene (utilise par ClickController).
    public static readonly List<Building> Actives = new List<Building>();

    // (batiment, quantite) a chaque production manuelle -> texte flottant "+N", son, shake.
    public static event Action<Building, long> OnAnyProduced;
    // (batiment, nouveau palier, premiere construction ?) apres un achat reussi.
    public static event Action<Building, int, bool> OnAnyTierChanged;

    [Header("Donnees")]
    [SerializeField] private BuildingData data;

    [Header("Interaction")]
    [SerializeField] private bool clickToProduce = true; // autorise la production au clic souris

    [Header("Visuel")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SpriteAnimator spriteAnimator;

    [Header("Sons")]
    [SerializeField] private AudioClip produceSound;
    [SerializeField] private AudioClip upgradeSound;
    [SerializeField] private AudioClip unlockSound;

    private AudioSource audioSource;
    private int currentTier = -1; // -1 = pas encore construit
    private bool playerInRange;

    public BuildingData Data => data;
    public int CurrentTier => currentTier;
    public bool IsPlayerInRange => playerInRange;
    public bool IsBuilt => currentTier >= 0;
    public bool IsMaxed => data != null && currentTier >= data.MaxTier;
    public bool IsUnlocked => data == null || TotalProduced() >= data.unlockThreshold;
    public bool IsManual => data != null && data.type == BuildingType.Manual;
    public bool ClickToProduce => clickToProduce;

    private long TotalProduced()
        => DuckCounter.Instance != null ? DuckCounter.Instance.TotalProduced : 0;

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

    private void OnEnable()
    {
        if (!Actives.Contains(this)) Actives.Add(this);
    }

    private void OnDisable()
    {
        Actives.Remove(this);
    }

    private void Start()
    {
        BuildingManager.EnsureExists();
        LoadState();
        RegisterIdleProduction();   // declare sa production au manager
        ApplyVisual();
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
            // Auto-construit les batiments gratuits et debloques des le depart (Quack-O-Matic).
            currentTier = (data.unlockThreshold <= 0 && data.GetTier(0).upgradeCost <= 0) ? 0 : -1;
            Save();
        }
    }

    private void Save()
    {
        if (data != null && BuildingManager.Instance != null)
            BuildingManager.Instance.SetTier(data.buildingId, currentTier);
    }

    // Transmet la production/seconde idle au manager (0 si manuel ou pas construit).
    private void RegisterIdleProduction()
    {
        if (data == null || BuildingManager.Instance == null) return;
        long prod = (data.type == BuildingType.Idle && IsBuilt) ? CurrentProduction() : 0;
        BuildingManager.Instance.SetIdleProduction(data.buildingId, prod);
    }

    // Production manuelle declenchee par ClickController (clic souris ou touche E).
    // Le multiplicateur global de clic est applique par l'appelant.
    public void ProduceManual(long multiplier = 1)
    {
        if (!IsManual || !IsBuilt) return;

        long amount = CurrentProduction() * Math.Max(1L, multiplier);
        if (amount <= 0) return;
        amount = RandomEventManager.Apply(amount);    // evenements aleatoires (bonus/malus temporaires)
        amount = LootManager.ApplyProduction(amount); // bonus permanents des trophees (lootbox)
        amount = NeighborEvent.Apply(amount);         // malus du voisin moqueur (tant qu'il est la)

        if (DuckCounter.Instance != null)
            DuckCounter.Instance.AddDucks(amount);
        PlaySound(produceSound, GameAudio.BuildingProduce);
        OnAnyProduced?.Invoke(this, amount);
    }

    public bool TryBuildOrUpgrade()
    {
        if (data == null || !IsUnlocked || IsMaxed) return false;

        long cost = NextCost();
        if (DuckCounter.Instance == null || !DuckCounter.Instance.SpendDucks(cost))
            return false;

        bool wasBuilt = IsBuilt;
        currentTier = wasBuilt ? currentTier + 1 : 0;
        Save();
        RegisterIdleProduction();   // met a jour la production apres amelioration
        ApplyVisual();
        PlaySound(wasBuilt ? upgradeSound : unlockSound, GameAudio.BuildingUpgrade);
        OnAnyTierChanged?.Invoke(this, currentTier, !wasBuilt);
        return true;
    }

    private void ApplyVisual()
    {
        if (data == null) return;
        int vt = Mathf.Max(0, currentTier);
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

    private void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, volume);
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
