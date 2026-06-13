using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

// Tutoriel "premier lancement" : un panneau plein ecran explique les controles et
// l'objectif au demarrage d'une nouvelle partie (ou la toute premiere fois qu'on
// atteint une scene de jeu). Aucune scene a configurer : il se construit tout seul.
// Declenche par MainMenu (ShowRequested) ou par PlayerPrefs (premier lancement).
public class TutorialOverlay : MonoBehaviour
{
    public static bool ShowRequested;

    private const string SeenKey = "duck_tuto_seen";
    private static readonly HashSet<string> GameScenes = new HashSet<string> { "Maison", "Ferme" };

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

    private void Start() => Build();

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape))
            Dismiss();
    }

    private void Dismiss() => Destroy(gameObject);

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
        panel.sizeDelta = new Vector2(920f, 580f);
        panel.anchoredPosition = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.05f, 0.98f);

        // Titre.
        var title = NewText("Title", panel, "Bienvenue a la ferme !", 52f, FontStyles.Bold, TextAlignmentOptions.Center);
        title.anchorMin = new Vector2(0f, 1f);
        title.anchorMax = new Vector2(1f, 1f);
        title.pivot = new Vector2(0.5f, 1f);
        title.anchoredPosition = new Vector2(0f, -28f);
        title.sizeDelta = new Vector2(-60f, 92f);

        // Corps.
        string body =
            "But : accumuler <b>8 milliards</b> de canards !\n\n" +
            "<b>•</b>  Approche-toi d'une machine et <b>clique</b> dessus (ou maintiens <b>E</b>) pour produire des canards.\n\n" +
            "<b>•</b>  <b>Depense</b> tes canards pour construire et ameliorer les machines.\n\n" +
            "<b>•</b>  Les machines ameliorees produisent <b>toutes seules</b>, meme quand tu explores.\n\n" +
            "<b>•</b>  Produis toujours plus pour <b>debloquer</b> de nouveaux batiments !";
        var corps = NewText("Body", panel, body, 27f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        corps.anchorMin = Vector2.zero;
        corps.anchorMax = Vector2.one;
        corps.pivot = new Vector2(0.5f, 0.5f);
        corps.offsetMin = new Vector2(56f, 120f);
        corps.offsetMax = new Vector2(-56f, -118f);

        // Bouton "C'est parti !".
        var btn = NewUI("StartButton", panel);
        btn.anchorMin = new Vector2(0.5f, 0f);
        btn.anchorMax = new Vector2(0.5f, 0f);
        btn.pivot = new Vector2(0.5f, 0f);
        btn.sizeDelta = new Vector2(360f, 78f);
        btn.anchoredPosition = new Vector2(0f, 30f);
        var btnImg = btn.gameObject.AddComponent<Image>();
        btnImg.color = new Color(0.76f, 0.49f, 0.08f, 1f);
        var button = btn.gameObject.AddComponent<Button>();
        button.targetGraphic = btnImg;
        button.onClick.AddListener(Dismiss);
        var label = NewText("Label", btn, "C'est parti !", 30f, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(label);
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
}
