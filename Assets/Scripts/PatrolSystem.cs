using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class SimplePatrol : MonoBehaviour
{
    public List<Transform> patrolPoints;
    public float patrolSpeed = 3.5f;
    public float stoppingDistance = 0.5f;
    public bool loop = true; // if false, ping-pong
    public float waitTime = 2f;

    private NavMeshAgent agent;
    private int index = 0;
    private bool forward = true;
    private Coroutine waitCoroutine;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = patrolSpeed;
        agent.stoppingDistance = stoppingDistance;
        agent.autoBraking = true;

        if (patrolPoints.Count > 0)
            agent.SetDestination(patrolPoints[index].position);
    }

    void Update()
    {
        if (patrolPoints.Count == 0 || agent.isStopped) return;

        // Rotate smoothly to movement direction
        if (agent.velocity.sqrMagnitude > 0.1f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(agent.velocity.normalized),
                Time.deltaTime * 5f
            );
        }

        // Check if reached destination
        if (!agent.pathPending && agent.remainingDistance <= stoppingDistance && waitCoroutine == null)
        {
            waitCoroutine = StartCoroutine(WaitAndGoNext());
        }
    }

    private System.Collections.IEnumerator WaitAndGoNext()
    {
        agent.isStopped = true;
        yield return new WaitForSeconds(waitTime);

        // Next point
        if (loop)
        {
            index = (index + 1) % patrolPoints.Count;
        }
        else
        {
            if (forward) index++;
            else index--;
            if (index >= patrolPoints.Count) { index = patrolPoints.Count - 2; forward = false; }
            if (index < 0) { index = 1; forward = true; }
        }

        agent.isStopped = false;
        agent.SetDestination(patrolPoints[index].position);
        waitCoroutine = null;
    }

    // Stop patrol externally
    public void StopPatrol()
    {
        if (waitCoroutine != null)
        {
            StopCoroutine(waitCoroutine);
            waitCoroutine = null;
        }
        agent.isStopped = true;
    }

    // Resume patrol externally
    public void ResumePatrol()
    {
        if (patrolPoints.Count == 0) return;
        agent.isStopped = false;
        agent.SetDestination(patrolPoints[index].position);
    }
}
