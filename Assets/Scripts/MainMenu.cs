using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Maison";
    [SerializeField] private string storySceneName = "Intro";

    [Header("Sounds")]
    [SerializeField] private AudioClip clickSound;
    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void OnPlayButton()
    {
        PlayClick();
        StartCoroutine(LoadSceneDelayed(gameSceneName));
    }

    public void OnStoryButton()
    {
        PlayClick();
        StartCoroutine(LoadSceneDelayed(storySceneName));
    }

    public void OnQuitButton()
    {
        PlayClick();
        StartCoroutine(QuitDelayed());
    }

    private void PlayClick()
    {
        if (audioSource != null && clickSound != null)
            audioSource.PlayOneShot(clickSound);
    }

    private IEnumerator LoadSceneDelayed(string sceneName)
    {
        yield return new WaitForSeconds(1f);
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator QuitDelayed()
    {
        yield return new WaitForSeconds(1f);
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}