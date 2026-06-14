// Volumes de reference centralises pour UNIFORMISER le mix sonore du jeu.
//
// Avant : chaque script jouait ses PlayOneShot a plein volume (1.0) et chaque scene
// reglait sa musique a une valeur differente (1.0 a la ferme, 0.08 a l'interieur...),
// ce qui donnait une ambiance desequilibree (pas du joueur assourdissants, musique de
// ferme qui couvre tout, etc.).
//
// Desormais :
//  - les sons ponctuels (PlayOneShot) passent leur volume via ces constantes ;
//  - les musiques / ambiances de fond (AudioSource des scenes et du prefab Duck) sont
//    reglees sur les memes valeurs de reference ci-dessous.
//
// Echelle indicative : 1.0 = plein volume. On garde la musique discrete (~0.15) pour
// laisser respirer les effets, et les effets repetitifs (pas) bien en dessous des
// effets "recompense" (amelioration, deblocage).
public static class GameAudio
{
    // --- Effets ponctuels (PlayOneShot) ---
    public const float Footstep = 0.35f;        // pas du joueur : joue en boucle rapide -> volontairement bas
    public const float Door = 0.55f;            // ouverture de porte / transition de scene
    public const float MachineInteract = 0.5f;  // interaction "produire" sur une machine
    public const float MachineUpgrade = 0.7f;   // achat d'amelioration (effet recompense)
    public const float BuildingProduce = 0.5f;  // production manuelle d'un batiment
    public const float BuildingUpgrade = 0.7f;  // construction / amelioration d'un batiment
    public const float UiClick = 0.6f;          // clic de menu / feedback
    public const float UiReward = 0.7f;         // deblocage / palier (feedback)

    // --- Boucles de fond (reglees sur les AudioSource des scenes / prefabs) ---
    public const float Music = 0.15f;           // musique de fond
    public const float Ambience = 0.18f;        // ambiances en boucle (nid, etc.)
}
