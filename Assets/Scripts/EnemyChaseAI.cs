using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyChaseAI : MonoBehaviour
{
    private enum EnemyState
    {
        Intro,
        Patrol,
        Chase,
        Attack,
        Disabled
    }

    [Header("References")]
    public Transform player;
    public NavMeshAgent agent;
    public Animator anim;
    public JumpscareManager jumpscareManager;

    [Header("Intro Grace Period")]
    public bool useIntroGracePeriod = true;
    public float introGraceDuration = 20f;

    [Header("Patrol")]
    public List<Transform> patrolPoints = new List<Transform>();
    public float patrolIdleMin = 1f;
    public float patrolIdleMax = 3f;

    [Header("Detection")]
    public float aggroRadius = 25f;
    public float stopRadius = 30f;
    public bool requireLineOfSightToStartChase = false;
    public float sightDistance = 15f;
    public Vector3 lineOfSightOffset = new Vector3(0f, 1.5f, 0f);

    [Header("Distances")]
    public float nearDistance = 6f;
    public float farDistance = 8f;

    [Header("Speeds")]
    public float patrolSpeed = 2f;
    public float walkSpeed = 1.6f;
    public float runSpeed = 4.2f;

    [Header("Attack")]
    public float attackDistance = 1.8f;

    [Header("Flashlight Reaction")]
    public float flashlightDisableTime = 30f;
    public float flashlightRange = 12f;
    [Range(0f, 1f)] public float flashlightDotThreshold = 0.85f;

    [Header("Respawn After Flashlight")]
    public bool respawnFarFromPlayer = true;
    public List<Transform> respawnPoints = new List<Transform>();
    public float minRespawnDistanceFromPlayer = 20f;
    public float maxRespawnDistanceFromPlayer = 45f;
    public int respawnSearchAttempts = 24;
    public float navMeshSampleRadius = 6f;
    public float graceAfterRespawn = 4f;

    [Header("Debug")]
    public string currentState = "Intro";

    private bool attacking;
    private bool isDisabled;
    private float introGraceEndTime;
    private int currentPatrolIndex = -1;
    private Coroutine patrolIdleRoutine;
    private EnemyState state = EnemyState.Intro;

    private Renderer[] enemyRenderers;
    private Collider[] enemyColliders;

    void Awake()
    {
        if (!agent) agent = GetComponent<NavMeshAgent>();
        if (!anim) anim = GetComponentInChildren<Animator>();

        if (anim) anim.applyRootMotion = false;

        enemyRenderers = GetComponentsInChildren<Renderer>(true);
        enemyColliders = GetComponentsInChildren<Collider>(true);
    }

    void Start()
    {
        introGraceEndTime = Time.time + Mathf.Max(0f, introGraceDuration);

        if (agent != null)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.speed = patrolSpeed;
        }

        if (patrolPoints.Count > 0)
            currentPatrolIndex = 0;

        UpdateStateLabel();
    }

    void Update()
    {
        if (!player || attacking || isDisabled || agent == null)
            return;

        if (IsInIntroGracePeriod())
        {
            EnterIntroState();
            return;
        }

        if (CanBeRepelledByFlashlight())
        {
            StartCoroutine(DisappearForSeconds(flashlightDisableTime));
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer <= attackDistance)
        {
            StartAttack();
            return;
        }

        bool shouldChase = ShouldChasePlayer(distanceToPlayer);
        if (shouldChase)
        {
            EnterChaseState();
            UpdateChase(distanceToPlayer);
            return;
        }

        if (state == EnemyState.Chase && distanceToPlayer >= stopRadius)
            state = patrolPoints.Count > 0 ? EnemyState.Patrol : EnemyState.Intro;

        if (patrolPoints.Count > 0)
        {
            EnterPatrolStateIfNeeded();
            UpdatePatrol();
        }
        else
        {
            EnterIdleState();
        }
    }

    bool IsInIntroGracePeriod()
    {
        return useIntroGracePeriod && Time.time < introGraceEndTime;
    }

    void EnterIntroState()
    {
        if (state != EnemyState.Intro)
            state = EnemyState.Intro;

        StopPatrolIdleRoutine();
        chasingStop();
        UpdateStateLabel();
    }

    void EnterIdleState()
    {
        state = EnemyState.Patrol;
        StopPatrolIdleRoutine();
        chasingStop();
        UpdateStateLabel();
    }

    void EnterPatrolStateIfNeeded()
    {
        if (state == EnemyState.Patrol)
            return;

        state = EnemyState.Patrol;
        StopPatrolIdleRoutine();
        UpdateStateLabel();

        if (agent.enabled)
        {
            agent.isStopped = false;
            agent.speed = patrolSpeed;
        }
    }

    void UpdatePatrol()
    {
        if (currentPatrolIndex < 0 || currentPatrolIndex >= patrolPoints.Count)
            currentPatrolIndex = 0;

        Transform patrolTarget = patrolPoints[currentPatrolIndex];
        if (patrolTarget == null)
        {
            AdvancePatrolTarget();
            return;
        }

        if (!agent.enabled)
            return;

        agent.isStopped = false;
        agent.speed = patrolSpeed;
        agent.SetDestination(patrolTarget.position);

        float animationSpeed = Mathf.InverseLerp(0f, patrolSpeed, agent.velocity.magnitude);
        SetAnimSpeed(Mathf.Max(0.25f, animationSpeed));

        if (!agent.pathPending && agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.35f))
        {
            agent.isStopped = true;
            SetAnimSpeed(0f);

            if (patrolIdleRoutine == null)
                patrolIdleRoutine = StartCoroutine(PatrolIdleThenAdvance());
        }
    }

    IEnumerator PatrolIdleThenAdvance()
    {
        float waitTime = Random.Range(patrolIdleMin, patrolIdleMax);
        yield return new WaitForSeconds(waitTime);
        patrolIdleRoutine = null;
        AdvancePatrolTarget();
    }

    void AdvancePatrolTarget()
    {
        if (patrolPoints.Count == 0)
            return;

        currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Count;
    }

    void EnterChaseState()
    {
        if (state == EnemyState.Chase)
            return;

        state = EnemyState.Chase;
        StopPatrolIdleRoutine();
        UpdateStateLabel();
    }

    void UpdateChase(float distanceToPlayer)
    {
        if (!agent.enabled)
            return;

        agent.isStopped = false;
        agent.SetDestination(player.position);

        if (agent.speed > (walkSpeed + runSpeed) * 0.5f)
        {
            if (distanceToPlayer <= nearDistance)
                agent.speed = walkSpeed;
        }
        else
        {
            if (distanceToPlayer >= farDistance)
                agent.speed = runSpeed;
        }

        float movementSpeed = Mathf.InverseLerp(0f, runSpeed, agent.velocity.magnitude);
        SetAnimSpeed(movementSpeed);
    }

    bool ShouldChasePlayer(float distanceToPlayer)
    {
        if (state == EnemyState.Chase)
            return distanceToPlayer < stopRadius;

        if (distanceToPlayer > aggroRadius)
            return false;

        if (!requireLineOfSightToStartChase)
            return true;

        return HasLineOfSightToPlayer();
    }

    bool HasLineOfSightToPlayer()
    {
        Vector3 origin = transform.position + lineOfSightOffset;
        Vector3 target = player.position + Vector3.up * 1.5f;
        Vector3 direction = (target - origin).normalized;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, sightDistance))
            return hit.collider.CompareTag("Player");

        return false;
    }

    bool CanBeRepelledByFlashlight()
    {
        FirstPersonController fpc = player.GetComponent<FirstPersonController>();
        if (fpc == null || !fpc.IsFlashlightOn() || fpc.flashlight == null)
            return false;

        Light flash = fpc.flashlight;
        if (flash.type != LightType.Spot)
            return false;

        Vector3 targetPoint = transform.position;
        Collider col = GetComponentInChildren<Collider>();
        if (col != null)
            targetPoint = col.bounds.center;

        Vector3 fromLightToEnemy = targetPoint - flash.transform.position;
        float distance = fromLightToEnemy.magnitude;
        if (distance > Mathf.Min(flash.range, flashlightRange))
            return false;

        float angleToEnemy = Vector3.Angle(flash.transform.forward, fromLightToEnemy);
        float halfCone = flash.spotAngle * 0.5f;
        if (angleToEnemy > halfCone)
            return false;

        float dot = Vector3.Dot(flash.transform.forward.normalized, fromLightToEnemy.normalized);
        if (dot < flashlightDotThreshold)
            return false;

        if (Physics.Raycast(flash.transform.position, fromLightToEnemy.normalized, out RaycastHit hit, flash.range))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                return true;
        }

        return false;
    }

    IEnumerator DisappearForSeconds(float seconds)
    {
        if (isDisabled)
            yield break;

        isDisabled = true;
        state = EnemyState.Disabled;
        StopPatrolIdleRoutine();
        UpdateStateLabel();

        if (agent != null)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.enabled = false;
        }

        if (anim != null)
        {
            anim.SetFloat("speed", 0f);
            anim.enabled = false;
        }

        foreach (Renderer r in enemyRenderers)
            r.enabled = false;

        foreach (Collider c in enemyColliders)
            c.enabled = false;

        yield return new WaitForSeconds(seconds);

        RespawnFarFromPlayer();

        foreach (Renderer r in enemyRenderers)
            r.enabled = true;

        foreach (Collider c in enemyColliders)
            c.enabled = true;

        if (anim != null)
            anim.enabled = true;

        if (agent != null)
        {
            agent.enabled = true;
            agent.isStopped = true;
            agent.ResetPath();
            agent.speed = patrolSpeed;
            agent.Warp(transform.position);
        }

        introGraceEndTime = Time.time + Mathf.Max(0f, graceAfterRespawn);
        isDisabled = false;
        state = EnemyState.Intro;
        UpdateStateLabel();
    }

    void RespawnFarFromPlayer()
    {
        if (!respawnFarFromPlayer || player == null)
            return;

        Vector3 spawnPosition;
        if (TryGetRespawnFromPoints(out spawnPosition) || TryGetRandomDistantRespawn(out spawnPosition))
        {
            transform.position = spawnPosition;

            Vector3 lookDirection = (player.position - transform.position);
            lookDirection.y = 0f;
            if (lookDirection.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        }
    }

    bool TryGetRespawnFromPoints(out Vector3 spawnPosition)
    {
        spawnPosition = transform.position;
        if (respawnPoints == null || respawnPoints.Count == 0 || player == null)
            return false;

        List<Transform> validPoints = new List<Transform>();
        for (int i = 0; i < respawnPoints.Count; i++)
        {
            Transform point = respawnPoints[i];
            if (point == null)
                continue;

            float dist = Vector3.Distance(point.position, player.position);
            if (dist >= minRespawnDistanceFromPlayer)
                validPoints.Add(point);
        }

        if (validPoints.Count == 0)
            return false;

        Transform selected = validPoints[Random.Range(0, validPoints.Count)];
        if (NavMesh.SamplePosition(selected.position, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
        {
            spawnPosition = hit.position;
            return true;
        }

        spawnPosition = selected.position;
        return true;
    }

    bool TryGetRandomDistantRespawn(out Vector3 spawnPosition)
    {
        spawnPosition = transform.position;
        if (player == null)
            return false;

        for (int i = 0; i < respawnSearchAttempts; i++)
        {
            Vector2 circle = Random.insideUnitCircle.normalized;
            if (circle.sqrMagnitude < 0.001f)
                circle = Vector2.right;

            float distance = Random.Range(minRespawnDistanceFromPlayer, maxRespawnDistanceFromPlayer);
            Vector3 candidate = player.position + new Vector3(circle.x, 0f, circle.y) * distance;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
            {
                float actualDistance = Vector3.Distance(hit.position, player.position);
                if (actualDistance >= minRespawnDistanceFromPlayer)
                {
                    spawnPosition = hit.position;
                    return true;
                }
            }
        }

        return false;
    }

    void StartAttack()
    {
        if (attacking)
            return;

        attacking = true;
        state = EnemyState.Attack;
        UpdateStateLabel();

        if (agent != null)
        {
            agent.isStopped = true;
            agent.enabled = false;
        }

        if (anim != null)
            anim.SetTrigger("jumpscare");

        if (jumpscareManager != null)
            jumpscareManager.StartJumpscare(player.gameObject, transform);
    }

    void chasingStop()
    {
        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.speed = patrolSpeed;
        }

        SetAnimSpeed(0f);
    }

    void StopPatrolIdleRoutine()
    {
        if (patrolIdleRoutine == null)
            return;

        StopCoroutine(patrolIdleRoutine);
        patrolIdleRoutine = null;
    }

    void SetAnimSpeed(float value01)
    {
        if (anim != null)
            anim.SetFloat("speed", value01, 0.1f, Time.deltaTime);
    }

    void UpdateStateLabel()
    {
        currentState = state.ToString();
    }
}
