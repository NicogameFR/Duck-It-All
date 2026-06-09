using UnityEngine;

public enum BuildingType
{
    Manual, // produit au clic / a l'interaction (Quack-O-Matic)
    Idle    // produit tout seul au fil du temps
}

[System.Serializable]
public struct BuildingTier
{
    public string tierName;   // nom affiche de ce palier
    public long upgradeCost;  // cout pour atteindre ce palier (palier 0 = cout de construction)
    public long production;   // c/clic si Manual, c/s si Idle
    public Sprite[] frames;   // frames d'animation de ce palier (jouees en boucle)
}

[CreateAssetMenu(fileName = "BuildingData", menuName = "DuckItAll/Building Data")]
public class BuildingData : ScriptableObject
{
    [Tooltip("Cle unique pour sauvegarder/restaurer le palier entre les scenes. Doit etre differente pour chaque batiment.")]
    public string buildingId;

    public string displayName;
    public BuildingType type = BuildingType.Idle;

    [Tooltip("Nombre total de canards produits necessaire pour debloquer ce batiment.")]
    public long unlockThreshold;

    [Tooltip("6 paliers attendus : palier 0 (construction) + 5 ameliorations. Chaque palier a ses propres frames.")]
    public BuildingTier[] tiers;

    public int MaxTier => tiers != null && tiers.Length > 0 ? tiers.Length - 1 : 0;

    public BuildingTier GetTier(int index)
    {
        if (tiers == null || tiers.Length == 0) return default;
        index = Mathf.Clamp(index, 0, tiers.Length - 1);
        return tiers[index];
    }
}
