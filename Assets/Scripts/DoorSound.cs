using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class DoorSound : MonoBehaviour
{
    public AudioClip doorClip;
    public string sceneName = "Maison";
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
        audioSource.PlayOneShot(doorClip);
        yield return new WaitForSeconds(doorClip.length);
        SceneManager.LoadScene(sceneName);
    }
}