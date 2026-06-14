using UnityEngine;
using TMPro;

// Presentoir PHYSIQUE de trophees dans la scene Musee.
// Les trophees sont deja places (et desactives) dans la scene (Trophee1..Trophee8).
// Le designer les renseigne dans l'ordre dans "trophyObjects" (index i = LootManager.Loots[i]),
// ou bien on les retrouve automatiquement par leur nom "Trophee{n}".
//
// Pour chaque trophee, ce script CONSTRUIT a la volee (rien a poser dans la scene) :
//  - un MASQUE DE COULEUR (halo) derriere l'icone, teinte selon la rarete du trophee ;
//  - un LABEL au-dessus du trophee (nom + rarete + bonus), avec contour noir + ombre
//    portee pour rester lisible par-dessus le decor.
// Affichage :
//  - obtenu      -> trophee visible, halo de rarete, label affiche au-dessus ;
//  - non obtenu  -> silhouette sombre (si showLockedSlots), sans halo ni texte ;
//                   ou masque completement.
public class MuseumTrophyShelf : MonoBehaviour
{
    [Header("Trophees pre-places dans la scene (ordre = LootManager.Loots)")]
    [SerializeField] private GameObject[] trophyObjects;

    [Header("Options d'affichage")]
    [SerializeField] private bool showLockedSlots = true; // silhouette sombre si non obtenu (sinon masque)
    [SerializeField] private bool tintByRarity = false;   // teinter le sprite du trophee selon la rarete (off = art tel quel)

    [Header("Label (texte au-dessus du trophee)")]
    [Tooltip("Hauteur du texte au-dessus de l'origine du trophee (unites monde).")]
    [SerializeField] private float labelHeight = 2.7f;
    [SerializeField] private float labelFontSize = 2.6f;
    [SerializeField] private float labelWidth = 5f;

    [Header("Masque de couleur (halo de rarete)")]
    [Tooltip("Taille du halo derriere le trophee (largeur, hauteur) en unites monde.")]
    [SerializeField] private Vector2 maskSize = new Vector2(2.8f, 3.4f);
    [Tooltip("Centre du halo par rapport a l'origine du trophee.")]
    [SerializeField] private Vector2 maskOffset = new Vector2(0f, 1f);
    [Range(0f, 1f)][SerializeField] private float maskOpacity = 0.7f;

    private SpriteRenderer[] icon;
    private SpriteRenderer[] masks;
    private TextMeshPro[] labels;
    private static Sprite glowSprite;

    private void Start()
    {
        Cache();
        Refresh();
        LootManager.OnLootChanged += Refresh;
    }

    private void OnDestroy()
    {
        LootManager.OnLootChanged -= Refresh;
    }

    // Recupere les trophees et leur cree halo + label (meme si le trophee est desactive).
    private void Cache()
    {
        if (trophyObjects == null || trophyObjects.Length == 0)
            trophyObjects = AutoFindTrophies();

        int n = trophyObjects.Length;
        icon = new SpriteRenderer[n];
        masks = new SpriteRenderer[n];
        labels = new TextMeshPro[n];

        for (int i = 0; i < n; i++)
        {
            if (trophyObjects[i] == null) continue;
            icon[i] = trophyObjects[i].GetComponentInChildren<SpriteRenderer>(true);
            masks[i] = BuildMask(trophyObjects[i], icon[i]);
            labels[i] = BuildLabel(trophyObjects[i], icon[i]);
        }
    }

    // Halo colore derriere le trophee (sprite radial doux genere une fois, teinte par rarete).
    private SpriteRenderer BuildMask(GameObject trophy, SpriteRenderer iconRenderer)
    {
        var go = new GameObject("RarityMask");

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = glowSprite != null ? glowSprite : (glowSprite = MakeGlowSprite());
        if (iconRenderer != null)
        {
            sr.sortingLayerID = iconRenderer.sortingLayerID;
            sr.sortingOrder = iconRenderer.sortingOrder - 1; // derriere l'icone
        }

        go.transform.SetParent(trophy.transform, false);
        go.transform.localPosition = new Vector3(maskOffset.x, maskOffset.y, 0.01f); // legerement derriere
        go.transform.localScale = new Vector3(maskSize.x, maskSize.y, 1f);
        go.SetActive(false);
        return sr;
    }

    // Label TextMeshPro 3D place au-dessus du trophee, lisible sur n'importe quel decor.
    private TextMeshPro BuildLabel(GameObject trophy, SpriteRenderer iconRenderer)
    {
        // IMPORTANT : on configure le TMP tant que le GameObject est ACTIF et SANS parent,
        // pour que son Awake (chargement de la police + du materiau) tourne. On le rattache
        // au trophee (souvent inactif au demarrage) seulement APRES.
        var go = new GameObject("Label");

        var tmp = go.AddComponent<TextMeshPro>();
        if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
            tmp.font = TMP_Settings.defaultFontAsset;
        tmp.alignment = TextAlignmentOptions.Bottom;
        tmp.enableWordWrapping = true;
        tmp.fontSize = labelFontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(labelWidth, 2f);
        ApplyLabelReadability(tmp);

        var mr = tmp.GetComponent<MeshRenderer>();
        if (iconRenderer != null && mr != null)
        {
            mr.sortingLayerID = iconRenderer.sortingLayerID;
            mr.sortingOrder = iconRenderer.sortingOrder + 2; // devant l'icone et le halo
        }

        go.transform.SetParent(trophy.transform, false);
        go.transform.localPosition = new Vector3(0f, labelHeight, 0f);
        go.SetActive(false);
        return tmp;
    }

    // Contour noir + ombre portee (style partage avec le coffre, via LabelStyle).
    private static void ApplyLabelReadability(TextMeshPro tmp) => LabelStyle.ApplyReadability(tmp);

    private GameObject[] AutoFindTrophies()
    {
        var trophies = new GameObject[LootManager.Loots.Length];
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (!root.name.StartsWith("Troph")) continue;
            int idx = ExtractTrailingNumber(root.name) - 1;
            if (idx >= 0 && idx < trophies.Length)
                trophies[idx] = root;
        }
        return trophies;
    }

    private static int ExtractTrailingNumber(string s)
    {
        int i = s.Length;
        while (i > 0 && char.IsDigit(s[i - 1])) i--;
        return (i < s.Length && int.TryParse(s.Substring(i), out int n)) ? n : 0;
    }

    private void Refresh()
    {
        if (trophyObjects == null) return;

        int n = Mathf.Min(trophyObjects.Length, LootManager.Loots.Length);
        for (int i = 0; i < n; i++)
        {
            var go = trophyObjects[i];
            if (go == null) continue;

            var loot = LootManager.Loots[i];
            bool has = LootManager.Instance != null && LootManager.Instance.IsObtained(i);
            var col = LootManager.RarityColor(loot.rarity);

            if (has)
            {
                go.SetActive(true);
                if (icon[i] != null) icon[i].color = tintByRarity ? col : Color.white;

                // Halo de rarete derriere le trophee.
                if (masks[i] != null)
                {
                    masks[i].color = new Color(col.r, col.g, col.b, maskOpacity);
                    masks[i].gameObject.SetActive(true);
                }

                // Texte au-dessus : nom en blanc, ligne de rarete coloree.
                if (labels[i] != null)
                {
                    string hex = ColorUtility.ToHtmlStringRGB(col);
                    int bonus = Mathf.RoundToInt(loot.productionBonus * 100f);
                    labels[i].text =
                        $"<b>{loot.name}</b>\n<size=80%><color=#{hex}>{LootManager.RarityName(loot.rarity)} +{bonus}%</color></size>";
                    labels[i].gameObject.SetActive(true);
                }
            }
            else if (showLockedSlots)
            {
                go.SetActive(true);
                if (icon[i] != null) icon[i].color = new Color(0.13f, 0.13f, 0.13f, 0.65f); // silhouette
                if (masks[i] != null) masks[i].gameObject.SetActive(false);  // pas de halo tant que non obtenu
                if (labels[i] != null) labels[i].gameObject.SetActive(false); // texte seulement une fois recupere
            }
            else
            {
                go.SetActive(false);
            }
        }
    }

    // Sprite radial doux (blanc, alpha decroissant) servant de halo colore. PPU = taille
    // -> 1 unite par defaut, mis a l'echelle par maskSize. Genere une seule fois.
    private static Sprite MakeGlowSprite()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var center = new Vector2(size / 2f, size / 2f);
        float maxR = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / maxR;
                // Coeur colore PLEIN jusqu'a ~55% du rayon, puis fondu doux vers le bord :
                // la couleur de rarete reste bien visible en aureole autour du trophee.
                float a = Mathf.Clamp01((1f - d) / 0.45f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
