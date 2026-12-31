using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(AudioSource))]
public class GuardFootsteps : MonoBehaviour
{
    [Header("Footstep Sounds")]
    public AudioClip grassFootsteps;
    public AudioClip woodFootsteps;
    public AudioClip waterFootsteps;

    [Header("Timing")]
    public float walkStepInterval = 0.55f;
    public float runStepInterval = 0.35f;
    public float runSpeedThreshold = 2.3f;

    [Header("Volume")]
    [Range(0f, 1f)]
    public float walkVolume = 0.45f;

    [Range(0f, 1f)]
    public float runVolume = 0.7f;

    [Header("Ground Detection")]
    public float groundCheckDistance = 1.5f;
    public float rayStartHeight = 0.3f;
    public float minMovementSpeed = 0.15f;

    private NavMeshAgent agent;
    private AudioSource audioSource;
    private float stepTimer;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 15f;
        audioSource.dopplerLevel = 0f;
    }

    void Update()
    {
        if (!agent.isOnNavMesh ||
            agent.isStopped ||
            agent.velocity.magnitude < minMovementSpeed)
        {
            stepTimer = 0f;

            if (audioSource.isPlaying)
                audioSource.Stop();

            return;
        }

        bool isRunning =
            agent.velocity.magnitude >= runSpeedThreshold;

        float interval = isRunning
            ? runStepInterval
            : walkStepInterval;

        stepTimer += Time.deltaTime;

        if (stepTimer >= interval)
        {
            stepTimer = 0f;

            AudioClip clip = GetFootstepClip();

            if (clip != null)
            {
                float volume = isRunning
                    ? runVolume
                    : walkVolume;

                audioSource.clip = clip;
                audioSource.volume = volume;
                audioSource.Play();
            }
            else
            {
                audioSource.Stop();
            }
        }
    }

    AudioClip GetFootstepClip()
    {
        Vector3 origin =
            transform.position + Vector3.up * rayStartHeight;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            groundCheckDistance,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        float closestDistance = Mathf.Infinity;
        AudioClip selectedClip = grassFootsteps;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.distance >= closestDistance)
                continue;

            closestDistance = hit.distance;

            Transform current = hit.collider.transform;

            while (current != null)
            {
                if (current.CompareTag("Wood"))
                {
                    selectedClip = woodFootsteps;
                    break;
                }

                if (current.CompareTag("Water"))
                {
                    selectedClip = waterFootsteps;
                    break;
                }

                if (current.CompareTag("Grass"))
                {
                    selectedClip = grassFootsteps;
                    break;
                }

                current = current.parent;
            }
        }

        return selectedClip;
    }
}
