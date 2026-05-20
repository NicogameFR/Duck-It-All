using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro; 

public class GestionnaireIntro : MonoBehaviour
{
    [Header("Configuration UI")]
    public Image composantImage;
    public TextMeshProUGUI composantTexte;
    public Image ecranNoir; // Notre panneau noir pour les fondus

    [Header("Contenu de l'intro")]
    public Sprite[] mesImages;
    [TextArea(3, 5)] 
    public string[] mesTextes;

    [Header("Paramètres")]
    public float tempsAffichageImage = 4f; // Chaque couple image/texte reste 4 secondes
    public float vitesseFondu = 1f;       // Temps que prend le fondu (1 seconde)
    public string nomDeLaSceneSuivante = "Ferme";

    private int indexActuel = 0;

    void Start()
    {
        // On force l'écran noir à être totalement opaque au début du jeu
        SetAlpha(ecranNoir, 1f);

        if (mesImages.Length == mesTextes.Length && mesImages.Length > 0)
        {
            StartCoroutine(RoutineDiaporama());
        }
        else
        {
            Debug.LogError("Erreur : Tu n'as pas le même nombre d'images et de textes !");
        }
    }

    IEnumerator RoutineDiaporama()
    {
        while (indexActuel < mesImages.Length)
        {
            // 1. On configure les éléments de la diapo actuelle (pendant que c'est noir)
            composantImage.sprite = mesImages[indexActuel];
            composantTexte.text = mesTextes[indexActuel];

            // 2. Fondu au transparent (L'image et le texte apparaissent)
            yield return StartCoroutine(FaireUnFondu(1f, 0f));

            // 3. Attente de 4 secondes pendant que le joueur lit et regarde
            yield return new WaitForSeconds(tempsAffichageImage);

            // 4. Fondu au noir (L'image et le texte disparaissent)
            yield return StartCoroutine(FaireUnFondu(0f, 1f));

            // On passe à la diapo suivante
            indexActuel++;
        }

        // Fin du diaporama -> Chargement du jeu
        SceneManager.LoadScene(nomDeLaSceneSuivante);
    }

    // Le moteur mathématique de notre transition douce
    IEnumerator FaireUnFondu(float alphaDebut, float alphaFin)
    {
        float temps = 0f;
        while (temps < vitesseFondu)
        {
            temps += Time.deltaTime;
            float nouvelAlpha = Mathf.Lerp(alphaDebut, alphaFin, temps / vitesseFondu);
            SetAlpha(ecranNoir, nouvelAlpha);
            yield return null;
        }
        SetAlpha(ecranNoir, alphaFin); // Sécurité pour s'assurer d'être pile à la valeur de fin
    }

    // Petite fonction utilitaire pour modifier la transparence (l'Alpha) d'une image UI
    void SetAlpha(Image image, float valeurAlpha)
    {
        Color c = image.color;
        c.a = valeurAlpha;
        image.color = c;
    }
}