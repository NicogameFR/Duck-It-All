using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Event "voisin moqueur" : de temps en temps, un voisin malveillant debarque sur la
// ferme pour se moquer de James. TANT QU'IL EST LA, la production de TOUTES les machines
// est reduite (malus global). Pour revenir a la normale, le joueur doit aller lui CASSER
// LA FIGURE : s'approcher du voisin et CLIQUER dessus.
//
// A POSER DANS LA SCENE FERME : place ce composant sur un GameObject vide et renseigne le
// sprite + la position d'apparition dans l'Inspector. Le voisin est cree au runtime.
public class NeighborEvent : MonoBehaviour
{
    // ---- Facteur de production global lu par la chaine de production (Building /
    // BuildingManager / HUD). 1 = normal ; < 1 quand le voisin est present. ----
    public static float ProductionFactor { get; private set; } = 1f;

    internal static void ApplyMalus(float factor) => ProductionFactor = Mathf.Clamp01(factor);
    internal static void ClearMalus() => ProductionFactor = 1f;

    // Applique le malus a une quantite produite (jamais 0 quand on produit : ca ralentit
    // mais ne stoppe pas completement).
    public static long Apply(long amount)
    {
        if (amount <= 0) return amount;
        float f = ProductionFactor;
        if (f > 0.999f) return amount;
        long r = (long)(amount * f);
        return r < 1 ? 1 : r;
    }

    [Header("Apparition")]
    public string spawnSceneName = "Ferme";
    [Tooltip("Position d'apparition du voisin dans la scene.")]
    public Vector2 spawnPosition = new Vector2(3.5f, -25f);
    public float firstDelayMin = 30f;
    public float firstDelayMax = 60f;
    [Tooltip("Delai avant qu'un nouveau voisin revienne, apres en avoir chasse un.")]
    public float respawnMin = 90f;
    public float respawnMax = 180f;

    [Header("Malus de production (tant que le voisin est la)")]
    [Tooltip("0.5 = production divisee par 2 sur TOUTES les machines.")]
    [Range(0f, 1f)] public float productionMalus = 0.5f;

    [Header("Interaction")]
    [Tooltip("Distance max du joueur pour pouvoir lui casser la figure.")]
    public float punchRange = 2.5f;

    [Header("Vol de canards (si le voisin n'est pas chasse a temps)")]
    [Tooltip("Delai (s) avant que le voisin ne vole une partie des canards et s'enfuie.")]
    public float stealDelay = 30f;
    [Range(0f, 1f)]
    [Tooltip("Fraction du solde de canards volee si le joueur ne reagit pas (0.5 = 50%).")]
    public float stealFraction = 0.5f;

    [Header("Visuel")]
    public Sprite voisinSprite;
    public float voisinScale = 1f;
    public string sortingLayer = "Entities";
    public int sortingOrder = 0;
    [Tooltip("Taille de la zone cliquable autour du voisin (unites monde).")]
    public Vector2 colliderSize = new Vector2(1.5f, 2.5f);

    private float timer;
    private GameObject currentVoisin;

    private void Start()
    {
        timer = UnityEngine.Random.Range(firstDelayMin, firstDelayMax);
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != spawnSceneName) return;
        if (currentVoisin != null) return; // deja present, on attend qu'il se fasse chasser

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            Spawn();
            timer = UnityEngine.Random.Range(respawnMin, respawnMax);
        }
    }

    private void Spawn()
    {
        var go = new GameObject("Voisin");
        go.transform.position = new Vector3(spawnPosition.x, spawnPosition.y, 0f);
        go.transform.localScale = Vector3.one * Mathf.Max(0.01f, voisinScale);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = voisinSprite;
        if (!string.IsNullOrEmpty(sortingLayer)) sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = colliderSize;

        var n = go.AddComponent<Neighbor>();
        n.Configure(productionMalus, punchRange, stealDelay, stealFraction);

        currentVoisin = go;

        if (FeedbackManager.Instance != null)
        {
            FeedbackManager.Instance.ShowPopup("Un voisin vient se moquer de ta ferme ! Va vite lui casser la figure, sinon il te volera la moitié de tes canards !");
            FeedbackManager.Instance.SpawnFloatingText("Production réduite !",
                go.transform.position + Vector3.up * 2f, new Color(1f, 0.5f, 0.4f));
        }
    }
}

// Le voisin pose sur la map. Applique le malus global tant qu'il est present. Le joueur
// le chasse en CLIQUANT dessus a proximite (lui casser la figure). La production revient a
// la normale a sa disparition (defaite ou changement de scene).
[RequireComponent(typeof(Collider2D))]
public class Neighbor : MonoBehaviour
{
    private float punchRange = 2.5f;
    private float stealDelay = 30f;
    private float stealFraction = 0.5f;
    private Transform player;
    private bool resolved;     // chasse OU a deja vole : empeche toute double resolution
    private Vector3 basePos;
    private float age;
    private TextMeshPro hint;

    public void Configure(float malus, float punchRange, float stealDelay, float stealFraction)
    {
        this.punchRange = Mathf.Max(0.5f, punchRange);
        this.stealDelay = Mathf.Max(1f, stealDelay);
        this.stealFraction = Mathf.Clamp01(stealFraction);
        NeighborEvent.ApplyMalus(malus);
        BuildHint();
    }

    private void Start() => basePos = transform.position;

    private void Update()
    {
        // Petit dandinement narquois pour attirer l'oeil.
        transform.position = basePos + Vector3.right * (Mathf.Sin(Time.time * 4f) * 0.06f);

        if (resolved) return;

        // Compte a rebours : s'il n'est pas chasse a temps, il vole les canards et s'enfuit.
        age += Time.deltaTime;
        UpdateHint(stealDelay - age);
        if (age >= stealDelay)
            Steal();
    }

    private void OnMouseDown()
    {
        if (resolved) return;
        var p = Player();
        if (p == null) return;

        if (Vector2.Distance(p.position, transform.position) > punchRange)
        {
            FeedbackManager.Instance?.SpawnFloatingText("Trop loin ! Approche-toi.",
                transform.position + Vector3.up * 1.6f, new Color(1f, 0.8f, 0.4f));
            return;
        }
        Beat();
    }

    private void Beat()
    {
        resolved = true;
        NeighborEvent.ClearMalus();

        var fb = FeedbackManager.Instance;
        if (fb != null)
        {
            fb.ShowPopup("Tu as remis le voisin à sa place ! Production rétablie.");
            fb.SpawnFloatingText("BAM !", transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.3f));
            fb.Shake(0.3f);
        }
        Destroy(gameObject);
    }

    // Le joueur n'a pas reagi a temps : le voisin vole une partie des canards et s'enfuit.
    private void Steal()
    {
        resolved = true;
        NeighborEvent.ClearMalus();

        long stolen = 0;
        if (DuckCounter.Instance != null)
        {
            stolen = (long)(DuckCounter.Instance.GetCount() * stealFraction);
            if (stolen > 0) DuckCounter.Instance.SpendDucks(stolen);
        }

        var fb = FeedbackManager.Instance;
        if (fb != null)
        {
            int pct = Mathf.RoundToInt(stealFraction * 100f);
            fb.ShowPopup($"Trop tard ! Le voisin t'a volé {NumberFormatter.Format(stolen)} canards ({pct}%) et s'enfuit en ricanant.");
            fb.SpawnFloatingText($"-{NumberFormatter.Format(stolen)}", transform.position + Vector3.up * 1.2f, new Color(1f, 0.4f, 0.4f));
            fb.Shake(0.35f);
        }
        Destroy(gameObject);
    }

    // Securite : quoi qu'il arrive (defaite, changement de scene), on enleve le malus.
    private void OnDestroy() => NeighborEvent.ClearMalus();

    private Transform Player()
    {
        if (player == null)
        {
            var g = GameObject.FindGameObjectWithTag("Player");
            if (g != null) player = g.transform;
        }
        return player;
    }

    // Petit panneau "Casse-moi la figure !" flottant au-dessus du voisin (meme style lisible
    // que les labels du musee / du coffre).
    private void BuildHint()
    {
        var go = new GameObject("Hint");
        var tmp = go.AddComponent<TextMeshPro>();
        if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
            tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = "Casse-moi la figure !";
        tmp.fontSize = 2.4f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Bottom;
        tmp.color = new Color(1f, 0.6f, 0.45f);
        tmp.enableWordWrapping = false;
        tmp.rectTransform.sizeDelta = new Vector2(10f, 3f);
        tmp.rectTransform.pivot = new Vector2(0.5f, 0f);
        LabelStyle.ApplyReadability(tmp);
        var mr = tmp.GetComponent<MeshRenderer>();
        mr.sortingLayerName = "Entities";
        mr.sortingOrder = 300;

        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        hint = tmp;
    }

    // Affiche le temps restant avant le vol (rouge dans les 5 dernieres secondes).
    private void UpdateHint(float left)
    {
        if (hint == null) return;
        int s = Mathf.Max(0, Mathf.CeilToInt(left));
        hint.text = $"Casse-moi la figure ! ({s} s)";
        hint.color = s <= 5 ? new Color(1f, 0.3f, 0.3f) : new Color(1f, 0.6f, 0.45f);
    }
}
