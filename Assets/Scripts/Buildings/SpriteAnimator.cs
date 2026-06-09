using UnityEngine;

// Joue une animation de sprites en boucle sur le SpriteRenderer.
// Le jeu de frames courant est fourni par Building (un jeu par palier),
// donc l'animation du batiment change quand on l'ameliore.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [SerializeField] private float framesPerSecond = 6f;

    private SpriteRenderer sr;
    private Sprite[] frames;
    private float timer;
    private int index;

    private void Awake() => sr = GetComponent<SpriteRenderer>();

    public void SetFrames(Sprite[] newFrames)
    {
        frames = newFrames;
        index = 0;
        timer = 0f;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr != null && frames != null && frames.Length > 0 && frames[0] != null)
            sr.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null || frames.Length < 2 || framesPerSecond <= 0f || sr == null) return;
        timer += Time.deltaTime;
        float step = 1f / framesPerSecond;
        if (timer >= step)
        {
            timer -= step;
            index = (index + 1) % frames.Length;
            if (frames[index] != null) sr.sprite = frames[index];
        }
    }
}
