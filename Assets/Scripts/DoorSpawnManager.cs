using UnityEngine;
using UnityEngine.SceneManagement;

// Replace le joueur DEVANT la bonne porte apres une transition de scene : a l'arrivee,
// on apparait devant la porte qui mene a la scene d'ou l'on vient (la porte d'entree du
// batiment qu'on vient de quitter). Auto-bootstrappe : rien a poser dans les scenes.
public static class DoorSpawnManager
{
    // Scene quittee (positionnee par DoorSound juste avant de charger).
    public static string ComeFromScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string from = ComeFromScene;
        ComeFromScene = null;
        if (string.IsNullOrEmpty(from)) return; // pas venu par une porte (ex : depuis le menu)

        // Porte de la scene courante qui ramene vers la scene d'ou l'on vient.
        DoorSound target = null;
        foreach (var door in Object.FindObjectsByType<DoorSound>(FindObjectsSortMode.None))
        {
            if (door.SceneName == from) { target = door; break; }
        }
        if (target == null) return;

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        player.transform.position = target.SpawnPosition;

        // Si on apparait dans le trigger de la porte, on l'empeche de recharger tout de
        // suite (elle se re-arme quand le joueur s'en eloigne).
        var col = target.GetComponent<Collider2D>();
        if (col != null && col.OverlapPoint(player.transform.position))
            target.SuppressUntilExit();
    }
}
