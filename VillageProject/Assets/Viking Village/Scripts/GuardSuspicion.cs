using UnityEngine;

[RequireComponent(typeof(GuardSensor))]
public class GuardSuspicion : MonoBehaviour
{
    [Header("Suspicion Rates")]
    [Tooltip("Suspicion gained per second while the guard can see the player.")]
    public float visionGainPerSecond = 35f;

    [Tooltip("Suspicion gained per second while the guard can only hear the player.")]
    public float hearingGainPerSecond = 18f;

    [Tooltip("How long the guard waits after losing contact before suspicion starts decreasing.")]
    public float decayDelay = 1.5f;

    public float decayPerSecond = 20f;

    [Header("Turning")]
    public float turnSpeed = 360f;

    [Header("UI")]
    public GuardSuspicionUI suspicionUI;

    [Header("Debug")]
    [SerializeField, Range(0f, 100f)] private float suspicion;
    [SerializeField] private bool fullySpotted;

    private GuardSensor sensor;
    private GuardPatrol patrol;
    private float lastDetectionTime = -Mathf.Infinity;
    private Vector3 lastLookPosition;
    private bool hasLookPosition;

    public float Suspicion => suspicion;
    public bool IsFullySpotted => fullySpotted;

    private void Awake()
    {
        sensor = GetComponent<GuardSensor>();
        patrol = GetComponent<GuardPatrol>();
    }

    private void Start()
    {
        if (suspicionUI == null)
            suspicionUI = FindObjectOfType<GuardSuspicionUI>();

        ReportToUI();
    }

    private void Update()
    {
        if (sensor == null)
            return;

        if (sensor.PlayerIsDisguised)
        {
            if (suspicion > 0.01f || fullySpotted || hasLookPosition)
                ResetSuspicion();
            return;
        }

        if (sensor.IsPlayerDetected)
        {
            lastDetectionTime = Time.time;
            lastLookPosition = sensor.LastKnownPosition;
            hasLookPosition = true;

            if (!fullySpotted)
            {
                float gain = sensor.CanSeePlayer
                    ? visionGainPerSecond
                    : hearingGainPerSecond;

                suspicion = Mathf.MoveTowards(
                    suspicion,
                    100f,
                    gain * Time.deltaTime
                );

                if (suspicion >= 100f)
                {
                    suspicion = 100f;
                    fullySpotted = true;
                }
            }
        }
        else
        {
            if (fullySpotted)
                fullySpotted = false;

            if (Time.time - lastDetectionTime >= decayDelay)
            {
                suspicion = Mathf.MoveTowards(
                    suspicion,
                    0f,
                    decayPerSecond * Time.deltaTime
                );
            }
        }

        bool shouldPausePatrol = sensor.IsPlayerDetected || suspicion > 0.01f || fullySpotted;

        if (patrol != null)
            patrol.SetAwarenessPaused(shouldPausePatrol);

        if (shouldPausePatrol && hasLookPosition)
            TurnTowardsLastKnownPosition();

        ReportToUI();
    }

    private void TurnTowardsLastKnownPosition()
    {
        Vector3 direction = lastLookPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );
    }

    private void ReportToUI()
    {
        if (suspicionUI != null)
            suspicionUI.Report(this, suspicion, fullySpotted);
    }

    public void ForceFullySpotted(Vector3 position)
    {
        suspicion = 100f;
        fullySpotted = true;
        lastDetectionTime = Time.time;
        lastLookPosition = position;
        hasLookPosition = true;

        if (patrol != null)
            patrol.SetAwarenessPaused(true);

        ReportToUI();
    }

    public void ResetSuspicion()
    {
        suspicion = 0f;
        fullySpotted = false;
        lastDetectionTime = -Mathf.Infinity;
        hasLookPosition = false;

        if (patrol != null)
            patrol.SetAwarenessPaused(false);

        ReportToUI();
    }
}
