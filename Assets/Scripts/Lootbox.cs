using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

// La lootbox a canard posee dans la scene Ferme. Cliquer dessus tente une ouverture
// (depense des canards selon le cout courant). Le libelle (cout + progression) ne
// s'affiche QUE lorsque le joueur s'approche, et flotte AU-DESSUS du coffre.
// Requiert un Collider2D pour recevoir le clic.
[RequireComponent(typeof(Collider2D))]
public class Lootbox : MonoBehaviour
{
    [Header("Libelle")]
    [SerializeField] private float labelHeight = 1.7f;   // hauteur du texte au-dessus du coffre (local)
    [SerializeField] private float labelFontSize = 2.6f;
    [SerializeField] private float showDistance = 3f;    // distance d'apparition du texte

    private TextMeshPro label;
    private Transform player;

    private static readonly Color Gray = new Color(0.8f, 0.8f, 0.8f);

    private void Awake()
    {
        BuildLabel();
    }

    private void Update()
    {
        // Le texte n'apparait que quand le joueur est proche.
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        bool near = player != null &&
            Vector2.Distance(player.position, transform.position) <= showDistance;

        if (label != null && label.gameObject.activeSelf != near)
            label.gameObject.SetActive(near);

        if (near) RefreshLabel();
    }

    private void OnMouseDown()
    {
        // Ignore le clic s'il passe par l'UI (boutons...).
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;
        Open();
    }

    private void Open()
    {
        var mgr = LootManager.Instance;
        var fb = FeedbackManager.Instance;
        if (mgr == null) return;

        long costBefore = mgr.OpenCost;
        var result = mgr.TryOpen(out int idx);

        switch (result)
        {
            case LootManager.OpenResult.NotEnough:
                if (fb != null)
                    fb.ShowPopup($"Coffre : pas assez de canards (coût : {NumberFormatter.Format(costBefore)})");
                break;

            case LootManager.OpenResult.NewLoot:
            {
                var loot = LootManager.Loots[idx];
                string msg = $"Nouveau trophée : {loot.name} [{LootManager.RarityName(loot.rarity)}] ! +{Mathf.RoundToInt(loot.productionBonus * 100f)}% production";
                if (fb != null)
                {
                    fb.ShowPopup(msg);
                    fb.SpawnFloatingText("Nouveau trophée !", transform.position + Vector3.up * labelHeight,
                        LootManager.RarityColor(loot.rarity));
                    fb.Shake(0.2f);
                }
                break;
            }

            case LootManager.OpenResult.Duplicate:
                // Pas de popup pour les doublons (on allege l'affichage) : juste un
                // petit texte flottant au-dessus du coffre.
                if (fb != null)
                    fb.SpawnFloatingText("Doublon...", transform.position + Vector3.up * labelHeight, Gray);
                break;
        }

        RefreshLabel();
    }

    private void RefreshLabel()
    {
        if (label == null) return;
        var mgr = LootManager.Instance;
        long cost = mgr != null ? mgr.OpenCost : 0;
        int got = mgr != null ? mgr.ObtainedCount : 0;
        label.text = $"<b>Coffre à canard</b>\nCoût : {NumberFormatter.Format(cost)}  ({got}/{LootManager.Loots.Length})\n<size=75%>clic pour ouvrir</size>";
    }

    private void BuildLabel()
    {
        var go = new GameObject("LootboxLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, labelHeight, 0f);

        label = go.AddComponent<TextMeshPro>();
        label.fontSize = labelFontSize;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Bottom; // le texte "pousse" vers le haut depuis le point d'ancrage
        label.color = Color.white;
        label.enableWordWrapping = false;
        label.rectTransform.sizeDelta = new Vector2(10f, 4f);
        label.rectTransform.pivot = new Vector2(0.5f, 0f); // ancre en bas -> tout le texte est au-dessus du point
        LabelStyle.ApplyReadability(label); // meme contour + ombre que les labels du musee
        var mr = label.GetComponent<MeshRenderer>();
        mr.sortingLayerName = "Default"; // au-dessus des decors
        mr.sortingOrder = 200; // au-dessus des decors

        go.SetActive(false); // cache tant que le joueur n'est pas proche
    }
}
