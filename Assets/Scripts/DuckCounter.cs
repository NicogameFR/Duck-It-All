using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Compteur global de canards (singleton persistant, DontDestroyOnLoad).
// - `long` obligatoire : le score depasse les 2 milliards (overflow int).
// - duckCount = solde depensable ; totalProduced = cumul historique (ne diminue
//   jamais) qui sert aux deblocages et a l'objectif des 8 milliards.
// - Affichage : si la scene ne fournit pas de texte (duckCountText null), le
//   compteur construit SON PROPRE canvas Screen Space - Overlay. Resultat : il
//   s'affiche de maniere fiable en build, dans toutes les scenes de jeu, sans
//   dependre d'une camera ni d'un canvas persistant fragile (fix "invisible en build").
// - Persistance : delegue a SaveSystem (PlayerPrefs). "Continuer" restaure l'etat.
public class DuckCounter : MonoBehaviour
{
    public static DuckCounter Instance { get; private set; }

    [SerializeField] private TMP_Text duckCountText;

    // Scenes ou le compteur ne doit PAS s'afficher (menu / cinematique).
    private static readonly HashSet<string> HiddenScenes = new HashSet<string> { "mainMenu", "Intro" };

    private long duckCount = 0;
    private long totalProduced = 0; // total produit (ne diminue jamais) - sert aux deblocages
    private Canvas hudCanvas;        // canvas construit a la volee (null si la scene fournit le texte)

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

        if (duckCountText == null)
            BuildHud();

        // Restaure la sauvegarde si "Continuer" a ete choisi dans le menu.
        if (SaveSystem.LoadRequested && SaveSystem.TryLoadDucks(out long c, out long t))
        {
            duckCount = c;
            totalProduced = t;
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyVisibility(SceneManager.GetActiveScene().name);
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Retour au menu = fin de la session : on libere le singleton pour qu'une
        // future "Nouvelle partie" / "Continuer" reparte d'un etat propre (recharge disque).
        if (scene.name == "mainMenu")
        {
            Destroy(gameObject);
            return;
        }
        ApplyVisibility(scene.name);
    }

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
        Persist();
    }

    // Renvoie true si la depense a reussi (assez de canards), false sinon.
    public bool SpendDucks(long amount)
    {
        if (duckCount < amount)
            return false;

        duckCount -= amount;
        UpdateUI();
        Persist();
        return true;
    }

    // Verifie qu'on a assez de canards sans rien depenser.
    public bool CanAfford(long amount) => duckCount >= amount;

    public long GetCount() => duckCount;

    private void Persist() => SaveSystem.SaveDucks(duckCount, totalProduced);

    private void OnApplicationPause(bool paused) { if (paused) SaveSystem.Flush(); }
    private void OnApplicationQuit() => SaveSystem.Flush();

    private void UpdateUI()
    {
        if (duckCountText != null)
            duckCountText.text = $"Ducks: {duckCount:N0}";
    }

    // Construit un HUD autonome (canvas Overlay + panneau + texte) en haut a gauche.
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

        // Panneau sombre.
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

        // Texte.
        var textGo = new GameObject("DuckCountText", typeof(RectTransform));
        var textRect = (RectTransform)textGo.transform;
        textRect.SetParent(panelRect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 6f);
        textRect.offsetMax = new Vector2(-14f, -6f);

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 32f;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        duckCountText = tmp;
    }
}
