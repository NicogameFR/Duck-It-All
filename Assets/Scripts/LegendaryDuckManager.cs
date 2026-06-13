using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Canards legendaires : pendant la partie, un canard rare apparait aleatoirement sur la
// map, pres du joueur. James doit aller le ramasser A PIED (contact) ; il accorde alors
// un bonus de canards proportionnel a l'avancement (~+10k tot, +1M plus tard).
// Le visuel est un PLACEHOLDER genere en code (cercle dore) -> a remplacer par un sprite
// de canard. Auto-bootstrappe : rien a poser dans les scenes.
public class LegendaryDuckManager : MonoBehaviour
{
    public static LegendaryDuckManager Instance { get; private set; }

    // Scenes ou le canard peut apparaitre (zones ou le joueur se deplace a pied).
    private static readonly HashSet<string> SpawnScenes = new HashSet<string> { "Maison", "Ferme" };

    private const float FirstDelayMin = 35f, FirstDelayMax = 70f;
    private const float RespawnMin = 60f, RespawnMax = 120f;
    private const float DuckLifetime = 30f; // s avant que le canard ne s'envole

    private float timer;
    private bool wasAlive;
    private GameObject currentDuck;
    private Sprite placeholder;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("LegendaryDuckManager").AddComponent<LegendaryDuckManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        timer = UnityEngine.Random.Range(FirstDelayMin, FirstDelayMax);
        placeholder = MakePlaceholderSprite();
    }

    private void Update()
    {
        if (!SpawnScenes.Contains(SceneManager.GetActiveScene().name)) return;

        if (currentDuck != null) { wasAlive = true; return; }

        if (wasAlive) // le canard vient de disparaitre (ramasse / envole / changement de scene)
        {
            wasAlive = false;
            timer = UnityEngine.Random.Range(RespawnMin, RespawnMax);
        }

        timer -= Time.deltaTime;
        if (timer <= 0f)
            SpawnDuck();
    }

    private void SpawnDuck()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) { timer = 3f; return; } // pas de joueur -> on reessaie bientot

        Vector2 dir = UnityEngine.Random.insideUnitCircle.normalized;
        if (dir == Vector2.zero) dir = Vector2.right;
        float dist = UnityEngine.Random.Range(3f, 5f);
        Vector3 pos = player.transform.position + (Vector3)(dir * dist);
        pos.z = 0f;

        var go = new GameObject("LegendaryDuck");
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = placeholder;
        sr.sortingLayerName = "Entities";
        sr.sortingOrder = 100;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.8f;

        var duck = go.AddComponent<LegendaryDuck>();
        duck.lifetime = DuckLifetime;

        currentDuck = go;
        wasAlive = true;

        if (FeedbackManager.Instance != null)
        {
            FeedbackManager.Instance.ShowPopup("Un canard legendaire est apparu ! Va le chercher a pied !");
            FeedbackManager.Instance.SpawnFloatingText("Canard legendaire !", pos + Vector3.up * 0.8f,
                new Color(1f, 0.85f, 0.2f));
        }
    }

    // Placeholder : cercle dore a contour sombre, genere en code (PPU 16 -> ~1.5 unite).
    private static Sprite MakePlaceholderSprite()
    {
        const int size = 24;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var gold = new Color(1f, 0.85f, 0.2f, 1f);
        var dark = new Color(0.2f, 0.12f, 0f, 1f);
        var center = new Vector2(size / 2f, size / 2f);
        float r = size * 0.46f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                Color c = d > r ? Color.clear : (d > r - 2f ? dark : gold);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }
}

// Le canard legendaire pose sur la map : leger flottement, ramassage au contact du
// joueur (bonus proportionnel a l'avancement), disparition apres un delai.
[RequireComponent(typeof(Collider2D))]
public class LegendaryDuck : MonoBehaviour
{
    [HideInInspector] public float lifetime = 30f;

    private Vector3 basePos;
    private float age;
    private bool taken;

    private void Start() => basePos = transform.position;

    private void Update()
    {
        age += Time.deltaTime;
        transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.15f); // flottement
        if (age >= lifetime)
            Destroy(gameObject); // il s'envole
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.CompareTag("Player")) return;
        taken = true;

        long bonus = ComputeBonus();
        if (DuckCounter.Instance != null)
            DuckCounter.Instance.AddDucks(bonus);

        var fb = FeedbackManager.Instance;
        if (fb != null)
        {
            fb.ShowPopup($"Canard legendaire attrape ! +{NumberFormatter.Format(bonus)} canards !");
            fb.SpawnFloatingText($"+{NumberFormatter.Format(bonus)}", transform.position + Vector3.up * 0.5f,
                new Color(1f, 0.85f, 0.2f));
            fb.Shake(0.25f);
        }
        Destroy(gameObject);
    }

    // ~2% du total produit, au moins 10 000 -> grandit avec l'avancement (+10k tot, +1M plus tard).
    private long ComputeBonus()
    {
        long total = DuckCounter.Instance != null ? DuckCounter.Instance.TotalProduced : 0;
        return Math.Max(10000L, total / 50L);
    }
}
