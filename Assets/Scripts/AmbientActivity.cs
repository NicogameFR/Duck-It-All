using UnityEngine;

// Arbitre partage des "animations d'ambiance" qui reclament l'attention du joueur
// (evenements aleatoires de la ferme, canard dore...). Objectif : eviter qu'elles
// s'activent TOUTES EN MEME TEMPS et submergent le joueur d'informations.
//
// Regle : une seule activite a la fois, plus un temps de repos minimal entre la fin
// de l'une et le debut de la suivante. Chaque systeme appelle CanStart() avant de se
// declencher, puis encadre sa duree de vie par NotifyStarted() / NotifyEnded().
//
// Etat statique (dure le temps de l'application) : remis a zero par une nouvelle partie.
public static class AmbientActivity
{
    // Repos minimal (s) entre deux animations d'ambiance -> laisse respirer le joueur.
    public const float MinGap = 12f;

    private static int activeCount;
    private static float lastEndTime = -999f;

    public static bool IsBusy => activeCount > 0;

    // Vrai si rien n'est actif ET que le temps de repos depuis la derniere est ecoule.
    public static bool CanStart()
        => activeCount == 0 && Time.unscaledTime - lastEndTime >= MinGap;

    public static void NotifyStarted() => activeCount++;

    public static void NotifyEnded()
    {
        activeCount = Mathf.Max(0, activeCount - 1);
        if (activeCount == 0) lastEndTime = Time.unscaledTime;
    }

    // Remise a plat (nouvelle partie) : evite toute derive du compteur entre parties.
    public static void Reset()
    {
        activeCount = 0;
        lastEndTime = -999f;
    }
}
