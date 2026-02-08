using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public enum NPCState
{
    Patrol,
    Suspicious,
    Chase,
    Search
}

public class SimpleNPCDetection : MonoBehaviour
{
    [Header("Detection Settings")]
    public float detectionRadius = 10f;
    public float fovAngle = 90f;
    public LayerMask obstructionLayers;

    [Header("Player Reference")]
    public Transform player;
    public Vector3 eyeOffset = new Vector3(0, 1.5f, 0);

    [Header("Suspicion/Chase")]
    public float suspicionBuildTime = 2f;
    public float chaseSpeed = 6f;
    public float patrolSpeed = 3.5f;
    public float chaseExitTime = 3f;
    public float attackRange = 2f;

    [Header("Rotation")]
    public float rotationSpeed = 5f; // smooth rotation

    [Header("References")]
    public SimplePatrol patrolSystem;

    private NavMeshAgent agent;
    private NPCState currentState = NPCState.Patrol;
    private float suspicionProgress = 0f;
    private float lostSightTimer = 0f;
    private Vector3 lastKnownPosition;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    void Update()
    {
        switch (currentState)
        {
            case NPCState.Patrol: UpdatePatrol(); break;
            case NPCState.Suspicious: UpdateSuspicious(); break;
            case NPCState.Chase: UpdateChase(); break;
            case NPCState.Search: break; // search handled by coroutine
        }

        HandleRotation();
    }

    void UpdatePatrol()
    {
        if (Vector3.Distance(transform.position, player.position) <= detectionRadius && CanSeePlayer())
        {
            EnterSuspicious();
        }
    }

    void UpdateSuspicious()
    {
        if (CanSeePlayer())
        {
            suspicionProgress += Time.deltaTime;
            lastKnownPosition = player.position;

            if (suspicionProgress >= suspicionBuildTime)
                EnterChase();
        }
        else
        {
            suspicionProgress -= Time.deltaTime;
            if (suspicionProgress <= 0f)
                ReturnToPatrol();
        }
    }

    void UpdateChase()
    {
        if (player == null) return;

        agent.SetDestination(player.position);
        float distance = Vector3.Distance(transform.position, player.position);

        if (distance <= attackRange)
        {
            agent.isStopped = true;
            Debug.Log($"{name}: Reached attack range!");
            StartCoroutine(AttackAndSearch());
            return;
        }

        if (!CanSeePlayer())
        {
            lostSightTimer += Time.deltaTime;
            if (lostSightTimer >= chaseExitTime)
                StartCoroutine(SearchLastKnown());
        }
        else
        {
            lostSightTimer = 0f;
            lastKnownPosition = player.position;
        }
    }

    bool CanSeePlayer()
    {
        Vector3 eyePos = transform.position + eyeOffset;
        Vector3 dir = (player.position + Vector3.up) - eyePos;
        if (dir.magnitude > detectionRadius) return false;

        if (!IsInFOV(player.position)) return false;

        if (Physics.Raycast(eyePos, dir.normalized, out RaycastHit hit, detectionRadius, obstructionLayers))
        {
            if (hit.transform != player && !hit.transform.IsChildOf(player)) return false;
        }

        return true;
    }

    bool IsInFOV(Vector3 target)
    {
        Vector3 dir = (target - transform.position).normalized;
        return Vector3.Angle(transform.forward, dir) <= fovAngle * 0.5f;
    }

    void HandleRotation()
    {
        if (currentState == NPCState.Patrol)
        {
            if (agent.velocity.sqrMagnitude > 0.01f)
            {
                Vector3 moveDir = agent.velocity.normalized;
                moveDir.y = 0;
                if (moveDir.sqrMagnitude > 0)
                {
                    Quaternion rot = Quaternion.LookRotation(moveDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, rot, rotationSpeed * Time.deltaTime);
                }
            }
        }
        else if (currentState == NPCState.Suspicious || currentState == NPCState.Chase)
        {
            Vector3 dir = (lastKnownPosition - transform.position);
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion rot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, rotationSpeed * Time.deltaTime);
            }
        }
    }

    void EnterSuspicious()
    {
        currentState = NPCState.Suspicious;
        suspicionProgress = 0f;
        agent.isStopped = true;
        patrolSystem?.StopPatrol();
        lastKnownPosition = player.position;
        Debug.Log($"{name}: Suspicious!");
    }

    void EnterChase()
    {
        currentState = NPCState.Chase;
        agent.isStopped = false;
        agent.speed = chaseSpeed;
        patrolSystem?.StopPatrol();
        Debug.Log($"{name}: Chasing!");
    }

    IEnumerator AttackAndSearch()
    {
        yield return new WaitForSeconds(1f); // simulate attack
        StartCoroutine(SearchLastKnown());
    }

    IEnumerator SearchLastKnown()
    {
        currentState = NPCState.Search;
        agent.isStopped = false;
        agent.SetDestination(lastKnownPosition);

        yield return new WaitForSeconds(3f); // search duration

        ReturnToPatrol();
    }

    void ReturnToPatrol()
    {
        currentState = NPCState.Patrol;
        suspicionProgress = 0f;
        lostSightTimer = 0f;
        agent.speed = patrolSpeed;
        patrolSystem?.ResumePatrol();
        Debug.Log($"{name}: Returning to patrol");
    }
    
    void OnGUI()
    {
        if (!Application.isPlaying || player == null) return;

        // Convert world position to screen
        Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2f);
        if (screenPos.z < 0) return; // behind camera

        float boxWidth = 140f;
        float boxHeight = 60f;
        Rect rect = new Rect(screenPos.x - boxWidth / 2, Screen.height - screenPos.y - boxHeight, boxWidth, boxHeight);

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 12;
        style.alignment = TextAnchor.UpperLeft;

        // Color code box based on state
        switch (currentState)
        {
            case NPCState.Patrol: style.normal.textColor = Color.green; break;
            case NPCState.Suspicious: style.normal.textColor = new Color(1f, 0.65f, 0f); break;
            case NPCState.Chase: style.normal.textColor = Color.red; break;
            case NPCState.Search: style.normal.textColor = Color.magenta; break;
        }

        string info = $"State: {currentState}\n" +
                      $"LOS: {(CanSeePlayer() ? "Yes" : "No")}\n" +
                      $"Suspicion: {suspicionProgress:F1}/{suspicionBuildTime}\n" +
                      $"Distance: {Vector3.Distance(transform.position, player.position):F1}";

        GUI.Box(rect, info, style);
    }
    
    void OnDrawGizmos()
    {
        Vector3 eyePos = transform.position + eyeOffset;

        // Detection radius
        Gizmos.color = Color.cyan * 0.5f;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // FOV cone
        float halfFOV = fovAngle / 2f;
        Quaternion leftRayRot = Quaternion.AngleAxis(-halfFOV, Vector3.up);
        Quaternion rightRayRot = Quaternion.AngleAxis(halfFOV, Vector3.up);
        Vector3 leftDir = leftRayRot * transform.forward;
        Vector3 rightDir = rightRayRot * transform.forward;

        Gizmos.color = Color.yellow * 0.5f;
        Gizmos.DrawRay(eyePos, leftDir * detectionRadius);
        Gizmos.DrawRay(eyePos, rightDir * detectionRadius);

        // FOV arc
        int segments = 20;
        Vector3 prevPoint = eyePos + leftDir * detectionRadius;
        for (int i = 1; i <= segments; i++)
        {
            float angle = -halfFOV + (fovAngle / segments) * i;
            Quaternion rot = Quaternion.AngleAxis(angle, Vector3.up);
            Vector3 currPoint = eyePos + rot * transform.forward * detectionRadius;
            Gizmos.DrawLine(prevPoint, currPoint);
            prevPoint = currPoint;
        }

        // Draw LOS to player if player exists
        if (player != null)
        {
            Vector3 toPlayer = (player.position + Vector3.up) - eyePos;

            // Color green if in FOV & clear, red otherwise
            bool canSee = Application.isPlaying ? CanSeePlayer() : IsInFOV(player.position);
            Gizmos.color = canSee ? Color.green : Color.red;
            Gizmos.DrawLine(eyePos, player.position + Vector3.up);
        }
    }



}
