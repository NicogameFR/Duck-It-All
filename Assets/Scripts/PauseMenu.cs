using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class PauseMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject pauseMenuPanel;

    [Header("Sounds")]
    [SerializeField] private AudioClip pauseSound;
    [SerializeField] private AudioClip clickSound;
    private AudioSource audioSource;

    private bool isPaused = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        pauseMenuPanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        pauseMenuPanel.SetActive(true);
        Time.timeScale = 0f;
        isPaused = true;
        if (audioSource != null && pauseSound != null)
            audioSource.PlayOneShot(pauseSound);
    }

    public void Resume()
    {
        PlayClick();
        pauseMenuPanel.SetActive(false);
        Time.timeScale = 1f;
        isPaused = false;
    }

    public void GoToMainMenu()
    {
        PlayClick();
        Time.timeScale = 1f;
        StartCoroutine(LoadMenuDelayed());
    }

    public void QuitGame()
    {
        PlayClick();
        StartCoroutine(QuitDelayed());
    }

    private void PlayClick()
    {
        if (audioSource != null && clickSound != null)
            audioSource.PlayOneShot(clickSound);
    }

    private IEnumerator LoadMenuDelayed()
    {
        yield return new WaitForSeconds(0.3f);
        SceneManager.LoadScene("mainMenu");
    }

    private IEnumerator QuitDelayed()
    {
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}