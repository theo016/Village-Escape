
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(CharacterController))]
public class PlayerFootsteps : MonoBehaviour
{
    [Header("Audio Clips")]
    public AudioClip grassFootsteps;
    public AudioClip woodFootsteps;
    public AudioClip waterFootsteps;

    [Header("Footstep Timing")]
    public float walkInterval = 0.48f;
    public float sprintInterval = 0.30f;
    public float crouchInterval = 0.75f;

    [Header("Volume")]
    public float walkVolume = 0.55f;
    public float sprintVolume = 0.9f;
    public float crouchVolume = 0.18f;

    [Header("Surface Volume Multipliers")]
    public float grassVolumeMultiplier = 1.25f;
    public float woodVolumeMultiplier = 0.8f;
    public float waterVolumeMultiplier = 1f;

    [Header("Ground Detection")]
    public float groundCheckDistance = 2f;

    [Header("Water Detection")]
    public Transform waterSurface;
    public float waterHeightTolerance = 0.1f;

    [Header("Underwater Ambience")]
    public AudioClip underwaterAmbienceClip;

    private AudioSource underwaterSource;

    private AudioSource audioSource;
    private CharacterController characterController;
    private FirstPersonController playerController;

    private float stepTimer = 0f;

    private string currentSurface = "";

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        characterController =
            GetComponent<CharacterController>();

        playerController =
            GetComponent<FirstPersonController>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;

        underwaterSource = gameObject.AddComponent<AudioSource>();

        underwaterSource.clip = underwaterAmbienceClip;
        underwaterSource.playOnAwake = false;
        underwaterSource.loop = true;
        underwaterSource.volume = 0.4f;
        underwaterSource.spatialBlend = 0f;

        underwaterSource.Stop();
    }


    void Update()
    {
        
        string detectedSurface;
        AudioClip selectedClip = GetGroundSound(out detectedSurface);

        
        if (detectedSurface == "Seabed")
        {
            
            audioSource.Stop();
            stepTimer = 0f;

            
            if (underwaterSource != null &&
                underwaterAmbienceClip != null &&
                !underwaterSource.isPlaying)
            {
                underwaterSource.Play();
            }

            currentSurface = "Seabed";
            return;
        }

        
        if (underwaterSource != null && underwaterSource.isPlaying)
        {
            underwaterSource.Stop();
        }

        
        if (!characterController.isGrounded)
        {
            audioSource.Stop();
            stepTimer = 0f;
            return;
        }

        
        if (detectedSurface != currentSurface)
        {
            audioSource.Stop();

            currentSurface = detectedSurface;
            stepTimer = 0f;
        }

        
        Vector3 horizontalVelocity = characterController.velocity;
        horizontalVelocity.y = 0f;

        bool isMoving = horizontalVelocity.magnitude > 0.15f;

        if (!isMoving)
        {
            audioSource.Stop();
            stepTimer = 0f;
            return;
        }

        if (selectedClip == null)
        {
            audioSource.Stop();
            stepTimer = 0f;
            return;
        }

        
        float noise = playerController.CurrentNoiseLevel;

        float currentInterval;
        float currentVolume;

        if (noise <= 0.15f)
        {
            currentInterval = crouchInterval;
            currentVolume = crouchVolume;
        }
        else if (noise >= 0.8f)
        {
            currentInterval = sprintInterval;
            currentVolume = sprintVolume;
        }
        else
        {
            currentInterval = walkInterval;
            currentVolume = walkVolume;
        }

        
        if (currentSurface == "Grass")
        {
            currentVolume *= grassVolumeMultiplier;
        }
        else if (currentSurface == "Wood")
        {
            currentVolume *= woodVolumeMultiplier;
        }
        else if (currentSurface == "Water")
        {
            currentVolume *= waterVolumeMultiplier;
        }

        
        stepTimer -= Time.deltaTime;

        if (stepTimer <= 0f)
        {
            PlayFootstep(selectedClip, currentVolume);
            stepTimer = currentInterval;
        }
    }


    void PlayFootstep(AudioClip clip, float volume)
    {
        if (clip == null)
            return;

        
        audioSource.Stop();

        audioSource.clip = clip;
        audioSource.volume = volume;
        audioSource.pitch = Random.Range(0.95f, 1.05f);

        audioSource.Play();
    }


    AudioClip GetGroundSound(out string surfaceTag)
    {
        surfaceTag = "None";

        Ray ray = new Ray(
            characterController.bounds.center,
            Vector3.down
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            groundCheckDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            Transform surface = hit.collider.transform;

            while (surface != null)
            {
                if (surface.CompareTag("Seabed"))
                {
                    surfaceTag = "Seabed";
                    return null;
                }

                if (surface.CompareTag("Grass"))
                {
                    if (waterSurface != null &&
                        hit.point.y <= waterSurface.position.y
                        + waterHeightTolerance)
                    {
                        surfaceTag = "Water";
                        return waterFootsteps;
                    }

                    surfaceTag = "Grass";
                    return grassFootsteps;
                }

                
                if (surface.CompareTag("Wood"))
                {
                    surfaceTag = "Wood";
                    return woodFootsteps;
                }

                
                if (surface.CompareTag("Water"))
                {
                    surfaceTag = "Water";
                    return waterFootsteps;
                }

                surface = surface.parent;
            }
        }

        return null;
    }

}
