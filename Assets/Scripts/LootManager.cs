using System;
using UnityEngine;

// Systeme de lootbox a canard.
// - 8 trophees de raretes differentes (tirage pondere : les rares sont plus durs a sortir).
// - Le cout d'ouverture augmente a chaque ouverture.
// - Chaque trophee OBTENU ajoute un bonus de production PERMANENT (d'autant plus gros
//   qu'il est rare). Le pool ne change jamais : retomber sur un trophee deja obtenu
//   ne fait rien (doublon).
// - Etat (compteur d'ouvertures + trophees obtenus) sauvegarde via SaveManager.
// - Les trophees obtenus sont exposes physiquement dans la scene Musee (MuseumTrophyShelf).
// Singleton auto-cree au lancement : rien a placer dans les scenes (sauf la box, en Ferme).
public class LootManager : MonoBehaviour
{
    public static LootManager Instance { get; private set; }

    public enum Rarity { Commun, Rare, Epique, Legendaire }

    public enum OpenResult { NotEnough, NewLoot, Duplicate }

    [Serializable]
    public struct LootDef
    {
        public string name;
        public Rarity rarity;
        public float productionBonus; // fraction additive (0.05 = +5% de production)
        public float weight;          // poids de tirage (plus grand = plus frequent)
    }

    // Catalogue fige (l'INDEX sert de cle de sauvegarde -> ne pas reordonner).
    public static readonly LootDef[] Loots =
    {
        new LootDef { name = "Canard en plastique",        rarity = Rarity.Commun,     productionBonus = 0.05f, weight = 40f },
        new LootDef { name = "Plume dorée",                rarity = Rarity.Commun,     productionBonus = 0.07f, weight = 40f },
        new LootDef { name = "Oeuf porte-bonheur",         rarity = Rarity.Commun,     productionBonus = 0.10f, weight = 30f },
        new LootDef { name = "Éperon de cowboy",           rarity = Rarity.Rare,       productionBonus = 0.18f, weight = 15f },
        new LootDef { name = "Chapeau du shérif",          rarity = Rarity.Rare,       productionBonus = 0.25f, weight = 12f },
        new LootDef { name = "Canard de cristal",          rarity = Rarity.Epique,     productionBonus = 0.45f, weight = 5f  },
        new LootDef { name = "Botte en or de James Ducker", rarity = Rarity.Epique,    productionBonus = 0.60f, weight = 4f  },
        new LootDef { name = "Canard d'Or Légendaire",     rarity = Rarity.Legendaire, productionBonus = 1.50f, weight = 1f  },
    };

    // Couleur par rarete (UI).
    public static Color RarityColor(Rarity r) => r switch
    {
        Rarity.Commun     => new Color(0.85f, 0.85f, 0.85f),
        Rarity.Rare       => new Color(0.40f, 0.70f, 1f),
        Rarity.Epique     => new Color(0.75f, 0.45f, 1f),
        Rarity.Legendaire => new Color(1f, 0.78f, 0.20f),
        _                 => Color.white,
    };

    public static string RarityName(Rarity r) => r switch
    {
        Rarity.Commun     => "Commun",
        Rarity.Rare       => "Rare",
        Rarity.Epique     => "Épique",
        Rarity.Legendaire => "Légendaire",
        _                 => "",
    };

    // Cout d'ouverture : croit geometriquement avec le nombre d'ouvertures.
    private const long BaseCost = 10000;
    private const double CostGrowth = 1.6;

    // Anti-malchance : chaque doublon CONSECUTIF augmente le poids de tirage des
    // trophees encore manquants de ce facteur (1.0 = +100% de poids par doublon).
    private const float DuplicatePityFactor = 1.0f;

    // Notifie l'UI (musee, box) d'un changement d'etat.
    public static event Action OnLootChanged;
    // (index du loot, nouveau ?) a chaque ouverture.
    public static event Action<int, bool> OnBoxOpened;

    private bool[] obtained = new bool[Loots.Length];
    private int openCount;
    private int duplicateStreak; // doublons consecutifs -> booste la chance des trophees manquants

    public int OpenCount => openCount;
    public long OpenCost => ComputeCost(openCount);
    public bool IsObtained(int i) => i >= 0 && i < obtained.Length && obtained[i];

    public int ObtainedCount
    {
        get { int c = 0; for (int i = 0; i < obtained.Length; i++) if (obtained[i]) c++; return c; }
    }

    // Multiplicateur de production PERMANENT = 1 + somme des bonus obtenus.
    public float ProductionMultiplier
    {
        get
        {
            float m = 1f;
            for (int i = 0; i < Loots.Length; i++)
                if (obtained[i]) m += Loots[i].productionBonus;
            return m;
        }
    }

    // Facteur lu par la production (1 si pas d'instance).
    public static float ProductionFactor => Instance != null ? Instance.ProductionMultiplier : 1f;

    // Applique le bonus de loot a une quantite produite (facteur >= 1).
    public static long ApplyProduction(long amount)
    {
        if (amount <= 0) return amount;
        float m = ProductionFactor;
        if (m <= 1.0001f) return amount;
        return (long)(amount * m);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("LootManager").AddComponent<LootManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Tente d'ouvrir la box. Depense le cout si possible, tire un loot pondere.
    public OpenResult TryOpen(out int lootIndex)
    {
        lootIndex = -1;
        long cost = OpenCost;
        if (DuckCounter.Instance == null || !DuckCounter.Instance.CanAfford(cost))
            return OpenResult.NotEnough;

        DuckCounter.Instance.SpendDucks(cost);
        openCount++;

        lootIndex = RollWeighted();
        bool isNew = !obtained[lootIndex];
        if (isNew)
        {
            obtained[lootIndex] = true;
            duplicateStreak = 0;   // nouveau trophee : la chance bonus est consommee
        }
        else
        {
            duplicateStreak++;     // doublon : on augmente la chance des trophees manquants
        }

        OnBoxOpened?.Invoke(lootIndex, isNew);
        OnLootChanged?.Invoke(); // le cout a change (et eventuellement la collection)
        return isNew ? OpenResult.NewLoot : OpenResult.Duplicate;
    }

    // Tirage pondere. Les trophees DEJA obtenus gardent leur poids de base ; les trophees
    // MANQUANTS voient leur poids multiplie par le boost anti-malchance, qui grandit a
    // chaque doublon consecutif -> plus on accumule de doublons, plus on a de chances de
    // decrocher un nouveau trophee.
    private int RollWeighted()
    {
        float boost = 1f + duplicateStreak * DuplicatePityFactor;
        float total = 0f;
        for (int i = 0; i < Loots.Length; i++) total += WeightOf(i, boost);
        float r = UnityEngine.Random.value * total;
        for (int i = 0; i < Loots.Length; i++)
        {
            r -= WeightOf(i, boost);
            if (r <= 0f) return i;
        }
        return Loots.Length - 1;
    }

    private float WeightOf(int i, float boost)
        => obtained[i] ? Loots[i].weight : Loots[i].weight * boost;

    private static long ComputeCost(int count)
    {
        double c = BaseCost * Math.Pow(CostGrowth, count);
        if (c >= long.MaxValue) return long.MaxValue;
        return (long)c;
    }

    // ====== Sauvegarde ======

    public int[] GetObtainedFlags()
    {
        var arr = new int[obtained.Length];
        for (int i = 0; i < obtained.Length; i++) arr[i] = obtained[i] ? 1 : 0;
        return arr;
    }

    public void RestoreState(int savedOpenCount, int[] savedObtained)
    {
        openCount = Math.Max(0, savedOpenCount);
        duplicateStreak = 0;
        for (int i = 0; i < obtained.Length; i++)
            obtained[i] = savedObtained != null && i < savedObtained.Length && savedObtained[i] != 0;
        OnLootChanged?.Invoke();
    }

    public void ResetAll()
    {
        openCount = 0;
        duplicateStreak = 0;
        for (int i = 0; i < obtained.Length; i++) obtained[i] = false;
        OnLootChanged?.Invoke();
    }
}
