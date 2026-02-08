using UnityEngine;

public class VerticalDoor : MonoBehaviour
{
    [Header("Movement")]
    public float openHeight = 3f;
    public float speed = 2f;
    public float pauseTime = 1f;

    private Vector3 closedPos;
    private Vector3 openPos;

    private enum DoorState { Closed, Opening, Open, Closing }
    private DoorState state = DoorState.Closed;

    private float pauseTimer = 0f;

    void Start()
    {
        closedPos = transform.position;
        openPos = closedPos + Vector3.up * openHeight;
    }

    void Update()
    {
        switch (state)
        {
            case DoorState.Opening:
                MoveTowards(openPos, DoorState.Open);
                break;

            case DoorState.Closing:
                MoveTowards(closedPos, DoorState.Closed);
                break;

            case DoorState.Open:
            case DoorState.Closed:
                HandlePause();
                break;
        }
    }

    void MoveTowards(Vector3 target, DoorState nextState)
    {
        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            speed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, target) < 0.01f)
        {
            transform.position = target;
            state = nextState;
            pauseTimer = 0f;
        }
    }

    void HandlePause()
    {
        pauseTimer += Time.deltaTime;

        if (pauseTimer >= pauseTime)
        {
            pauseTimer = 0f;
            state = (state == DoorState.Closed)
                ? DoorState.Opening
                : DoorState.Closing;
        }
    }

    // Optional manual control
    public void OpenDoor()
    {
        state = DoorState.Opening;
        pauseTimer = 0f;
    }

    public void CloseDoor()
    {
        state = DoorState.Closing;
        pauseTimer = 0f;
    }
}