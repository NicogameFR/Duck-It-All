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
    public float tempsLecture = 2.5f;     // Temps de lecture APRÈS que le texte soit écrit
    public float vitesseFondu = 1f;       // Durée d'un fondu (en secondes)
    public float vitesseFrappe = 35f;     // Caractères écrits par seconde (machine à écrire)
    public string nomDeLaSceneSuivante = "Maison";

    private int indexActuel = 0;

    void Start()
    {
        // L'écran est totalement noir au lancement
        SetAlpha(ecranNoir, 1f);

        // Contour + ombre pour rester lisible sur n'importe quel fond
        AppliquerLisibilite();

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
            // 1. On prépare la diapo pendant que l'écran est encore noir
            composantImage.sprite = mesImages[indexActuel];
            composantTexte.text = mesTextes[indexActuel];
            composantTexte.maxVisibleCharacters = 0; // on cache tout le texte
            composantTexte.ForceMeshUpdate();         // calcule le nombre de caractères

            // 2. Fondu d'ouverture : l'image apparaît (le texte est encore invisible)
            yield return StartCoroutine(FaireUnFondu(1f, 0f));

            // 3. Effet machine à écrire : le texte s'écrit lettre par lettre
            yield return StartCoroutine(EffetMachineAEcrire());

            // 4. Petite pause pour laisser le temps de lire la phrase complète
            yield return new WaitForSeconds(tempsLecture);

            // 5. Fondu de fermeture : tout disparaît
            yield return StartCoroutine(FaireUnFondu(0f, 1f));

            indexActuel++;
        }

        // Fin du diaporama -> simple retour vers la scene suivante (le menu principal).
        // L'histoire ne touche pas a la partie : ni reset, ni tutoriel.
        SceneManager.LoadScene(nomDeLaSceneSuivante);
    }

    // Révèle les caractères un à un en jouant sur maxVisibleCharacters
    IEnumerator EffetMachineAEcrire()
    {
        int nbCaracteres = composantTexte.textInfo.characterCount;
        float delai = (vitesseFrappe > 0f) ? 1f / vitesseFrappe : 0f;

        for (int visibles = 1; visibles <= nbCaracteres; visibles++)
        {
            composantTexte.maxVisibleCharacters = visibles;
            yield return new WaitForSeconds(delai);
        }

        // Sécurité : on s'assure que toute la phrase est bien affichée
        composantTexte.maxVisibleCharacters = nbCaracteres;
    }

    // Le moteur de transition douce (fondu de l'écran noir)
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
        SetAlpha(ecranNoir, alphaFin);
    }

    // Ajoute un contour noir + une ombre portée au texte pour qu'il reste
    // lisible quelle que soit l'image de fond (ciel clair, herbe, etc.).
    // On modifie une INSTANCE du matériau (fontMaterial), pas le matériau partagé.
    void AppliquerLisibilite()
    {
        if (composantTexte == null) return;

        Material mat = composantTexte.fontMaterial;

        // Contour noir : détache nettement les lettres des fonds clairs
        mat.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);

        // Ombre portée douce (underlay) pour le relief
        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.75f));
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.8f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.2f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.35f);
    }

    // Modifie la transparence (Alpha) d'une image UI
    void SetAlpha(Image image, float valeurAlpha)
    {
        Color c = image.color;
        c.a = valeurAlpha;
        image.color = c;
    }
}
