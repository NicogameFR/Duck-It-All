using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Canard dore : pendant la partie, un canard dore apparait ALEATOIREMENT dans une ZONE
// PARAMETRABLE de la map Ferme. Le joueur a un temps limite (60 s par defaut) pour le
// trouver et le ramasser (au contact OU en cliquant dessus). Le ramasser accorde un
// montant FIXE de canards qui depend de l'avancement du joueur (% du total produit,
// avec un plancher).
//
// A POSER DANS LA SCENE FERME : place ce composant sur un GameObject vide ; sa position
// est le CENTRE de la zone d'apparition. Regle la taille de la zone dans l'Inspector
// (rectangle visible en jaune dans la vue Scene). Le visuel du canard est un placeholder
// dore genere en code tant qu'aucun sprite n'est fourni.
public class GoldDuckSpawner : MonoBehaviour
{
    [Header("Zone d'apparition (rectangle centre sur cet objet)")]
    [Tooltip("Largeur (X) et hauteur (Y) de la zone, en unites monde.")]
    public Vector2 spawnAreaSize = new Vector2(12f, 8f);
    [Tooltip("Decalage du centre de la zone par rapport a la position de cet objet.")]
    public Vector2 spawnAreaOffset = Vector2.zero;

    [Header("Apparition")]
    [Tooltip("Le canard n'apparait que lorsque cette scene est active.")]
    public string spawnSceneName = "Ferme";
    [Tooltip("Delai (s) avant la toute premiere apparition.")]
    public float firstDelayMin = 20f;
    public float firstDelayMax = 45f;
    [Tooltip("Delai (s) entre deux apparitions (apres ramassage ou envol).")]
    public float respawnMin = 60f;
    public float respawnMax = 120f;
    [Tooltip("Temps (s) laisse au joueur pour trouver et attraper le canard.")]
    public float findTime = 60f;

    [Header("Recompense (selon l'avancement du joueur)")]
    [Tooltip("Montant minimum garanti, meme en debut de partie.")]
    public long minReward = 10000;
    [Tooltip("Part du total produit accordee en plus (0.02 = 2 %).")]
    [Range(0f, 1f)] public float percentOfTotalProduced = 0.02f;

    [Header("Visuel du canard")]
    [Tooltip("Sprite du canard dore. Si vide, un placeholder dore est genere en code.")]
    public Sprite duckSprite;
    public float duckScale = 1f;
    public string sortingLayer = "Entities";
    public int sortingOrder = 100;
    [Tooltip("Rayon de ramassage au contact / a la souris (unites monde).")]
    public float pickupRadius = 0.8f;

    private float timer;
    private GameObject currentDuck;
    private GoldDuck currentDuckScript;
    private Sprite generatedSprite;

    // Banniere de compte a rebours construite au runtime.
    private CanvasGroup countdownGroup;
    private TMP_Text countdownText;

    private void Start()
    {
        timer = UnityEngine.Random.Range(firstDelayMin, firstDelayMax);
        BuildCountdownBanner();
    }

    private void Update()
    {
        // N'agit que dans la scene cible (securite si le composant survit a un changement de scene).
        if (SceneManager.GetActiveScene().name != spawnSceneName)
        {
            if (countdownGroup != null) countdownGroup.alpha = 0f;
            return;
        }

        // Tant qu'un canard est present, on affiche le compte a rebours et on attend.
        if (currentDuck != null)
        {
            UpdateCountdown();
            return;
        }

        if (countdownGroup != null) countdownGroup.alpha = 0f;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            // On n'apparait que si aucune autre animation d'ambiance n'occupe l'ecran
            // (ex : evenement en cours) ; sinon on retente dans quelques secondes.
            if (AmbientActivity.CanStart())
            {
                SpawnDuck();
                timer = UnityEngine.Random.Range(respawnMin, respawnMax);
            }
            else
            {
                timer = UnityEngine.Random.Range(5f, 9f);
            }
        }
    }

    // Met a jour la banniere "Canard dore : Xs" (rouge dans les 10 dernieres secondes).
    private void UpdateCountdown()
    {
        if (countdownGroup == null || countdownText == null || currentDuckScript == null) return;
        countdownGroup.alpha = 1f;
        int left = Mathf.CeilToInt(currentDuckScript.TimeLeft);
        countdownText.text = $"Canard doré à trouver : {left} s";
        countdownText.color = left <= 10
            ? new Color(1f, 0.5f, 0.4f)
            : new Color(1f, 0.85f, 0.2f);
    }

    private void SpawnDuck()
    {
        Vector3 pos = RandomPointInArea();

        var go = new GameObject("GoldDuck");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * Mathf.Max(0.01f, duckScale);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = duckSprite != null ? duckSprite : (generatedSprite ??= MakePlaceholderSprite());
        if (!string.IsNullOrEmpty(sortingLayer)) sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = Mathf.Max(0.1f, pickupRadius);

        var duck = go.AddComponent<GoldDuck>();
        duck.Configure(findTime, minReward, percentOfTotalProduced);

        currentDuck = go;
        currentDuckScript = duck;
        AmbientActivity.NotifyStarted(); // libere par GoldDuck.OnDestroy

        if (FeedbackManager.Instance != null)
        {
            FeedbackManager.Instance.ShowPopup("Un canard doré est apparu sur la ferme ! Trouve-le avant qu'il s'envole !");
            FeedbackManager.Instance.SpawnFloatingText("Canard doré !", pos + Vector3.up * 0.9f,
                new Color(1f, 0.85f, 0.2f));
        }
    }

    private Vector3 RandomPointInArea()
    {
        Vector2 center = (Vector2)transform.position + spawnAreaOffset;
        float x = center.x + UnityEngine.Random.Range(-spawnAreaSize.x * 0.5f, spawnAreaSize.x * 0.5f);
        float y = center.y + UnityEngine.Random.Range(-spawnAreaSize.y * 0.5f, spawnAreaSize.y * 0.5f);
        return new Vector3(x, y, 0f);
    }

    // Placeholder : cercle dore a contour sombre, genere en code (PPU 16 -> ~1.5 unite).
    private static Sprite MakePlaceholderSprite()
    {
        const int size = 24;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var gold = new Color(1f, 0.85f, 0.2f, 1f);
        var dark = new Color(0.2f, 0.12f, 0f, 1f);
        var center = new Vector2(size / 2f, size / 2f);
        float r = size * 0.46f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                Color c = d > r ? Color.clear : (d > r - 2f ? dark : gold);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }

    // Construit la banniere de compte a rebours (haut de l'ecran, sous la zone d'evenements).
    private void BuildCountdownBanner()
    {
        var canvasGo = new GameObject("GoldDuckCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 460; // au-dessus du HUD, proche de la banniere d'evenements (450)
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var bannerGo = new GameObject("GoldDuckBanner", typeof(RectTransform));
        var rect = (RectTransform)bannerGo.transform;
        rect.SetParent(canvasGo.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -182f); // sous la banniere d'evenements
        rect.sizeDelta = new Vector2(440f, 50f);
        var bg = bannerGo.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.08f, 0.05f, 0.9f);
        bg.raycastTarget = false;
        countdownGroup = bannerGo.AddComponent<CanvasGroup>();
        countdownGroup.alpha = 0f;
        countdownGroup.blocksRaycasts = false;
        countdownGroup.interactable = false;

        var textGo = new GameObject("Text", typeof(RectTransform));
        var tr = (RectTransform)textGo.transform;
        tr.SetParent(rect, false);
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(16f, 5f);
        tr.offsetMax = new Vector2(-16f, -5f);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 24f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 12f;
        tmp.fontSizeMax = 24f;
        countdownText = tmp;
    }

    // Dessine la zone d'apparition dans la vue Scene pour la regler facilement.
    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.position + (Vector3)spawnAreaOffset;
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.25f);
        Gizmos.DrawCube(center, new Vector3(spawnAreaSize.x, spawnAreaSize.y, 0.01f));
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(center, new Vector3(spawnAreaSize.x, spawnAreaSize.y, 0.01f));
    }
}

// Le canard dore pose sur la map : leger flottement, ramassage au contact du joueur OU
// au clic, disparition apres le delai imparti (il s'envole). Le bonus est calcule AU
// MOMENT du ramassage, donc selon l'avancement courant.
[RequireComponent(typeof(Collider2D))]
public class GoldDuck : MonoBehaviour
{
    private float lifetime = 60f;
    private long minReward = 10000;
    private float percentOfTotal = 0.02f;

    private Vector3 basePos;
    private float age;
    private bool taken;

    // Temps restant (s) avant que le canard ne s'envole - lu par la banniere de compte a rebours.
    public float TimeLeft => Mathf.Max(0f, lifetime - age);

    public void Configure(float lifetime, long minReward, float percentOfTotal)
    {
        this.lifetime = Mathf.Max(1f, lifetime);
        this.minReward = Math.Max(0L, minReward);
        this.percentOfTotal = Mathf.Max(0f, percentOfTotal);
    }

    private void Start() => basePos = transform.position;

    // Toujours appele (ramassage, envol, changement de scene) -> libere l'arbitre d'ambiance.
    private void OnDestroy() => AmbientActivity.NotifyEnded();

    private void Update()
    {
        age += Time.deltaTime;
        // Flottement vertical + leger battement d'echelle pour attirer l'oeil.
        transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.15f);

        if (age >= lifetime)
        {
            // Il s'envole sans avoir ete attrape.
            if (FeedbackManager.Instance != null)
                FeedbackManager.Instance.SpawnFloatingText("Envolé...", transform.position + Vector3.up * 0.6f,
                    new Color(0.8f, 0.75f, 0.6f));
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) Collect();
    }

    private void OnMouseDown() => Collect();

    private void Collect()
    {
        if (taken) return;
        taken = true;

        long bonus = ComputeBonus();
        if (DuckCounter.Instance != null)
            DuckCounter.Instance.AddDucks(bonus);

        var fb = FeedbackManager.Instance;
        if (fb != null)
        {
            // Pas de popup pour le ramassage (on allege l'affichage) : juste le gain
            // en texte flottant + un petit shake.
            fb.SpawnFloatingText($"+{NumberFormatter.Format(bonus)}", transform.position + Vector3.up * 0.5f,
                new Color(1f, 0.85f, 0.2f));
            fb.Shake(0.25f);
        }
        Destroy(gameObject);
    }

    // Montant fixe fonction de l'avancement : % du total produit, plancher = minReward.
    private long ComputeBonus()
    {
        long total = DuckCounter.Instance != null ? DuckCounter.Instance.TotalProduced : 0;
        long scaled = (long)(total * percentOfTotal);
        return Math.Max(minReward, scaled);
    }
}
