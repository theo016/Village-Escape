using UnityEngine;

public class AdaptiveMusicManager : MonoBehaviour
{
    [Header("Music Clips")]
    public AudioClip calmMusic;
    public AudioClip suspicionMusic;
    public AudioClip spottedMusic;

    [Header("Settings")]
    [Range(0f, 1f)] public float musicVolume = 0.45f;
    [Min(0.05f)] public float fadeDuration = 1.5f;
    [Range(0f, 100f)] public float suspicionThreshold = 0.01f;
    public float stateRefreshInterval = 0.2f;

    private AudioSource calmSource;
    private AudioSource suspicionSource;
    private AudioSource spottedSource;
    private PlayerDisguise playerDisguise;
    private GuardSuspicion[] guards;
    private float refreshTimer;

    private void Awake()
    {
        calmSource = CreateMusicSource(calmMusic);
        suspicionSource = CreateMusicSource(suspicionMusic);
        spottedSource = CreateMusicSource(spottedMusic);
    }

    private void Start()
    {
        CachePlayer();
        RefreshGuards();
    }

    private void Update()
    {
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer <= 0f)
        {
            CachePlayer();
            RefreshGuards();
            refreshTimer = Mathf.Max(0.05f, stateRefreshInterval);
        }

        int musicState = GetMusicState();
        float fadeSpeed = musicVolume / Mathf.Max(0.05f, fadeDuration);
        float deltaTime = Time.unscaledDeltaTime;

        FadeSource(calmSource, musicState == 0 ? musicVolume : 0f, fadeSpeed, deltaTime);
        FadeSource(suspicionSource, musicState == 1 ? musicVolume : 0f, fadeSpeed, deltaTime);
        FadeSource(spottedSource, musicState == 2 ? musicVolume : 0f, fadeSpeed, deltaTime);
    }

    private AudioSource CreateMusicSource(AudioClip clip)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.volume = 0f;

        if (clip != null)
            source.Play();

        return source;
    }

    private void CachePlayer()
    {
        if (playerDisguise != null)
            return;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            playerDisguise = playerObject.GetComponent<PlayerDisguise>();
    }

    private void RefreshGuards()
    {
        guards = FindObjectsByType<GuardSuspicion>(FindObjectsSortMode.None);
    }

    private int GetMusicState()
    {
        if (playerDisguise != null && playerDisguise.IsDisguised)
            return 0;

        float highestSuspicion = 0f;
        bool fullySpotted = false;

        if (guards != null)
        {
            foreach (GuardSuspicion guard in guards)
            {
                if (guard == null || !guard.isActiveAndEnabled)
                    continue;

                if (guard.IsFullySpotted)
                {
                    fullySpotted = true;
                    break;
                }

                highestSuspicion = Mathf.Max(highestSuspicion, guard.Suspicion);
            }
        }

        if (fullySpotted)
            return 2;

        if (highestSuspicion > suspicionThreshold)
            return 1;

        return 0;
    }

    private void FadeSource(AudioSource source, float targetVolume, float speed, float deltaTime)
    {
        if (source == null || source.clip == null)
            return;

        if (!source.isPlaying)
            source.Play();

        source.volume = Mathf.MoveTowards(source.volume, targetVolume, speed * deltaTime);
    }
}
