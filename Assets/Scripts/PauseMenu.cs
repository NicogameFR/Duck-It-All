using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// Menu de pause : s'ouvre/se ferme avec Echap dans les scenes de jeu.
// Aucune scene a configurer : comme TutorialOverlay, il se construit tout seul
// au runtime (Canvas + panneau + boutons) et s'attache automatiquement.
public class PauseMenu : MonoBehaviour
{
    // Scenes ou la pause NE doit PAS s'activer (menu principal, intro narrative).
    private static readonly HashSet<string> NoPauseScenes =
        new HashSet<string> { "mainMenu", "Intro" };

    [Header("Sounds")]
    [SerializeField] private AudioClip pauseSound;
    [SerializeField] private AudioClip clickSound;
    private AudioSource audioSource;

    private GameObject pauseMenuPanel;   // construit au runtime
    private bool isPaused = false;

    // --- Auto-bootstrap : cree un PauseMenu a chaque chargement de scene de jeu ---
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SpawnFor(SceneManager.GetActiveScene());
        SceneManager.sceneLoaded += (scene, mode) => SpawnFor(scene);
    }

    private static void SpawnFor(Scene scene)
    {
        if (NoPauseScenes.Contains(scene.name)) return;
        if (FindObjectOfType<PauseMenu>() != null) return; // evite les doublons
        new GameObject("PauseMenu").AddComponent<PauseMenu>();
    }

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        Build();
        pauseMenuPanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        pauseMenuPanel.SetActive(true);
        Time.timeScale = 0f;
        isPaused = true;
        if (audioSource != null && pauseSound != null)
            audioSource.PlayOneShot(pauseSound);
    }

    public void Resume()
    {
        PlayClick();
        pauseMenuPanel.SetActive(false);
        Time.timeScale = 1f;
        isPaused = false;
    }

    public void GoToMainMenu()
    {
        PlayClick();
        Time.timeScale = 1f;
        StartCoroutine(LoadMenuDelayed());
    }

    public void QuitGame()
    {
        PlayClick();
        StartCoroutine(QuitDelayed());
    }

    // Securite : ne jamais laisser le jeu gele si l'objet est detruit en pause.
    private void OnDestroy()
    {
        if (isPaused) Time.timeScale = 1f;
    }

    private void PlayClick()
    {
        if (audioSource != null && clickSound != null)
            audioSource.PlayOneShot(clickSound);
    }

    private IEnumerator LoadMenuDelayed()
    {
        // WaitForSecondsRealtime car timeScale peut etre a 0.
        yield return new WaitForSecondsRealtime(0.3f);
        SceneManager.LoadScene("mainMenu");
    }

    private IEnumerator QuitDelayed()
    {
        yield return new WaitForSecondsRealtime(0.3f);
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ---------------------------------------------------------------------
    //  Construction de l'UI au runtime (meme approche que TutorialOverlay)
    // ---------------------------------------------------------------------
    private void Build()
    {
        // Les boutons uGUI ont besoin d'un EventSystem.
        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGo = new GameObject("PauseCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900; // au-dessus du jeu, sous le tutoriel (1000)
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        pauseMenuPanel = canvasGo;

        // Fond assombri plein ecran (bloque les clics derriere).
        var dim = NewUI("Dim", canvasGo.transform);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        // Panneau central.
        var panel = NewUI("Panel", dim);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(720f, 620f);
        panel.anchoredPosition = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.05f, 0.98f);

        // Titre.
        var title = NewText("Title", panel, "Pause", 60f, FontStyles.Bold, TextAlignmentOptions.Center);
        title.anchorMin = new Vector2(0f, 1f);
        title.anchorMax = new Vector2(1f, 1f);
        title.pivot = new Vector2(0.5f, 1f);
        title.anchoredPosition = new Vector2(0f, -40f);
        title.sizeDelta = new Vector2(-60f, 100f);

        // Boutons empiles.
        AddButton(panel, "Reprendre", new Vector2(0f, 90f), Resume,
            new Color(0.76f, 0.49f, 0.08f, 1f));
        AddButton(panel, "Menu principal", new Vector2(0f, -10f), GoToMainMenu,
            new Color(0.40f, 0.32f, 0.16f, 1f));
        AddButton(panel, "Quitter le jeu", new Vector2(0f, -110f), QuitGame,
            new Color(0.45f, 0.16f, 0.12f, 1f));
    }

    // ---- Petits helpers de construction UI ----

    private void AddButton(Transform parent, string label, Vector2 pos,
        UnityEngine.Events.UnityAction onClick, Color color)
    {
        var btn = NewUI(label + "Button", parent);
        btn.anchorMin = btn.anchorMax = new Vector2(0.5f, 0.5f);
        btn.pivot = new Vector2(0.5f, 0.5f);
        btn.sizeDelta = new Vector2(440f, 84f);
        btn.anchoredPosition = pos;
        var btnImg = btn.gameObject.AddComponent<Image>();
        btnImg.color = color;
        var button = btn.gameObject.AddComponent<Button>();
        button.targetGraphic = btnImg;
        button.onClick.AddListener(onClick);
        var txt = NewText("Label", btn, label, 32f, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(txt);
    }

    private static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static RectTransform NewText(string name, Transform parent, string text,
        float size, FontStyles style, TextAlignmentOptions align)
    {
        var rt = NewUI(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = true;
        return rt;
    }
}
