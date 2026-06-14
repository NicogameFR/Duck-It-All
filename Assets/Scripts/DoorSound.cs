using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class DoorSound : MonoBehaviour
{
    public AudioClip doorClip;
    public string sceneName = "Maison";
    public string doorID = ""; // 👈 NEW: set this in Inspector per door
    private AudioSource audioSource;
    private bool triggered = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !triggered)
        {
            triggered = true;
            StartCoroutine(PlayAndLoad());
        }
    }

    IEnumerator PlayAndLoad()
    {
        audioSource.PlayOneShot(doorClip, GameAudio.Door);
        SpawnManager.lastDoor = doorID; // 👈 NEW: remember which door was used
        yield return new WaitForSeconds(doorClip.length);
        SceneManager.LoadScene(sceneName);
    }
}