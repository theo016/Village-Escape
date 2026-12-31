using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(GuardSensor))]
[RequireComponent(typeof(GuardSuspicion))]
[RequireComponent(typeof(GuardPatrol))]
public class GuardChase : MonoBehaviour
{
    [Header("Chase")]
    public float chaseSpeed = 4f;
    public float chaseStoppingDistance = 1.25f;
    public float repathInterval = 0.2f;
    public float loseTargetAfter = 8f;
    public float searchDuration = 4f;
    public float searchArrivalDistance = 1.5f;

    [Header("Shared Alarm")]
    public bool callNearbyGuards = true;
    public float alarmRadius = 30f;

    [Header("Combat")]
    public float attackRange = 1.8f;
    public float attackDamage = 15f;
    public float attackCooldown = 1.4f;
    public float attackWindup = 0.3f;
    public float attackAnimationLockTime = 2.1f;

    [Header("Optional Sword Visuals")]
    [Tooltip("Assign the sword while sheathed, if the model has a separate object for it.")]
    public GameObject sheathedSword;
    [Tooltip("Assign the sword in the guard's hand, if you have a separate hand-sword object.")]
    public GameObject drawnSword;
    public AudioClip drawSwordSound;

    [Header("Animator Parameters")]
    public string movingBool = "IsMoving";
    public string runningBool = "IsRunning";
    public string drawSwordTrigger = "DrawSword";
    public string attackTrigger = "Attack";

    [Header("Debug")]
    [SerializeField] private bool isChasing;
    [SerializeField] private bool respondingToAlarm;
    [SerializeField] private Vector3 currentTargetPosition;

    private NavMeshAgent agent;
    private GuardSensor sensor;
    private GuardSuspicion suspicion;
    private GuardPatrol patrol;
    private Animator animator;
    private AudioSource audioSource;
    private PlayerStats playerStats;

    private float originalAgentSpeed;
    private float originalStoppingDistance;
    private bool originalUpdateRotation;

    private bool hasTargetPosition;
    private bool alarmAlreadyBroadcast;
    private bool searching;
    private float lastContactTime;
    private float searchEndTime;
    private float nextRepathTime;
    private float nextAttackTime;
    private bool attackInProgress;
    private bool attackDamageApplied;
    private Transform currentAttackTarget;
    private Coroutine attackRecoveryCoroutine;
    private static readonly HashSet<GuardChase> activeChases = new HashSet<GuardChase>();

    public bool IsChasing => isChasing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetActiveChases()
    {
        activeChases.Clear();
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        sensor = GetComponent<GuardSensor>();
        suspicion = GetComponent<GuardSuspicion>();
        patrol = GetComponent<GuardPatrol>();
        animator = GetComponentInChildren<Animator>(true);
        audioSource = GetComponent<AudioSource>();

        originalAgentSpeed = agent.speed;
        originalStoppingDistance = agent.stoppingDistance;
        originalUpdateRotation = agent.updateRotation;
        SetSwordDrawn(false);
        SetAnimatorBool(runningBool, false);
    }

    private void Update()
    {
        if (sensor != null && sensor.PlayerIsDisguised)
        {
            if (isChasing)
                EndChase();
            return;
        }

        if (!isChasing && sensor != null && sensor.CanSeePlayer && IsAnotherGuardChasing())
        {
            Vector3 position = sensor.LastKnownPosition;

            if (suspicion != null)
                suspicion.ForceFullySpotted(position);

            BeginChase(position, true, true);
        }
        else if (!isChasing && suspicion != null && suspicion.IsFullySpotted)
        {
            Vector3 position = sensor != null && sensor.player != null
                ? sensor.LastKnownPosition
                : transform.position;

            BeginChase(position, true, true);
        }

        if (!isChasing)
            return;

        UpdateChase();
    }

    private void BeginChase(Vector3 targetPosition, bool broadcastAlarm, bool directDetection)
    {
        if (isChasing || (sensor != null && sensor.PlayerIsDisguised))
            return;

        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        isChasing = true;
        activeChases.Add(this);
        respondingToAlarm = !directDetection;
        searching = false;
        hasTargetPosition = true;
        currentTargetPosition = targetPosition;
        lastContactTime = Time.time;
        nextRepathTime = 0f;

        patrol.SetExternalMovementControl(true);

        agent.isStopped = false;
        agent.speed = chaseSpeed;
        agent.stoppingDistance = chaseStoppingDistance;
        agent.updateRotation = false;

        SetAnimatorBool(runningBool, false);
        SetAnimatorTrigger(drawSwordTrigger);
        if (broadcastAlarm && callNearbyGuards && !alarmAlreadyBroadcast)
        {
            alarmAlreadyBroadcast = true;
            GuardAlarmSystem.Broadcast(this, targetPosition, alarmRadius);
        }
    }

    private void UpdateChase()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        Transform player = sensor != null ? sensor.player : null;
        bool currentlyDetected = sensor != null && sensor.IsPlayerDetected && player != null;

        if (currentlyDetected)
        {
            currentTargetPosition = sensor.LastKnownPosition;
            hasTargetPosition = true;
            lastContactTime = Time.time;
            searching = false;
            respondingToAlarm = false;

            PlayerStats foundStats = player.GetComponent<PlayerStats>();
            if (foundStats != null)
                playerStats = foundStats;
        }

        if (!hasTargetPosition)
        {
            EndChase();
            return;
        }

        bool canAttack = sensor != null && sensor.CanSeePlayer && player != null &&
                         Vector3.Distance(transform.position, player.position) <= attackRange;

        if (canAttack)
        {
            agent.isStopped = true;
            FacePosition(player.position);
            SetAnimatorBool(runningBool, false);
            TryAttackPlayer(player);
            UpdateMovementAnimator();
            return;
        }

        if (!searching)
        {
            agent.isStopped = false;
            agent.speed = chaseSpeed;
            agent.stoppingDistance = chaseStoppingDistance;

            if (Time.time >= nextRepathTime ||
                (currentTargetPosition - agent.destination).sqrMagnitude > 0.75f)
            {
                agent.SetDestination(currentTargetPosition);
                nextRepathTime = Time.time + Mathf.Max(0.05f, repathInterval);
            }

            Vector3 faceDirection = agent.desiredVelocity.sqrMagnitude > 0.05f
                ? agent.desiredVelocity
                : currentTargetPosition - transform.position;
            FaceDirection(faceDirection);
        }

        if (!currentlyDetected && Time.time - lastContactTime >= loseTargetAfter &&
            !agent.pathPending &&
            (!agent.hasPath || agent.remainingDistance <= Mathf.Max(searchArrivalDistance, agent.stoppingDistance)))
        {
            if (!searching)
            {
                searching = true;
                searchEndTime = Time.time + searchDuration;
                agent.isStopped = true;
                SetAnimatorBool(runningBool, false);
            }
            else if (Time.time >= searchEndTime)
            {
                EndChase();
                return;
            }
        }

        UpdateMovementAnimator();
    }

    private void TryAttackPlayer(Transform player)
    {
        if (Time.time < nextAttackTime || attackInProgress)
            return;

        nextAttackTime = Time.time + Mathf.Max(0.1f, attackCooldown);
        attackInProgress = true;
        attackDamageApplied = false;
        currentAttackTarget = player;

        SetAnimatorTrigger(attackTrigger);

        if (attackRecoveryCoroutine != null)
            StopCoroutine(attackRecoveryCoroutine);

        attackRecoveryCoroutine = StartCoroutine(ResetAttackAfterAnimation());
    }
    public void AnimationEvent_ApplyAttackDamage()
    {
        if (!attackInProgress || attackDamageApplied || sensor == null || sensor.PlayerIsDisguised)
            return;

        attackDamageApplied = true;

        Transform target = currentAttackTarget;
        if (target == null || sensor == null || !sensor.CanSeePlayer)
            return;

        if (Vector3.Distance(transform.position, target.position) > attackRange + 0.25f)
            return;

        if (playerStats == null)
            playerStats = target.GetComponent<PlayerStats>();

        if (playerStats != null)
            playerStats.TakeDamage(attackDamage);
    }

    private IEnumerator ResetAttackAfterAnimation()
    {
        yield return new WaitForSeconds(Mathf.Max(0.1f, attackAnimationLockTime));

        attackInProgress = false;
        attackDamageApplied = false;
        currentAttackTarget = null;
        attackRecoveryCoroutine = null;
    }

    private void UpdateMovementAnimator()
    {
        bool moving = agent != null && !agent.isStopped && agent.velocity.sqrMagnitude > 0.05f;
        SetAnimatorBool(movingBool, moving);
        SetAnimatorBool(runningBool, moving);
    }

    private void FacePosition(Vector3 position)
    {
        FaceDirection(position - transform.position);
    }

    private void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            agent.angularSpeed * Time.deltaTime
        );
    }
    public void AnimationEvent_DrawSword()
    {
        SetSwordDrawn(true);
    }

    private void SetSwordDrawn(bool drawn)
    {
        if (sheathedSword != null)
            sheathedSword.SetActive(!drawn);

        if (drawnSword != null)
            drawnSword.SetActive(drawn);

        if (drawn && drawSwordSound != null && audioSource != null)
            audioSource.PlayOneShot(drawSwordSound);
    }

    private void EndChase()
    {
        activeChases.Remove(this);
        isChasing = false;
        respondingToAlarm = false;
        searching = false;
        hasTargetPosition = false;
        attackInProgress = false;
        attackDamageApplied = false;
        currentAttackTarget = null;
        if (attackRecoveryCoroutine != null)
        {
            StopCoroutine(attackRecoveryCoroutine);
            attackRecoveryCoroutine = null;
        }

        if (agent != null)
        {
            agent.speed = originalAgentSpeed;
            agent.stoppingDistance = originalStoppingDistance;
            agent.updateRotation = originalUpdateRotation;
            agent.isStopped = false;
            if (agent.isOnNavMesh)
                agent.ResetPath();
        }

        SetAnimatorBool(runningBool, false);
        SetSwordDrawn(false);

        if (patrol != null)
        {
            patrol.SetExternalMovementControl(false);
            patrol.ResumePatrol();
        }
    }

    private bool IsAnotherGuardChasing()
    {
        foreach (GuardChase guard in activeChases)
        {
            if (guard != null && guard != this && guard.isChasing)
                return true;
        }

        return false;
    }

    private void OnDisable()
    {
        activeChases.Remove(this);
    }

    public void ReceiveAlarm(Vector3 alarmPosition)
    {
        if (isChasing || (sensor != null && sensor.PlayerIsDisguised))
            return;

        float distance = Vector3.Distance(transform.position, alarmPosition);
        if (distance > alarmRadius)
            return;

        BeginChase(alarmPosition, false, false);
    }

    public static void StopAllForDisguise()
    {
        GuardChase[] guards = Object.FindObjectsByType<GuardChase>(FindObjectsSortMode.None);

        foreach (GuardChase guard in guards)
        {
            if (guard != null)
                guard.StopForDisguise();
        }

        GuardSuspicion[] suspicions = Object.FindObjectsByType<GuardSuspicion>(FindObjectsSortMode.None);

        foreach (GuardSuspicion guardSuspicion in suspicions)
        {
            if (guardSuspicion != null)
                guardSuspicion.ResetSuspicion();
        }
    }

    private void StopForDisguise()
    {
        if (isChasing)
            EndChase();
        else
        {
            if (suspicion != null)
                suspicion.ResetSuspicion();

            SetAnimatorBool(runningBool, false);
            SetSwordDrawn(false);
        }
    }

    private void SetAnimatorBool(string parameterName, bool value)
    {
        if (HasAnimatorParameter(parameterName, AnimatorControllerParameterType.Bool))
            animator.SetBool(parameterName, value);
    }

    private void SetAnimatorTrigger(string parameterName)
    {
        if (HasAnimatorParameter(parameterName, AnimatorControllerParameterType.Trigger))
            animator.SetTrigger(parameterName);
    }

    private bool HasAnimatorParameter(string parameterName, AnimatorControllerParameterType type)
    {
        if (animator == null || string.IsNullOrEmpty(parameterName))
            return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName && parameter.type == type)
                return true;
        }

        return false;
    }
}

public static class GuardAlarmSystem
{
    public static void Broadcast(GuardChase source, Vector3 alarmPosition, float radius)
    {
        GuardChase[] guards = Object.FindObjectsByType<GuardChase>(FindObjectsSortMode.None);

        foreach (GuardChase guard in guards)
        {
            if (guard == null || guard == source)
                continue;

            if (Vector3.Distance(guard.transform.position, alarmPosition) <= radius)
                guard.ReceiveAlarm(alarmPosition);
        }
    }
}
