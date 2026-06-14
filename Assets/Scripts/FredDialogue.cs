using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Dialogue de Fred, le canard secondaire qui attend James chez lui (scene "Maison Fred").
// Quand James s'approche, un petit panneau "Appuyez sur E" flotte au-dessus de Fred ;
// a l'appui, une barre de dialogue apparait en bas de l'ecran et Fred felicite James,
// replique par replique (E ou clic pour avancer).
//
// A POSER sur le GameObject du canard (Fred). Tout l'UI est construit au runtime : aucun
// reglage de scene n'est requis (meme esprit que FeedbackManager / Neighbor).
public class FredDialogue : MonoBehaviour
{
    [Header("Interaction")]
    [Tooltip("Distance max du joueur pour pouvoir parler a Fred.")]
    public float talkRange = 2.2f;
    public KeyCode talkKey = KeyCode.E;

    [Header("Dialogue")]
    [Tooltip("Nom affiche dans la barre de dialogue.")]
    public string speakerName = "Fredéric le canard";
    [TextArea]
    public string[] lines =
    {
        "Salut James ! Alors comme ça, c'est toi le nouveau roi du canard au Texas ?",
        "J'ai vu ta ferme grandir depuis ma fenêtre... franchement, chapeau l'ami !",
        "Tous ces canards, ce derrick, ce saloon... tu fais la fierté du quartier.",
        "Continue comme ça et tu vas tous nous rendre jaloux. Coin coin, champion !",
    };

    private Transform player;
    private int lineIndex = -1;   // -1 = dialogue ferme
    private bool DialogueOpen => lineIndex >= 0;

    // --- UI monde : panneau "Appuyez sur E" au-dessus de Fred ---
    private TextMeshPro prompt;

    // --- UI overlay : barre de dialogue en bas de l'ecran ---
    private CanvasGroup barGroup;
    private TMP_Text nameText;
    private TMP_Text bodyText;

    private void Start()
    {
        BuildPrompt();
        BuildDialogueBar();
        SetPromptVisible(false);
    }

    private void Update()
    {
        bool inRange = PlayerInRange();

        if (DialogueOpen)
        {
            SetPromptVisible(false);
            // E ou clic gauche pour avancer / fermer.
            if (Input.GetKeyDown(talkKey) || Input.GetMouseButtonDown(0))
                Advance();
            // Si James s'eloigne pendant le dialogue, on referme proprement.
            else if (!inRange)
                CloseDialogue();
            return;
        }

        SetPromptVisible(inRange);
        if (inRange && Input.GetKeyDown(talkKey))
            OpenDialogue();
    }

    private bool PlayerInRange()
    {
        var p = Player();
        return p != null && Vector2.Distance(p.position, transform.position) <= talkRange;
    }

    private Transform Player()
    {
        if (player == null)
        {
            var g = GameObject.FindGameObjectWithTag("Player");
            if (g != null) player = g.transform;
        }
        return player;
    }

    // ====== Logique de dialogue ======

    private void OpenDialogue()
    {
        if (lines == null || lines.Length == 0) return;
        lineIndex = 0;
        ShowCurrentLine();
        if (barGroup != null) barGroup.gameObject.SetActive(true);
    }

    private void Advance()
    {
        lineIndex++;
        if (lines == null || lineIndex >= lines.Length)
        {
            CloseDialogue();
            return;
        }
        ShowCurrentLine();
    }

    private void CloseDialogue()
    {
        lineIndex = -1;
        if (barGroup != null) barGroup.gameObject.SetActive(false);
    }

    private void ShowCurrentLine()
    {
        if (nameText != null) nameText.text = speakerName;
        if (bodyText != null && lineIndex >= 0 && lineIndex < lines.Length)
            bodyText.text = lines[lineIndex];
    }

    // ====== Panneau "Appuyez sur E" (monde) ======

    private void BuildPrompt()
    {
        var go = new GameObject("FredPrompt");
        var tmp = go.AddComponent<TextMeshPro>();
        if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
            tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = "Appuyez sur E pour parler";
        tmp.fontSize = 2.2f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Bottom;
        tmp.color = new Color(1f, 0.92f, 0.6f);
        tmp.enableWordWrapping = false;
        tmp.rectTransform.sizeDelta = new Vector2(12f, 3f);
        tmp.rectTransform.pivot = new Vector2(0.5f, 0f);
        LabelStyle.ApplyReadability(tmp);
        var mr = tmp.GetComponent<MeshRenderer>();
        mr.sortingLayerName = "Entities";
        mr.sortingOrder = 300;

        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        prompt = tmp;
    }

    private void SetPromptVisible(bool visible)
    {
        if (prompt != null && prompt.gameObject.activeSelf != visible)
            prompt.gameObject.SetActive(visible);
    }

    // ====== Barre de dialogue (overlay ecran) ======

    private void BuildDialogueBar()
    {
        var canvasGo = new GameObject("FredDialogueCanvas", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 450; // au-dessus du HUD, sous les popups du FeedbackManager (500)

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var canvasRect = (RectTransform)canvasGo.transform;

        // Panneau bas-centre, meme teinte que les autres panneaux du jeu.
        var barGo = new GameObject("Bar", typeof(RectTransform));
        barGo.transform.SetParent(canvasRect, false);
        var barRect = (RectTransform)barGo.transform;
        barRect.anchorMin = new Vector2(0.5f, 0f);
        barRect.anchorMax = new Vector2(0.5f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.anchoredPosition = new Vector2(0f, 40f);
        barRect.sizeDelta = new Vector2(1100f, 180f);

        var bg = barGo.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.08f, 0.05f, 0.92f);
        bg.raycastTarget = false;

        barGroup = barGo.AddComponent<CanvasGroup>();
        barGroup.blocksRaycasts = false;
        barGroup.interactable = false;

        // Nom du locuteur : bande explicite un peu en dessous du haut du panneau
        // (sinon la boite depasse le bord superieur et le nom flotte trop haut).
        nameText = CreateText(barRect, "Name", new Vector2(28f, -52f), new Vector2(-28f, -12f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), 30f, TextAlignmentOptions.TopLeft);
        nameText.fontStyle = FontStyles.Bold;
        nameText.color = new Color(1f, 0.82f, 0.35f);

        // Corps du message.
        bodyText = CreateText(barRect, "Body", new Vector2(28f, 18f), new Vector2(-28f, -56f),
            Vector2.zero, Vector2.one, 28f, TextAlignmentOptions.TopLeft);
        bodyText.color = Color.white;

        // Indicateur "continuer".
        var cont = CreateText(barRect, "Continue", new Vector2(-220f, 12f), new Vector2(-20f, 40f),
            new Vector2(1f, 0f), new Vector2(1f, 0f), 20f, TextAlignmentOptions.BottomRight);
        cont.text = "E / clic pour continuer";
        cont.color = new Color(1f, 1f, 1f, 0.55f);
        ((RectTransform)cont.transform).sizeDelta = new Vector2(200f, 28f);

        barGo.SetActive(false);
    }

    private static TMP_Text CreateText(RectTransform parent, string name, Vector2 offsetMin,
        Vector2 offsetMax, Vector2 anchorMin, Vector2 anchorMax, float fontSize,
        TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }
}
