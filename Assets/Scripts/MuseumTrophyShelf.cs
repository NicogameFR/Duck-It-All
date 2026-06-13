using UnityEngine;
using TMPro;

// Presentoir PHYSIQUE de trophees dans la scene Musee.
// Les trophees ne sont PLUS crees par script : ils sont deja places (et desactives)
// dans la scene (Trophee1..Trophee8). Le designer les renseigne dans l'ordre dans le
// tableau "trophyObjects" (index i = LootManager.Loots[i]). Le script se contente de
// les afficher / masquer :
// - obtenu      -> active, (option) teinte selon sa rarete, (option) nom + bonus ;
// - non obtenu  -> masque, ou silhouette sombre si showLockedSlots est coche.
public class MuseumTrophyShelf : MonoBehaviour
{
    [Header("Trophees pre-places dans la scene (ordre = LootManager.Loots)")]
    [SerializeField] private GameObject[] trophyObjects;

    [Header("Options d'affichage")]
    [SerializeField] private bool showLockedSlots = true; // silhouette sombre si non obtenu (sinon masque)
    [SerializeField] private bool tintByRarity = false;   // teinter le sprite selon la rarete (off = garde l'art tel quel)

    private SpriteRenderer[] icon;
    private TextMeshPro[] labels;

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

    // Recupere les composants des trophees deja presents dans la scene.
    // includeInactive = true : fonctionne meme si le GameObject est desactive.
    private void Cache()
    {
        // Si le tableau n'est pas renseigne dans l'inspecteur, on retrouve les trophees
        // automatiquement par leur nom "Trophee{n}" (meme desactives) -> rien a cabler.
        if (trophyObjects == null || trophyObjects.Length == 0)
            trophyObjects = AutoFindTrophies();

        int n = trophyObjects.Length;
        icon = new SpriteRenderer[n];
        labels = new TextMeshPro[n];

        for (int i = 0; i < n; i++)
        {
            if (trophyObjects[i] == null) continue;
            icon[i]   = trophyObjects[i].GetComponentInChildren<SpriteRenderer>(true);
            labels[i] = trophyObjects[i].GetComponentInChildren<TextMeshPro>(true);
        }
    }

    // Retrouve les trophees pre-places dans la scene par leur nom "Trophee{n}" (1..N).
    // gameObject.scene.GetRootGameObjects() inclut les objets DESACTIVES. Trophee{n} -> index n-1.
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
                // On fait apparaitre le trophee deja present dans la scene.
                go.SetActive(true);
                if (icon[i] != null) icon[i].color = tintByRarity ? col : Color.white;
                if (labels[i] != null)
                {
                    labels[i].color = col;
                    labels[i].text = $"<b>{loot.name}</b>\n<size=200%>{LootManager.RarityName(loot.rarity)} +{Mathf.RoundToInt(loot.productionBonus * 100f)}%</size>";
                }
            }
            else if (showLockedSlots)
            {
                go.SetActive(true);
                if (icon[i] != null) icon[i].color = new Color(0.13f, 0.13f, 0.13f, 0.65f); // silhouette
                if (labels[i] != null)
                {
                    labels[i].color = new Color(0.5f, 0.5f, 0.5f);
                    labels[i].text = "? ? ?";
                }
            }
            else
            {
                go.SetActive(false);
            }
        }
    }
}