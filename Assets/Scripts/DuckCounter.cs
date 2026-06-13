using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Compteur global de canards (singleton persistant, DontDestroyOnLoad).
// - `long` obligatoire : le score depasse les 2 milliards (overflow int).
// - duckCount = solde depensable ; totalProduced = cumul historique (ne diminue
//   jamais) qui sert aux deblocages et a l'objectif des 8 milliards.
// - Evenements statiques : decouplent l'UI et les systemes (SaveManager JSON,
//   deblocages) du cycle de vie de l'instance. La persistance est geree par
//   SaveManager (pas ici).
// - Affichage : normalement via le prefab DuckCounterHUD (canvas Overlay). En
//   filet de securite, si aucun texte n'est cable (duckCountText null), le
//   compteur construit son propre canvas Overlay -> reste visible en build.
public class DuckCounter : MonoBehaviour
{
    public static DuckCounter Instance { get; private set; }

    // Notifie chaque changement du solde depensable (UI, boutons d'achat).
    public static event Action<long> OnDuckCountChanged;
    // Notifie chaque changement du total produit (deblocages, barre de progression).
    public static event Action<long> OnTotalProducedChanged;
    // Emis quand l'instance persistante est prete (la sauvegarde s'y abonne pour restaurer l'etat).
    public static event Action<DuckCounter> OnInstanceReady;

    [SerializeField] private TMP_Text duckCountText;

    // Scenes ou le compteur de secours ne doit PAS s'afficher (menu / cinematique).
    private static readonly HashSet<string> HiddenScenes = new HashSet<string> { "mainMenu", "Intro" };

    private long duckCount = 0;
    private long totalProduced = 0; // total produit (ne diminue jamais) - sert aux deblocages
    private Canvas hudCanvas;        // canvas de secours construit a la volee (null si la scene fournit le texte)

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

        // Filet de securite : si la scene ne cable aucun texte, on construit un HUD
        // Overlay autonome -> le compteur reste visible en build, sans dependance camera.
        if (duckCountText == null)
            BuildHud();

        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyVisibility(SceneManager.GetActiveScene().name);
        UpdateUI();
        OnInstanceReady?.Invoke(this); // SaveManager restaure l'etat ici
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyVisibility(scene.name);

    private void ApplyVisibility(string sceneName)
    {
        if (hudCanvas != null)
            hudCanvas.enabled = !HiddenScenes.Contains(sceneName);
    }

    public void AddDucks(long amount)
    {
        if (amount <= 0) return;
        duckCount += amount;
        totalProduced += amount;
        UpdateUI();
        OnDuckCountChanged?.Invoke(duckCount);
        OnTotalProducedChanged?.Invoke(totalProduced);
    }

    // Renvoie true si la depense a reussi (assez de canards), false sinon.
    public bool SpendDucks(long amount)
    {
        if (duckCount < amount)
            return false;

        duckCount -= amount;
        UpdateUI();
        OnDuckCountChanged?.Invoke(duckCount);
        return true;
    }

    // Verifie qu'on a assez de canards sans rien depenser.
    public bool CanAfford(long amount) => duckCount >= amount;

    public long GetCount() => duckCount;

    // Ecrase l'etat sans passer par AddDucks : utilise par la sauvegarde (restauration)
    // et le reset. Notifie l'UI/les systemes, sans declencher de feedback de gain.
    public void SetState(long count, long total)
    {
        duckCount = Math.Max(0L, count);
        totalProduced = Math.Max(0L, total);
        UpdateUI();
        OnDuckCountChanged?.Invoke(duckCount);
        OnTotalProducedChanged?.Invoke(totalProduced);
    }

    private void UpdateUI()
    {
        if (duckCountText != null)
            duckCountText.text = $"Ducks : {NumberFormatter.Format(duckCount)}";
    }

    // Construit un HUD de secours (canvas Overlay + panneau + texte) en haut a gauche.
    private void BuildHud()
    {
        var canvasGo = new GameObject("DuckCounterCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);

        hudCanvas = canvasGo.GetComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay; // aucune dependance camera -> visible en build
        hudCanvas.sortingOrder = 100;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var panelGo = new GameObject("Panel", typeof(RectTransform));
        var panelRect = (RectTransform)panelGo.transform;
        panelRect.SetParent(canvasGo.transform, false);
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(20f, -20f);
        panelRect.sizeDelta = new Vector2(300f, 62f);
        var panelImg = panelGo.AddComponent<Image>();
        panelImg.color = new Color(0.1f, 0.08f, 0.05f, 0.85f);
        panelImg.raycastTarget = false;

        var textGo = new GameObject("DuckCountText", typeof(RectTransform));
        var textRect = (RectTransform)textGo.transform;
        textRect.SetParent(panelRect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 6f);
        textRect.offsetMax = new Vector2(-14f, -6f);

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;          // une seule ligne
        tmp.enableAutoSizing = true;             // retrecit pour tenir dans le panneau
        tmp.fontSizeMin = 12f;
        tmp.fontSizeMax = 32f;
        duckCountText = tmp;
    }
}
