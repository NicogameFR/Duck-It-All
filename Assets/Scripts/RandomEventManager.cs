using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Evenements aleatoires "sur la ferme" : des situations fictives (meteo, ruee au
// saloon, sieste des canards, coyote...) modifient TEMPORAIREMENT la production
// globale (bonus ou malus). Auto-bootstrappe au lancement : rien a placer dans
// les scenes. Annonce chaque evenement via FeedbackManager (popup) + une banniere
// a l'ecran avec compte a rebours, et expose un multiplicateur lu par la production
// (Building / BuildingManager / HUD).
public class RandomEventManager : MonoBehaviour
{
    public static RandomEventManager Instance { get; private set; }

    public static event Action<FarmEvent> OnEventStarted;
    public static event Action OnEventEnded;

    [Serializable]
    public struct FarmEvent
    {
        public string label;     // texte annonce
        public float multiplier; // facteur de production (>1 bonus, <1 malus)
        public float duration;   // duree (s)
        public bool good;        // couleur du feedback (vert / rouge)
    }

    // Catalogue d'evenements fictifs (ferme texane). Plus de bonus que de malus.
    private static readonly FarmEvent[] Catalog =
    {
        new FarmEvent { label = "Pluie bienfaisante : les canards adorent ! (x2)",   multiplier = 2f,   duration = 25f, good = true },
        new FarmEvent { label = "Ruée vers le canard au saloon ! (x3)",              multiplier = 3f,   duration = 15f, good = true },
        new FarmEvent { label = "Les canards sont en pleine forme ! (x1.5)",         multiplier = 1.5f, duration = 30f, good = true },
        new FarmEvent { label = "Festival du canard en ville ! (x2.5)",              multiplier = 2.5f, duration = 20f, good = true },
        new FarmEvent { label = "Fièvre de la plume : ponte en folie ! (x1.8)",      multiplier = 1.8f, duration = 25f, good = true },
        new FarmEvent { label = "Soleil radieux sur le Texas (x1.4)",                multiplier = 1.4f, duration = 30f, good = true },
        new FarmEvent { label = "Tempête de sable texane... (x0.5)",                 multiplier = 0.5f, duration = 18f, good = false },
        new FarmEvent { label = "Sieste générale des canards... (x0.3)",             multiplier = 0.3f, duration = 15f, good = false },
        new FarmEvent { label = "Un coyote rôde près de la ferme... (x0.7)",         multiplier = 0.7f, duration = 18f, good = false },
    };

    // Intervalles (s).
    private const float FirstDelayMin = 30f, FirstDelayMax = 60f;
    private const float BetweenMin = 45f, BetweenMax = 90f;

    private static readonly Color GoodColor = new Color(0.55f, 1f, 0.55f);
    private static readonly Color BadColor = new Color(1f, 0.55f, 0.45f);

    public float ProductionMultiplier { get; private set; } = 1f;
    public bool HasActiveEvent { get; private set; }
    public string ActiveLabel { get; private set; }
    public float ActiveTimeLeft { get; private set; }

    // Facteur lu par la production (1 si aucun evenement / pas d'instance).
    public static float ProductionFactor => Instance != null ? Instance.ProductionMultiplier : 1f;

    // Applique le facteur a une quantite produite. Jamais 0 quand on produit
    // (un malus ralentit, mais ne stoppe pas completement).
    public static long Apply(long baseAmount)
    {
        if (baseAmount <= 0) return baseAmount;
        float f = ProductionFactor;
        if (f > 0.999f && f < 1.001f) return baseAmount;
        long r = (long)(baseAmount * f);
        return r < 1 ? 1 : r;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("RandomEventManager").AddComponent<RandomEventManager>();
    }

    private float timer;       // compte a rebours (vers le prochain evenement, ou fin de l'evenement courant)
    private bool activeGood;

    // Banniere construite au runtime.
    private CanvasGroup bannerGroup;
    private TMP_Text bannerText;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        timer = UnityEngine.Random.Range(FirstDelayMin, FirstDelayMax);
        BuildBanner();
    }

    private void Update()
    {
        // Les evenements ne tournent que pendant le jeu (pas dans le menu / l'intro).
        if (!IsGameplayScene())
        {
            if (bannerGroup != null) bannerGroup.alpha = 0f;
            return;
        }

        timer -= Time.unscaledDeltaTime;

        if (HasActiveEvent)
        {
            ActiveTimeLeft = Mathf.Max(0f, timer);
            UpdateBanner();
            if (timer <= 0f) EndEvent();
        }
        else if (timer <= 0f)
        {
            StartRandomEvent();
        }
    }

    private static bool IsGameplayScene()
    {
        string s = SceneManager.GetActiveScene().name;
        return s != "mainMenu" && s != "Intro";
    }

    private void StartRandomEvent()
    {
        // Une autre animation d'ambiance occupe deja l'ecran (ex : canard dore) :
        // on patiente quelques secondes pour ne pas tout empiler d'un coup.
        if (!AmbientActivity.CanStart())
        {
            timer = UnityEngine.Random.Range(5f, 10f);
            return;
        }

        var ev = Catalog[UnityEngine.Random.Range(0, Catalog.Length)];
        ProductionMultiplier = ev.multiplier;
        HasActiveEvent = true;
        activeGood = ev.good;
        ActiveLabel = ev.label;
        timer = ev.duration;
        ActiveTimeLeft = ev.duration;

        if (FeedbackManager.Instance != null)
        {
            //FeedbackManager.Instance.ShowPopup(ev.label);
            SpawnMapMarker(ev); // fait "apparaitre" l'evenement sur la map, pres d'une machine
        }
        UpdateBanner();
        AmbientActivity.NotifyStarted();
        OnEventStarted?.Invoke(ev);
    }

    private void EndEvent()
    {
        ProductionMultiplier = 1f;
        HasActiveEvent = false;
        ActiveLabel = null;
        ActiveTimeLeft = 0f;
        timer = UnityEngine.Random.Range(BetweenMin, BetweenMax);

        if (bannerGroup != null) bannerGroup.alpha = 0f;
        AmbientActivity.NotifyEnded();
        OnEventEnded?.Invoke();
    }

    // Fait vivre l'evenement "sur la map" : un texte flottant pres d'une machine au hasard.
    private void SpawnMapMarker(FarmEvent ev)
    {
        if (FeedbackManager.Instance == null || Building.Actives.Count == 0) return;
        var b = Building.Actives[UnityEngine.Random.Range(0, Building.Actives.Count)];
        if (b == null) return;
        string tag = ev.good ? "Evenement : +Production !" : "Evenement : -Production";
        FeedbackManager.Instance.SpawnFloatingText(tag, b.transform.position + Vector3.up * 1.8f,
            ev.good ? GoodColor : BadColor);
    }

    // ====== Banniere (construite au runtime) ======

    private void UpdateBanner()
    {
        if (bannerGroup == null || bannerText == null) return;
        bannerGroup.alpha = HasActiveEvent ? 1f : 0f;
        if (!HasActiveEvent) return;
        bannerText.color = activeGood ? GoodColor : BadColor;
        bannerText.text = $"{ActiveLabel}   -   {Mathf.CeilToInt(ActiveTimeLeft)} s";
    }

    private void BuildBanner()
    {
        var canvasGo = new GameObject("EventBannerCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 450; // au-dessus du HUD (30), sous le feedback (500)
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var bannerGo = new GameObject("EventBanner", typeof(RectTransform));
        var bannerRect = (RectTransform)bannerGo.transform;
        bannerRect.SetParent(canvasGo.transform, false);
        bannerRect.anchorMin = new Vector2(0.5f, 1f);
        bannerRect.anchorMax = new Vector2(0.5f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = new Vector2(0f, -120f); // sous la zone des popups
        bannerRect.sizeDelta = new Vector2(700f, 54f);
        var bg = bannerGo.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.08f, 0.05f, 0.9f);
        bg.raycastTarget = false;
        bannerGroup = bannerGo.AddComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;
        bannerGroup.interactable = false;
        bannerGroup.alpha = 0f;

        var textGo = new GameObject("Text", typeof(RectTransform));
        var tr = (RectTransform)textGo.transform;
        tr.SetParent(bannerRect, false);
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(18f, 6f);
        tr.offsetMax = new Vector2(-18f, -6f);
        bannerText = textGo.AddComponent<TextMeshProUGUI>();
        bannerText.fontSize = 24f;
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.raycastTarget = false;
        bannerText.enableWordWrapping = false;
        bannerText.enableAutoSizing = true;
        bannerText.fontSizeMin = 12f;
        bannerText.fontSizeMax = 24f;
    }
}
