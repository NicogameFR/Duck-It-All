using UnityEngine;

/// Plays a looping sprite animation on the SpriteRenderer.
/// The current frame set is provided by Building (one set per tier),
/// so the building's animation changes as it is upgraded.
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
