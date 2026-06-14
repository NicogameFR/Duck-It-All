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
        // la scene) et on grise le bouton s'il n'existe aucune sauvegarde sur disque.
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueButton);
            continueButton.interactable = SaveManager.HasSave();
        }
    }

    // Charge la derniere partie sauvegardee (SaveManager restaure l'etat).
    public void OnContinueButton()
    {
        if (!SaveManager.HasSave()) return;
        PlayClick();
        if (SaveManager.Instance != null) SaveManager.Instance.ReloadSave();
        TutorialOverlay.ShowRequested = false;
        StartCoroutine(LoadSceneDelayed(gameSceneName));
    }

    // Nouvelle partie : efface la sauvegarde, remet tout a zero et affiche le tutoriel.
    public void OnNewGameButton()
    {
        PlayClick();
        if (SaveManager.Instance != null) SaveManager.Instance.StartNewGame();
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
            audioSource.PlayOneShot(clickSound, GameAudio.UiClick);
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
