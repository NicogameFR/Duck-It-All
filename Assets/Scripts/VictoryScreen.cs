using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using TMPro;

// Ecran de fin : se declenche quand le COMPTEUR AFFICHE (solde de canards) atteint
// l'objectif des 8 milliards. S'affiche une seule fois (memorise via PlayerPrefs ;
// "Nouvelle partie" le rearme). Auto-bootstrappe : rien a poser dans les scenes.
public class VictoryScreen : MonoBehaviour
{
    public const string SeenKey = "duck_victory_seen";
    private const long Goal = 8_000_000_000L;

    private static bool sessionShown;
    private bool built;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        new GameObject("VictoryScreen").AddComponent<VictoryScreen>();
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        // On suit le solde AFFICHE par le HUD ("Ducks : ..."), pas le total produit.
        DuckCounter.OnDuckCountChanged += HandleCount;
    }

    private void OnDestroy()
    {
        DuckCounter.OnDuckCountChanged -= HandleCount;
    }

    private void HandleCount(long count)
    {
        if (built || sessionShown) return;
        if (count < Goal) return;
        if (PlayerPrefs.GetInt(SeenKey, 0) == 1) return;

        sessionShown = true;
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.Save();
        Build(count);
    }

    private void Build(long count)
    {
        built = true;

        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGo = new GameObject("VictoryCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000; // au-dessus de tout
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var dim = NewUI("Dim", canvasGo.transform);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);

        var panel = NewUI("Panel", dim);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1000f, 620f);
        panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.04f, 0.99f);

        var title = NewText("Title", panel, "VICTOIRE !", 78f, FontStyles.Bold, TextAlignmentOptions.Center);
        title.anchorMin = new Vector2(0f, 1f);
        title.anchorMax = new Vector2(1f, 1f);
        title.pivot = new Vector2(0.5f, 1f);
        title.anchoredPosition = new Vector2(0f, -34f);
        title.sizeDelta = new Vector2(-60f, 120f);
        title.GetComponent<TMP_Text>().color = new Color(1f, 0.82f, 0.25f);

        string body =
            "<b>8 milliards de canards !</b>\n\n" +
            "James Ducker règne désormais sur tout le Texas.\n" +
            "La plus grande ferme de canards de l'histoire est la tienne.\n\n" +
            $"<size=80%>Canards accumulés : {NumberFormatter.Format(count)}</size>";
        var b = NewText("Body", panel, body, 30f, FontStyles.Normal, TextAlignmentOptions.Center);
        b.anchorMin = Vector2.zero;
        b.anchorMax = Vector2.one;
        b.pivot = new Vector2(0.5f, 0.5f);
        b.offsetMin = new Vector2(50f, 150f);
        b.offsetMax = new Vector2(-50f, -134f);

        MakeButton(panel, "Continuer à jouer", new Vector2(-180f, 40f), new Color(0.76f, 0.49f, 0.08f), Dismiss);
        MakeButton(panel, "Menu principal", new Vector2(180f, 40f), new Color(0.32f, 0.32f, 0.36f), GoToMenu);
    }

    private void Dismiss()
    {
        var c = transform.Find("VictoryCanvas");
        if (c != null) Destroy(c.gameObject);
        built = false; // overlay ferme (re-affichage bloque par sessionShown / PlayerPrefs)
    }

    private void GoToMenu()
    {
        Time.timeScale = 1f;
        Dismiss();
        SceneManager.LoadScene("mainMenu");
    }

    // ---- Helpers UI ----

    private void MakeButton(RectTransform parent, string label, Vector2 pos, Color color, UnityAction onClick)
    {
        var rt = NewUI("Btn_" + label, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(330f, 78f);
        rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        var lbl = NewText("Label", rt, label, 28f, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(lbl);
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
        tmp.richText = true;
        return rt;
    }
}
