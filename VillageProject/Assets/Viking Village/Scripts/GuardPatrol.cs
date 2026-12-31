using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class GuardPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    public Transform[] patrolPoints;
    public float waitTimeAtPoint = 2f;
    public float arrivalDistance = 0.3f;

    [Header("Door Handling")]
    public bool useDoors = true;
    public float doorDetectionDistance = 2f;
    public float doorCastHeight = 1f;
    public float doorPassDistance = 1.2f;
    [Range(0.1f, 1f)] public float doorCastRadiusMultiplier = 0.75f;
    public LayerMask doorDetectionMask = ~0;

    private NavMeshAgent agent;
    private Animator animator;
    private int currentPoint = 0;
    private float waitTimer;
    private bool waiting = false;

    private DoorController activeDoor;
    private bool waitingForDoorToOpen = false;
    private Vector3 doorTravelDirection;
    private bool awarenessPaused = false;
    private bool externalMovementControl = false;

    public bool IsAwarenessPaused => awarenessPaused;
    public bool IsExternallyControlled => externalMovementControl;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>(true);
    }

    void Start()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            agent.isStopped = true;
            return;
        }

        if (!agent.isOnNavMesh)
        {
            return;
        }

        GoToCurrentPoint();
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
        {
            UpdateMovementAnimation();
            return;
        }

        if (externalMovementControl)
        {
            if (activeDoor != null)
                HandleActiveDoor();
            else
                TryHandleDoorAhead();

            UpdateMovementAnimation();
            return;
        }

        if (awarenessPaused)
        {
            agent.isStopped = true;
            UpdateMovementAnimation();
            return;
        }

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            UpdateMovementAnimation();
            return;
        }

        if (activeDoor != null)
        {
            HandleActiveDoor();
            UpdateMovementAnimation();
            return;
        }

        if (waiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                waiting = false;
                currentPoint = (currentPoint + 1) % patrolPoints.Length;
                GoToCurrentPoint();
            }
        }
        else
        {
            if (TryHandleDoorAhead())
            {
                UpdateMovementAnimation();
                return;
            }

            if (!agent.pathPending && agent.hasPath &&
                agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, arrivalDistance))
            {
                waiting = true;
                waitTimer = waitTimeAtPoint;
                agent.isStopped = true;
            }
        }

        UpdateMovementAnimation();
    }


    public void SetAwarenessPaused(bool paused)
    {
        awarenessPaused = paused;

        if (agent == null || !agent.isOnNavMesh || externalMovementControl)
            return;

        if (awarenessPaused)
            agent.isStopped = true;
        else
            agent.isStopped = waiting || waitingForDoorToOpen;

        UpdateMovementAnimation();
    }

    public void SetExternalMovementControl(bool controlled)
    {
        externalMovementControl = controlled;

        if (agent == null || !agent.isOnNavMesh)
            return;

        if (controlled)
        {
            waiting = false;
            agent.isStopped = false;
        }
        else
        {
            agent.isStopped = awarenessPaused || waiting || waitingForDoorToOpen;
        }

        UpdateMovementAnimation();
    }

    public void ResumePatrol()
    {
        externalMovementControl = false;
        awarenessPaused = false;
        waiting = false;
        waitTimer = 0f;

        if (activeDoor != null && activeDoor.IsOpen)
            activeDoor.CloseDoor();

        activeDoor = null;
        waitingForDoorToOpen = false;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            if (patrolPoints != null && patrolPoints.Length > 0)
                GoToCurrentPoint();
        }

        UpdateMovementAnimation();
    }

    private bool TryHandleDoorAhead()
    {
        if (!useDoors || waiting || agent.pathPending || !agent.hasPath || agent.isStopped)
            return false;

        Vector3 direction = agent.steeringTarget - transform.position;
        direction = Vector3.ProjectOnPlane(direction, Vector3.up);

        if (direction.sqrMagnitude < 0.001f)
            return false;

        direction.Normalize();
        Vector3 origin = transform.position + Vector3.up * doorCastHeight;
        float castRadius = Mathf.Max(0.08f, agent.radius * doorCastRadiusMultiplier);

        if (!Physics.SphereCast(
            origin,
            castRadius,
            direction,
            out RaycastHit hit,
            doorDetectionDistance,
            doorDetectionMask,
            QueryTriggerInteraction.Collide))
        {
            return false;
        }

        DoorController door = hit.collider.GetComponentInParent<DoorController>();
        if (door == null)
            return false;

        activeDoor = door;
        doorTravelDirection = direction;
        waitingForDoorToOpen = !door.IsFullyOpen;
        agent.isStopped = true;

        if (waitingForDoorToOpen)
            door.OpenFor(transform);
        else
            agent.isStopped = false;

        return true;
    }

    private void HandleActiveDoor()
    {
        if (activeDoor == null)
        {
            waitingForDoorToOpen = false;
            if (agent != null && agent.isOnNavMesh)
                agent.isStopped = false;
            return;
        }

        if (waitingForDoorToOpen)
        {
            if (activeDoor.IsFullyOpen)
            {
                waitingForDoorToOpen = false;
                agent.isStopped = false;
            }
            return;
        }

        float distancePastDoor = Vector3.Dot(
            transform.position - activeDoor.DoorCenter,
            doorTravelDirection
        );

        bool reachedDestination = !agent.pathPending &&
            !float.IsInfinity(agent.remainingDistance) &&
            agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, arrivalDistance);

        if (distancePastDoor >= doorPassDistance || reachedDestination)
        {
            activeDoor.CloseDoor();
            activeDoor = null;
            agent.isStopped = false;
        }
    }

    private void GoToCurrentPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0 || patrolPoints[currentPoint] == null)
        {
            agent.isStopped = true;
            return;
        }

        waiting = false;
        agent.isStopped = awarenessPaused || externalMovementControl;
        agent.SetDestination(patrolPoints[currentPoint].position);
    }

    private void UpdateMovementAnimation()
    {
        if (animator == null || agent == null)
            return;

        bool isMoving;
        if (externalMovementControl)
            isMoving = !agent.isStopped && agent.velocity.sqrMagnitude > 0.05f;
        else
            isMoving = !waiting && !waitingForDoorToOpen && !awarenessPaused &&
                       agent.velocity.sqrMagnitude > 0.05f;

        if (HasAnimatorParameter("IsMoving", AnimatorControllerParameterType.Bool))
            animator.SetBool("IsMoving", isMoving);
    }

    private bool HasAnimatorParameter(string parameterName, AnimatorControllerParameterType type)
    {
        if (animator == null)
            return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName && parameter.type == type)
                return true;
        }

        return false;
    }
}
