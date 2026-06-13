using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Centralise toute l'entree de production manuelle :
// - clic souris sur une machine manuelle (Quack-O-Matic),
// - touche E a proximite (appui simple + spam automatique au maintien).
// La valeur d'un clic = production du palier courant x multiplicateur global evolutif.
// Singleton auto-cree au lancement : rien a placer dans les scenes.
public class ClickController : MonoBehaviour
{
    public static ClickController Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("ClickController").AddComponent<ClickController>();
    }

    [SerializeField] private KeyCode interactionKey = KeyCode.E;
    [SerializeField] private float holdRepeatInterval = 0.1f; // cadence du spam quand E est maintenue (s)
    [SerializeField] private long clickMultiplier = 1;        // multiplicateur global de clic (evolutif, sauvegarde)

    private float holdTimer;

    // Multiplicateur applique a toute production manuelle. API d'evolution de la
    // valeur du clic (bonus futurs, prestige...) ; jamais < 1.
    public long ClickMultiplier
    {
        get => clickMultiplier;
        set => clickMultiplier = Math.Max(1L, value);
    }

    // Valeur actuelle d'un clic (pour l'UI) : production de la machine manuelle x multiplicateur.
    public long CurrentClickValue
    {
        get
        {
            var building = FindManualBuilding(requireRange: false);
            return building != null ? building.CurrentProduction() * clickMultiplier : clickMultiplier;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        HandleMouse();
        HandleInteractionKey();
    }

    // Clic souris : raycast 2D sous le curseur, production si machine manuelle construite.
    private void HandleMouse()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        // Ne pas produire quand on clique sur l'UI (boutons d'amelioration...).
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        var cam = Camera.main;
        if (cam == null) return;

        Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
        foreach (var col in Physics2D.OverlapPointAll(world))
        {
            var building = col.GetComponentInParent<Building>();
            if (building != null && building.ClickToProduce && building.IsManual && building.IsBuilt)
            {
                building.ProduceManual(clickMultiplier);
                break;
            }
        }
    }

    // Touche E : production immediate a l'appui, puis spam regulier au maintien.
    private void HandleInteractionKey()
    {
        var building = FindManualBuilding(requireRange: true);
        if (building == null)
        {
            holdTimer = 0f;
            return;
        }

        if (Input.GetKeyDown(interactionKey))
        {
            building.ProduceManual(clickMultiplier);
            holdTimer = 0f;
        }
        else if (Input.GetKey(interactionKey))
        {
            holdTimer += Time.deltaTime;
            while (holdTimer >= holdRepeatInterval)
            {
                holdTimer -= holdRepeatInterval;
                building.ProduceManual(clickMultiplier);
            }
        }
    }

    // Premiere machine manuelle construite de la scene (eventuellement a portee du joueur).
    private Building FindManualBuilding(bool requireRange)
    {
        for (int i = 0; i < Building.Actives.Count; i++)
        {
            var building = Building.Actives[i];
            if (building == null || !building.IsManual || !building.IsBuilt) continue;
            if (requireRange && !building.IsPlayerInRange) continue;
            return building;
        }
        return null;
    }
}
