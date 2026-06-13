using System.Collections.Generic;
using UnityEngine;

// Sauvegarde legere sur disque via PlayerPrefs : nombre de canards depensable,
// total produit (sert aux deblocages) et palier de chaque batiment.
// - "Continuer" recharge cet etat (LoadRequested = true avant de charger la scene).
// - "Nouvelle partie" l'efface (DeleteSave).
// Tout est statique : aucune scene ni aucun objet a configurer.
public static class SaveSystem
{
    private const string K_Exists = "duck_save_exists";
    private const string K_Count  = "duck_save_count";
    private const string K_Total  = "duck_save_total";
    private const string K_Ids    = "duck_save_ids";       // CSV des buildingId connus (pour l'effacement)
    private const string K_TierFmt = "duck_save_tier_{0}";

    // Positionne par le menu : indique a la scene de jeu de restaurer la sauvegarde.
    public static bool LoadRequested { get; set; }

    public static bool HasSave() => PlayerPrefs.GetInt(K_Exists, 0) == 1;

    // ---- Canards ----
    public static void SaveDucks(long count, long total)
    {
        // PlayerPrefs n'a pas de long -> on stocke en chaine.
        PlayerPrefs.SetString(K_Count, count.ToString());
        PlayerPrefs.SetString(K_Total, total.ToString());
        PlayerPrefs.SetInt(K_Exists, 1);
    }

    public static bool TryLoadDucks(out long count, out long total)
    {
        count = 0; total = 0;
        if (!HasSave()) return false;
        long.TryParse(PlayerPrefs.GetString(K_Count, "0"), out count);
        long.TryParse(PlayerPrefs.GetString(K_Total, "0"), out total);
        return true;
    }

    // ---- Paliers des batiments ----
    public static void SaveTier(string buildingId, int tier)
    {
        if (string.IsNullOrEmpty(buildingId)) return;
        PlayerPrefs.SetInt(string.Format(K_TierFmt, buildingId), tier);
        RegisterId(buildingId);
        PlayerPrefs.SetInt(K_Exists, 1);
    }

    public static bool TryLoadTier(string buildingId, out int tier)
    {
        tier = -1;
        if (string.IsNullOrEmpty(buildingId)) return false;
        string key = string.Format(K_TierFmt, buildingId);
        if (!PlayerPrefs.HasKey(key)) return false;
        tier = PlayerPrefs.GetInt(key, -1);
        return true;
    }

    private static void RegisterId(string id)
    {
        var ids = GetIds();
        if (!ids.Contains(id))
        {
            ids.Add(id);
            PlayerPrefs.SetString(K_Ids, string.Join(",", ids));
        }
    }

    private static List<string> GetIds()
    {
        var list = new List<string>();
        string csv = PlayerPrefs.GetString(K_Ids, "");
        if (!string.IsNullOrEmpty(csv))
            list.AddRange(csv.Split(','));
        return list;
    }

    // Efface toute la sauvegarde (Nouvelle partie). Ne touche qu'aux cles du jeu,
    // pas aux autres PlayerPrefs (volume, etc.).
    public static void DeleteSave()
    {
        foreach (var id in GetIds())
            PlayerPrefs.DeleteKey(string.Format(K_TierFmt, id));
        PlayerPrefs.DeleteKey(K_Ids);
        PlayerPrefs.DeleteKey(K_Count);
        PlayerPrefs.DeleteKey(K_Total);
        PlayerPrefs.DeleteKey(K_Exists);
        PlayerPrefs.Save();
    }

    // Force l'ecriture sur disque (a appeler en quittant / mettant en pause).
    public static void Flush() => PlayerPrefs.Save();
}
