using UnityEngine;

public class GuardSensor : MonoBehaviour
{
    [Header("Player")]
    public Transform player;
    public float targetAimHeight = 1f;

    [Header("Vision")]
    public float viewDistance = 12f;
    [Range(0f, 360f)]
    public float viewAngle = 110f;
    public float eyeHeight = 1.5f;

    [Header("Hearing")]
    public float hearingDistance = 14f;
    public float earHeight = 1.4f;
    [Range(0f, 1f)]
    public float minimumNoiseToHear = 0.12f;

    [Tooltip("Sound strength retained after one wall or solid obstacle. Lower values make walls muffle sound more.")]
    [Range(0.1f, 1f)]
    public float obstacleSoundMultiplier = 0.9f;

    [Tooltip("Maximum number of obstacles that can muffle sound along the direct sound path.")]
    [Range(1, 8)]
    public int maxSoundObstacles = 4;

    [Tooltip("Sound will never be reduced below this fraction by ordinary obstacles.")]
    [Range(0.05f, 1f)]
    public float minimumSoundTransmission = 0.35f;

    [Header("Detection Status")]
    [SerializeField] private bool canSeePlayer;
    [SerializeField] private bool canHearPlayer;

    public bool CanSeePlayer => canSeePlayer;
    public bool CanHearPlayer => canHearPlayer;
    public bool IsPlayerDetected => canSeePlayer || canHearPlayer;
    public Vector3 LastKnownPosition { get; private set; }

    private FirstPersonController playerController;
    private CharacterController playerCharacterController;
    private PlayerDisguise playerDisguise;

    public bool PlayerIsDisguised => playerDisguise != null && playerDisguise.IsDisguised;

    void Start()
    {
        if (player == null)
            FindPlayer();
        else
            CachePlayerReferences();
    }

    void Update()
    {
        if (player == null)
        {
            FindPlayer();
            if (player == null)
                return;
        }
        else if (playerDisguise == null || playerController == null || playerCharacterController == null)
        {
            CachePlayerReferences();
        }

        if (PlayerIsDisguised)
        {
            canSeePlayer = false;
            canHearPlayer = false;
            return;
        }

        Vector3 targetPosition = GetPlayerTargetPosition();

        canSeePlayer = CheckVision(targetPosition);
        canHearPlayer = CheckHearing(targetPosition);

        if (IsPlayerDetected)
            LastKnownPosition = player.position;
    }

    void FindPlayer()
    {
        GameObject foundPlayer = GameObject.FindGameObjectWithTag("Player");
        if (foundPlayer == null)
            return;

        player = foundPlayer.transform;
        CachePlayerReferences();
    }

    void CachePlayerReferences()
    {
        if (player == null)
            return;

        playerController = player.GetComponent<FirstPersonController>();
        playerCharacterController = player.GetComponent<CharacterController>();
        playerDisguise = player.GetComponent<PlayerDisguise>();
    }

    Vector3 GetPlayerTargetPosition()
    {
        if (playerCharacterController != null)
            return playerCharacterController.bounds.center;

        return player.position + Vector3.up * targetAimHeight;
    }

    bool CheckVision(Vector3 targetPosition)
    {
        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Vector3 direction = targetPosition - eyePosition;

        if (direction.magnitude > viewDistance)
            return false;

        Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);

        if (Vector3.Angle(flatForward, flatDirection) > viewAngle * 0.5f)
            return false;
        return HasClearVisionPath(eyePosition, targetPosition);
    }

    bool CheckHearing(Vector3 targetPosition)
    {
        if (playerController == null)
            return false;

        float noiseLevel = playerController.CurrentNoiseLevel;
        if (noiseLevel <= minimumNoiseToHear)
            return false;

        Vector3 earPosition = transform.position + Vector3.up * earHeight;
        float distance = Vector3.Distance(earPosition, targetPosition);
        float baseHearingDistance = hearingDistance * Mathf.Clamp01(noiseLevel);
        if (distance > baseHearingDistance)
            return false;
        if (HouseSoundZone.IsSeparatedByClosedDoor(player.position, transform.position))
            return false;
        if (!TryGetSoundTransmission(earPosition, targetPosition, out float transmission))
            return false;

        return distance <= baseHearingDistance * transmission;
    }

    bool HasClearVisionPath(Vector3 origin, Vector3 target)
    {
        Vector3 direction = target - origin;
        float distance = direction.magnitude;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction.normalized,
            distance,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            Transform hitTransform = hit.collider.transform;
            if (IsOwnCollider(hitTransform))
                continue;

            if (IsPlayerCollider(hitTransform))
                return true;
            return false;
        }

        return true;
    }

    bool TryGetSoundTransmission(Vector3 origin, Vector3 target, out float transmission)
    {
        transmission = 1f;
        Vector3 direction = target - origin;
        float distance = direction.magnitude;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction.normalized,
            distance,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        int obstacleCount = 0;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            Transform hitTransform = hit.collider.transform;
            if (IsOwnCollider(hitTransform) || IsPlayerCollider(hitTransform))
                continue;
            DoorController door = hit.collider.GetComponentInParent<DoorController>();
            if (door != null)
            {
                if (!door.IsOpen)
                {
                    transmission = 0f;
                    return false;
                }
                continue;
            }
            if (obstacleCount < maxSoundObstacles)
            {
                transmission *= obstacleSoundMultiplier;
                obstacleCount++;
            }
        }

        transmission = Mathf.Max(transmission, minimumSoundTransmission);
        return true;
    }

    bool IsOwnCollider(Transform hitTransform)
    {
        return hitTransform == transform || hitTransform.IsChildOf(transform);
    }

    bool IsPlayerCollider(Transform hitTransform)
    {
        return player != null &&
               (hitTransform == player || hitTransform.IsChildOf(player));
    }

    void OnDrawGizmosSelected()
    {
        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Gizmos.color = canSeePlayer ? Color.red : Color.yellow;
        Gizmos.DrawWireSphere(eyePosition, viewDistance);

        Vector3 leftDirection = Quaternion.Euler(0f, -viewAngle / 2f, 0f) * transform.forward;
        Vector3 rightDirection = Quaternion.Euler(0f, viewAngle / 2f, 0f) * transform.forward;

        Gizmos.DrawRay(eyePosition, leftDirection * viewDistance);
        Gizmos.DrawRay(eyePosition, rightDirection * viewDistance);
    }
}
