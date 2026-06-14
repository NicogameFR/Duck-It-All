using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Complement du HUD compteur : production passive par seconde et progression
// vers le prochain deblocage de batiment.
// A placer sur le canvas du HUD (DuckCounterHUD). Tous les champs sont
// OPTIONNELS : ne cabler que ce dont la scene a besoin (null-safe partout).
public class DuckCounterUI : MonoBehaviour
{
    [Header("Production passive")]
    [SerializeField] private TMP_Text perSecondText;   // ex : "1.2 K c/s"

    [Header("Prochain deblocage")]
    [SerializeField] private TMP_Text nextUnlockText;  // ex : "Prochain : Poulailler (12 K / 30 K)"
    [SerializeField] private Image nextUnlockFill;     // Image en mode Filled (barre de progression)

    [SerializeField] private float refreshInterval = 0.25f; // cadence de rafraichissement (s)

    private float timer;
    private long lastTotal;

    private void OnEnable()
    {
        DuckCounter.OnTotalProducedChanged += HandleTotalChanged;
        if (DuckCounter.Instance != null)
            lastTotal = DuckCounter.Instance.TotalProduced;
        Refresh();
    }

    private void OnDisable()
    {
        DuckCounter.OnTotalProducedChanged -= HandleTotalChanged;
    }

    private void HandleTotalChanged(long total) => lastTotal = total;

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer < refreshInterval) return;
        timer = 0f;
        Refresh();
    }

    private void Refresh()
    {
        if (perSecondText != null)
        {
            long perSecond = BuildingManager.Instance != null ? BuildingManager.Instance.TotalIdlePerSecond : 0;
            perSecond = NeighborEvent.Apply(LootManager.ApplyProduction(RandomEventManager.Apply(perSecond))); // evenement + trophees + malus voisin
            perSecondText.text = $"{NumberFormatter.Format(perSecond)} c/s";
        }

        if (nextUnlockText == null && nextUnlockFill == null) return;

        if (UnlockManager.Instance != null && UnlockManager.Instance.TryGetNextUnlock(lastTotal, out var next))
        {
            if (nextUnlockText != null)
                nextUnlockText.text = $"Prochain : {next.displayName} ({NumberFormatter.Format(lastTotal)} / {NumberFormatter.Format(next.unlockThreshold)})";
            if (nextUnlockFill != null)
                nextUnlockFill.fillAmount = Mathf.Clamp01((float)((double)lastTotal / next.unlockThreshold));
        }
        else
        {
            if (nextUnlockText != null) nextUnlockText.text = "Tous les bâtiments sont débloqués !";
            if (nextUnlockFill != null) nextUnlockFill.fillAmount = 1f;
        }
    }
}
