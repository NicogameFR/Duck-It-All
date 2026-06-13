using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Maison";
    [SerializeField] private string storySceneName = "Intro";

    [Header("UI")]
    [Tooltip("Bouton 'Continuer' : grise automatiquement s'il n'existe aucune sauvegarde.")]
    [SerializeField] private Button continueButton;

    [Header("Sounds")]
    [SerializeField] private AudioClip clickSound;
    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        // "Continuer" : on branche le clic EN CODE (pas d'onClick a configurer dans
        // la scene) et on grise le bouton s'il n'existe aucune sauvegarde.
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueButton);
            continueButton.interactable = SaveSystem.HasSave();
        }
    }

    // Charge la derniere partie sauvegardee.
    public void OnContinueButton()
    {
        if (!SaveSystem.HasSave()) return;
        PlayClick();
        SaveSystem.LoadRequested = true;
        TutorialOverlay.ShowRequested = false;
        StartCoroutine(LoadSceneDelayed(gameSceneName));
    }

    // Demarre une nouvelle partie : efface la sauvegarde et affiche le tutoriel.
    public void OnNewGameButton()
    {
        PlayClick();
        SaveSystem.DeleteSave();
        SaveSystem.LoadRequested = false;
        TutorialOverlay.ShowRequested = true;
        StartCoroutine(LoadSceneDelayed(gameSceneName));
    }

    // Compatibilite : l'ancien bouton "Play" lance desormais une nouvelle partie.
    public void OnPlayButton() => OnNewGameButton();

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
