using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Feedback "juice" centralise, sans AUCUN setup de scene : construit son propre
// canvas overlay au lancement et s'abonne aux evenements de jeu.
// - Texte flottant "+N" a chaque production manuelle, "Niveau X !" aux ameliorations.
// - Popups en haut de l'ecran (deblocage de batiment, gains hors-ligne), en file.
// - Shake leger de la camera (CameraShake2D ajoute a la volee sur Camera.main).
// - Hooks audio PlayClick()/PlayUnlock()/PlayUpgrade() : clips charges depuis
//   Resources/Audio/feedback_{click,unlock,upgrade} si presents, sinon silencieux
//   (les sons propres aux batiments restent geres par Building).
public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("FeedbackManager").AddComponent<FeedbackManager>();
    }

    // --- Reglages ---
    private const float FloatingLife = 0.9f;   // duree de vie d'un texte flottant (s)
    private const float FloatingSpeed = 90f;   // vitesse de montee (px/s)
    private const float PopupDuration = 3.5f;  // duree d'affichage d'une popup (s)
    private const int MaxFloatingTexts = 32;   // taille max du pool (E maintenue = 10 textes/s)

    private static readonly Color ProduceColor = new Color(1f, 0.88f, 0.45f); // jaune chaud
    private static readonly Color UpgradeColor = new Color(0.55f, 1f, 0.55f); // vert

    // --- UI construite au runtime ---
    private RectTransform canvasRect;
    private CanvasGroup popupGroup;
    private TMP_Text popupText;
    private readonly Queue<string> popupQueue = new Queue<string>();
    private float popupTimer;

    private class FloatingText
    {
        public RectTransform rect;
        public TMP_Text text;
        public float life;
    }
    private readonly List<FloatingText> floatingTexts = new List<FloatingText>();

    // --- Audio (hooks publics, surchargeables par code) ---
    private AudioSource audioSource;
    private float clickSoundCooldown;
    public AudioClip ClickClip { get; set; }
    public AudioClip UnlockClip { get; set; }
    public AudioClip UpgradeClip { get; set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildCanvas();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        // Clips optionnels : deposer les fichiers dans Assets/Resources/Audio/ (voir SETUP_UNITY.md).
        ClickClip = Resources.Load<AudioClip>("Audio/feedback_click");
        UnlockClip = Resources.Load<AudioClip>("Audio/feedback_unlock");
        UpgradeClip = Resources.Load<AudioClip>("Audio/feedback_upgrade");
    }

    private void OnEnable()
    {
        Building.OnAnyProduced += HandleProduced;
        Building.OnAnyTierChanged += HandleTierChanged;
        UnlockManager.OnBuildingUnlocked += HandleUnlocked;
        SaveManager.OnOfflineProgressApplied += HandleOfflineProgress;
    }

    private void OnDisable()
    {
        Building.OnAnyProduced -= HandleProduced;
        Building.OnAnyTierChanged -= HandleTierChanged;
        UnlockManager.OnBuildingUnlocked -= HandleUnlocked;
        SaveManager.OnOfflineProgressApplied -= HandleOfflineProgress;
    }

    // ====== Reactions aux evenements de jeu ======

    private void HandleProduced(Building building, long amount)
    {
        SpawnFloatingText("+" + NumberFormatter.Format(amount),
            building.transform.position + Vector3.up * 1.2f, ProduceColor);
        Shake(0.05f);
        PlayClick();
    }

    private void HandleTierChanged(Building building, int newTier, bool isNewBuild)
    {
        string label = isNewBuild ? "Construit !" : $"Niveau {newTier + 1} !";
        SpawnFloatingText(label, building.transform.position + Vector3.up * 1.6f, UpgradeColor);
        Shake(0.12f);
        PlayUpgrade();
    }

    private void HandleUnlocked(BuildingData data)
    {
        ShowPopup($"Nouveau bâtiment débloqué : {data.displayName} !");
        Shake(0.2f);
        PlayUnlock();
    }

    private void HandleOfflineProgress(long gains, double seconds)
    {
        ShowPopup($"Pendant ton absence : +{NumberFormatter.Format(gains)} canards ({FormatDuration(seconds)})");
    }

    // ====== Hooks audio publics ======

    public void PlayClick()
    {
        if (ClickClip == null || Time.unscaledTime < clickSoundCooldown) return;
        clickSoundCooldown = Time.unscaledTime + 0.05f; // anti-spam (E maintenue)
        audioSource.PlayOneShot(ClickClip, GameAudio.UiClick);
    }

    public void PlayUnlock()
    {
        if (UnlockClip != null) audioSource.PlayOneShot(UnlockClip, GameAudio.UiReward);
    }

    public void PlayUpgrade()
    {
        if (UpgradeClip != null) audioSource.PlayOneShot(UpgradeClip, GameAudio.UiReward);
    }

    // ====== Texte flottant ======

    public void SpawnFloatingText(string content, Vector3 worldPosition, Color color)
    {
        var cam = Camera.main;
        if (cam == null || canvasRect == null) return;

        Vector3 screen = cam.WorldToScreenPoint(worldPosition);
        if (screen.z < 0f) return; // derriere la camera

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);

        var entry = GetFloatingText();
        if (entry == null) return;
        entry.life = FloatingLife;
        entry.text.text = content;
        entry.text.color = color;
        entry.rect.anchoredPosition = local;
        entry.rect.gameObject.SetActive(true);
    }

    private FloatingText GetFloatingText()
    {
        // Reutilise une entree inactive ; sinon en cree une, et au-dela du plafond
        // recycle la plus proche de sa fin de vie.
        FloatingText oldest = null;
        foreach (var ft in floatingTexts)
        {
            if (!ft.rect.gameObject.activeSelf) return ft;
            if (oldest == null || ft.life < oldest.life) oldest = ft;
        }
        if (floatingTexts.Count >= MaxFloatingTexts) return oldest;

        var go = new GameObject("FloatingText", typeof(RectTransform));
        go.transform.SetParent(canvasRect, false);
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(300f, 50f);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = 32f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        var entry = new FloatingText { rect = rect, text = text };
        floatingTexts.Add(entry);
        return entry;
    }

    // ====== Popups ======

    public void ShowPopup(string message)
    {
        popupQueue.Enqueue(message);
    }

    private void Update()
    {
        UpdatePopup();
        UpdateFloatingTexts();
    }

    private void UpdatePopup()
    {
        if (popupGroup == null) return;

        if (popupTimer > 0f)
        {
            popupTimer -= Time.unscaledDeltaTime;
            // Fondu d'entree (0.25 s) et de sortie (0.4 s).
            float fadeIn = Mathf.Clamp01((PopupDuration - popupTimer) / 0.25f);
            float fadeOut = Mathf.Clamp01(popupTimer / 0.4f);
            popupGroup.alpha = Mathf.Min(fadeIn, fadeOut);
            if (popupTimer <= 0f)
                popupGroup.gameObject.SetActive(false);
        }
        else if (popupQueue.Count > 0)
        {
            popupText.text = popupQueue.Dequeue();
            popupTimer = PopupDuration;
            popupGroup.alpha = 0f;
            popupGroup.gameObject.SetActive(true);
        }
    }

    private void UpdateFloatingTexts()
    {
        foreach (var ft in floatingTexts)
        {
            if (!ft.rect.gameObject.activeSelf) continue;
            ft.life -= Time.unscaledDeltaTime;
            if (ft.life <= 0f)
            {
                ft.rect.gameObject.SetActive(false);
                continue;
            }
            ft.rect.anchoredPosition += Vector2.up * (FloatingSpeed * Time.unscaledDeltaTime);
            var c = ft.text.color;
            c.a = Mathf.Clamp01(ft.life / 0.35f); // fondu sur la fin de vie
            ft.text.color = c;
        }
    }

    // ====== Shake camera ======

    public void Shake(float intensity)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var shaker = cam.GetComponent<CameraShake2D>();
        if (shaker == null) shaker = cam.gameObject.AddComponent<CameraShake2D>();
        shaker.AddTrauma(intensity);
    }

    // ====== Construction du canvas overlay ======

    private void BuildCanvas()
    {
        var canvasGo = new GameObject("FeedbackCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // au-dessus du HUD (0) et des menus machines (50)
        // Pas de GraphicRaycaster : le feedback ne bloque jamais les clics du joueur.

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasRect = (RectTransform)canvasGo.transform;

        // Popup haut-centre, meme teinte que les panneaux des machines.
        var popupGo = new GameObject("Popup", typeof(RectTransform));
        popupGo.transform.SetParent(canvasRect, false);
        var popupRect = (RectTransform)popupGo.transform;
        popupRect.anchorMin = new Vector2(0.5f, 1f);
        popupRect.anchorMax = new Vector2(0.5f, 1f);
        popupRect.pivot = new Vector2(0.5f, 1f);
        popupRect.anchoredPosition = new Vector2(0f, -30f);
        popupRect.sizeDelta = new Vector2(760f, 80f);

        var bg = popupGo.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.08f, 0.05f, 0.88f);
        bg.raycastTarget = false;

        popupGroup = popupGo.AddComponent<CanvasGroup>();
        popupGroup.blocksRaycasts = false;
        popupGroup.interactable = false;

        var textGo = new GameObject("PopupText", typeof(RectTransform));
        textGo.transform.SetParent(popupRect, false);
        var textRect = (RectTransform)textGo.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 8f);
        textRect.offsetMax = new Vector2(-16f, -8f);

        popupText = textGo.AddComponent<TextMeshProUGUI>();
        popupText.fontStyle = FontStyles.Bold;
        popupText.alignment = TextAlignmentOptions.Center;
        popupText.raycastTarget = false;
        // Auto-dimensionnement : les messages courts restent a ~28, mais les longues
        // annonces (ex. l'arrivee du voisin) retrecissent pour tenir dans le panneau
        // au lieu de deborder et de surcharger l'affichage.
        popupText.enableAutoSizing = true;
        popupText.fontSizeMax = 28f;
        popupText.fontSizeMin = 16f;

        popupGo.SetActive(false);
    }

    private static string FormatDuration(double seconds)
    {
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours} h {t.Minutes:00} min";
        if (t.TotalMinutes >= 1) return $"{t.Minutes} min {t.Seconds:00} s";
        return $"{t.Seconds} s";
    }
}

// Shake 2D additif applique APRES les scripts de suivi de camera
// ([DefaultExecutionOrder] eleve). Sans derive : l'offset du frame precedent est
// retire seulement si la camera n'a pas ete repositionnee entre-temps.
[DefaultExecutionOrder(1000)]
public class CameraShake2D : MonoBehaviour
{
    private const float Decay = 2.2f;      // vitesse d'attenuation du tremblement
    private const float MaxOffset = 0.35f; // amplitude max (unites monde)

    private float trauma;
    private Vector3 lastOffset;
    private Vector3 lastSetPosition;
    private bool offsetApplied;

    public void AddTrauma(float amount)
    {
        trauma = Mathf.Min(0.6f, trauma + amount);
    }

    private void LateUpdate()
    {
        // Retire l'offset precedent si personne n'a bouge la camera depuis.
        if (offsetApplied && (transform.position - lastSetPosition).sqrMagnitude < 1e-10f)
            transform.position -= lastOffset;
        offsetApplied = false;

        trauma = Mathf.Max(0f, trauma - Decay * Time.unscaledDeltaTime);
        if (trauma <= 0.001f) return;

        Vector3 offset = UnityEngine.Random.insideUnitCircle * (trauma * MaxOffset);
        transform.position += offset;
        lastOffset = offset;
        lastSetPosition = transform.position;
        offsetApplied = true;
    }
}
