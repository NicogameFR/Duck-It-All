using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

// Porte : charge une autre scene quand le joueur entre dans le trigger. Memorise la
// scene de depart pour que DoorSpawnManager replace le joueur DEVANT la porte
// correspondante a l'arrivee (au lieu du point de spawn par defaut de la scene).
public class DoorSound : MonoBehaviour
{
    public AudioClip doorClip;
    public string sceneName = "Maison";

    [Tooltip("Decalage du point d'apparition par rapport a la porte : le joueur arrive ICI quand il entre dans cette scene par cette porte.")]
    public Vector2 exitOffset = new Vector2(0f, -2f);

    private AudioSource audioSource;
    private bool triggered;

    public string SceneName => sceneName;
    public Vector3 SpawnPosition => transform.position + (Vector3)exitOffset;

    private void Start() => audioSource = GetComponent<AudioSource>();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        triggered = true;
        DoorSpawnManager.ComeFromScene = SceneManager.GetActiveScene().name; // memorise d'ou l'on part
        StartCoroutine(PlayAndLoad());
    }

    // Re-arme la porte quand le joueur s'en eloigne (apres une teleportation d'arrivee,
    // evite de recharger la scene immediatement).
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) triggered = false;
    }

    // Bloque la porte jusqu'a ce que le joueur la quitte (appele par DoorSpawnManager
    // si on apparait pile sur le trigger de la porte).
    public void SuppressUntilExit() => triggered = true;

    private IEnumerator PlayAndLoad()
    {
        if (audioSource != null && doorClip != null)
        {
            audioSource.PlayOneShot(doorClip);
            yield return new WaitForSeconds(doorClip.length);
        }
        SceneManager.LoadScene(sceneName);
    }
}
