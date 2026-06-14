using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

// Tutoriel "premier lancement" : un guide plein ecran en PLUSIEURS PAGES qui explique
// toutes les mecaniques du jeu (objectif, deplacement, production, ameliorations,
// production auto/hors-ligne, deblocages, coffres/musee, evenements) au demarrage
// d'une nouvelle partie (ou la toute premiere fois qu'on atteint une scene de jeu).
// Aucune scene a configurer : il se construit tout seul.
// Declenche par MainMenu / l'intro (ShowRequested) ou par PlayerPrefs (premier lancement).
public class TutorialOverlay : MonoBehaviour
{
    public static bool ShowRequested;

    private const string SeenKey = "duck_tuto_seen";
    private static readonly HashSet<string> GameScenes = new HashSet<string> { "Maison" };

    // Contenu du guide, une entree = une page (titre + corps).
    private static readonly (string title, string body)[] Pages =
    {
        ("Bienvenue, James Ducker !",
            "Te voilà à la tête de la ferme familiale. Ton but : produire <b>8 milliards de canards</b> et entrer dans la légende !\n\n" +
            "Ce petit guide t'explique toutes les mécaniques du jeu.\n\n" +
            "Clique sur <b>Suivant</b> (ou appuie sur <b>Espace</b>) pour avancer, <b>Échap</b> pour passer le guide."),

        ("Se déplacer & explorer",
            "<b>•</b>  <b>Déplace-toi</b> avec les <b>flèches</b> ou les touches <b>ZQSD</b>.\n\n" +
            "<b>•</b>  <b>Sors de la maison</b> par la porte pour rejoindre la <b>ferme</b>, où se trouvent tes machines.\n\n" +
            "<b>•</b>  D'autres lieux t'attendent, comme le <b>musée</b> : approche-toi d'une porte pour y entrer."),

        ("Produire des canards",
            "<b>•</b>  Approche-toi d'une machine, puis <b>clique</b> dessus ou maintiens la touche <b>E</b> pour produire des canards.\n\n" +
            "<b>•</b>  Chaque action remplit ton <b>compteur de canards</b>, affiché en haut de l'écran.\n\n" +
            "<b>•</b>  Maintenir <b>E</b> à proximité enchaîne la production automatiquement."),

        ("Améliorer les machines",
            "Près d'une machine, un petit menu apparaît avec deux améliorations :\n\n" +
            "<b>•</b>  <b>Clic</b> : augmente le nombre de canards gagnés à chaque clic.\n\n" +
            "<b>•</b>  <b>Auto</b> : la machine se met à produire <b>toute seule</b>, chaque seconde.\n\n" +
            "Chaque amélioration coûte des canards, et son prix grimpe à chaque achat."),

        ("Production automatique",
            "<b>•</b>  Les machines améliorées en <b>Auto</b> produisent sans toi, en continu, même pendant que tu explores.\n\n" +
            "<b>•</b>  Tu gagnes même des canards <b>hors-ligne</b> : à ton retour, la production des dernières heures t'est versée.\n\n" +
            "<b>•</b>  La partie se <b>sauvegarde toute seule</b> ; reprends-la plus tard via <b>Continuer</b> au menu."),

        ("Débloquer des bâtiments",
            "<b>•</b>  Plus ton total de canards grimpe, plus tu <b>débloques</b> de nouveaux bâtiments (5 au total).\n\n" +
            "<b>•</b>  Chaque bâtiment produit bien plus que le précédent : la clé est de toujours <b>monter en puissance</b>.\n\n" +
            "<b>•</b>  Une annonce apparaît à chaque nouveau déblocage."),

        ("Coffres et trophées",
            "<b>•</b>  Dans la ferme, un <b>coffre à canard</b> s'ouvre contre des canards : approche-toi et clique dessus.\n\n" +
            "<b>•</b>  Tu y gagnes des <b>trophées</b> de rareté variable, chacun offrant un <b>bonus de production permanent</b>.\n\n" +
            "<b>•</b>  Retrouve toute ta collection exposée au <b>musée</b> !"),

        ("Le canard doré",
            "<b>•</b>  De temps en temps, un <b>canard doré</b> apparaît quelque part sur la ferme.\n\n" +
            "<b>•</b>  Un <b>compte à rebours</b> s'affiche : file le <b>trouver et le ramasser</b> (au contact ou en cliquant) avant qu'il ne s'envole !\n\n" +
            "<b>•</b>  L'attraper t'offre un <b>gros bonus de canards</b>, d'autant plus gros que tu as progressé."),
            
        ("Le voisin",
            "<b>•</b>  Ton voisin <b>Gus</b> est un peu envieux de ta réussite : il te <b>vole des canards</b> de temps en temps.\n\n" +
            "<b>•</b>  Il apparaît au niveau de la route, et tu dois <b>cliquer dessus</b> pour lui casser la figure avant qu'il ne s'en aille avec ton butin !\n\n"),

        ("Événements et objectif",
            "<b>•</b>  Des <b>événements</b> surviennent parfois sur la ferme (pluie, ruée au saloon, tempête de sable...) : ils <b>boostent ou ralentissent</b> ta production pendant un temps limité.\n\n" +
            "<b>•</b>  Une bannière avec compte à rebours t'indique leur durée.\n\n" +
            "Te voilà prêt : amasse tes <b>8 milliards de canards</b> !"),
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (!GameScenes.Contains(scene.name)) return;

            bool firstEver = PlayerPrefs.GetInt(SeenKey, 0) == 0;
            if (!ShowRequested && !firstEver) return;

            ShowRequested = false;
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            new GameObject("TutorialOverlay").AddComponent<TutorialOverlay>();
        };
    }

    // References mises a jour a chaque changement de page.
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI pageIndicator;
    private TextMeshProUGUI nextLabel;
    private GameObject prevButton;
    private int pageIndex;

    private void Start() => Build();

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { Dismiss(); return; }
        if (Input.GetKeyDown(KeyCode.Backspace)) { Prev(); return; }
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter))
            Next();
    }

    private void Next()
    {
        if (pageIndex >= Pages.Length - 1) Dismiss();
        else SetPage(pageIndex + 1);
    }

    private void Prev() => SetPage(pageIndex - 1);

    private void Dismiss() => Destroy(gameObject);

    private void SetPage(int index)
    {
        pageIndex = Mathf.Clamp(index, 0, Pages.Length - 1);
        titleText.text = Pages[pageIndex].title;
        bodyText.text = Pages[pageIndex].body;
        pageIndicator.text = $"{pageIndex + 1} / {Pages.Length}";
        prevButton.SetActive(pageIndex > 0);
        bool last = pageIndex == Pages.Length - 1;
        nextLabel.text = last ? "C'est parti !" : "Suivant  >";
    }

    private void Build()
    {
        // Les boutons uGUI ont besoin d'un EventSystem.
        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGo = new GameObject("TutorialCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // au-dessus de tout
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Fond assombri plein ecran (bloque les clics derriere).
        var dim = NewUI("Dim", canvasGo.transform);
        Stretch(dim);
        var dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.72f);

        // Panneau central.
        var panel = NewUI("Panel", dim);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(940f, 600f);
        panel.anchoredPosition = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.05f, 0.98f);

        // Titre.
        var title = NewText("Title", panel, "", 50f, FontStyles.Bold, TextAlignmentOptions.Center);
        title.anchorMin = new Vector2(0f, 1f);
        title.anchorMax = new Vector2(1f, 1f);
        title.pivot = new Vector2(0.5f, 1f);
        title.anchoredPosition = new Vector2(0f, -26f);
        title.sizeDelta = new Vector2(-60f, 86f);
        titleText = title.GetComponent<TextMeshProUGUI>();

        // Corps (zone centrale, entre le titre et la barre de navigation).
        var corps = NewText("Body", panel, "", 27f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        corps.anchorMin = Vector2.zero;
        corps.anchorMax = Vector2.one;
        corps.pivot = new Vector2(0.5f, 0.5f);
        corps.offsetMin = new Vector2(58f, 112f);
        corps.offsetMax = new Vector2(-58f, -116f);
        bodyText = corps.GetComponent<TextMeshProUGUI>();

        // Indicateur de page (ex : "3 / 8"), centre en bas.
        var indic = NewText("PageIndicator", panel, "", 22f, FontStyles.Normal, TextAlignmentOptions.Center);
        indic.anchorMin = indic.anchorMax = indic.pivot = new Vector2(0.5f, 0f);
        indic.anchoredPosition = new Vector2(0f, 50f);
        indic.sizeDelta = new Vector2(200f, 36f);
        pageIndicator = indic.GetComponent<TextMeshProUGUI>();
        pageIndicator.color = new Color(0.8f, 0.74f, 0.6f);

        // Bouton "Precedent" (bas-gauche, masque sur la premiere page).
        var prev = MakeButton("PrevButton", panel, new Vector2(0f, 0f),
            new Vector2(40f, 26f), new Vector2(230f, 70f), "<  Précédent", out _);
        prev.onClick.AddListener(Prev);
        prevButton = prev.gameObject;

        // Bouton "Suivant" / "C'est parti !" (bas-droite).
        var next = MakeButton("NextButton", panel, new Vector2(1f, 0f),
            new Vector2(-40f, 26f), new Vector2(270f, 70f), "", out nextLabel);
        next.onClick.AddListener(Next);

        SetPage(0);
    }

    // ---- Petits helpers de construction UI ----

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

    // Cree un bouton ancre (anchor = min = max = pivot) avec un libelle centre.
    private Button MakeButton(string name, RectTransform parent, Vector2 anchor,
        Vector2 anchoredPos, Vector2 size, string text, out TextMeshProUGUI label)
    {
        var rt = NewUI(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.76f, 0.49f, 0.08f, 1f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        var lbl = NewText(name + "Label", rt, text, 28f, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(lbl);
        label = lbl.GetComponent<TextMeshProUGUI>();
        return button;
    }
}
