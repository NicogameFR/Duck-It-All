using UnityEngine;

public class FootstepController : MonoBehaviour
{
    [Header("Footstep Sounds")]
    public AudioClip grassFootstep;
    public AudioClip dirtFootstep;
    public AudioClip woodFootstep;
    public AudioClip nestFootstep;

    [Header("Settings")]
    public float footstepInterval = 0.4f;

    private AudioSource audioSource;
    private Rigidbody2D rb;
    private float footstepTimer;
    private string currentTerrain = "Grass";

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        bool isMoving = rb.velocity.magnitude > 0.1f;
        if (isMoving)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                PlayFootstep();
                footstepTimer = footstepInterval;
            }
        }
        else footstepTimer = 0f;
    }

    void PlayFootstep()
    {
        AudioClip clip = grassFootstep;
        switch (currentTerrain)
        {
            case "Dirt": clip = dirtFootstep; break;
            case "Wood": clip = woodFootstep; break;
            case "Nest": clip = nestFootstep; break;
        }
        if (clip != null)
            audioSource.PlayOneShot(clip, GameAudio.Footstep);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("DirtZone")) currentTerrain = "Dirt";
        if (other.CompareTag("WoodZone")) currentTerrain = "Wood";
        if (other.CompareTag("NestZone")) currentTerrain = "Nest";
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("DirtZone") || 
            other.CompareTag("WoodZone") || 
            other.CompareTag("NestZone"))
            currentTerrain = "Grass";
    }
}