using UnityEngine;

public class MovingCrate : MonoBehaviour
{
    [Header("Movement Settings")]
    public float speed = 2.0f;
    public float distance = 3.0f;
    public bool usePingPong = true; // If false, uses loop mode
    
    [Header("Direction")]
    public Direction movementDirection = Direction.X_AXIS;
    
    [Header("Start Offset")]
    public float startOffset = 0f;
    
    [Header("Pause Settings")]
    public float pauseAtEnds = 0.5f;
    
    public enum Direction
    {
        X_AXIS,
        Z_AXIS,
        BOTH_AXES, // Moves diagonally
        CUSTOM // Use customDirection
    }
    
    [Header("Custom Direction")]
    public Vector3 customDirection = Vector3.right; // Only used if Direction is CUSTOM
    
    private Vector3 startPos;
    private float timer = 0f;
    private bool movingForward = true;
    private float pauseTimer = 0f;
    private bool isPaused = false;
    
    void Start()
    {
        startPos = transform.position;
        timer = startOffset;
    }
    
    void Update()
    {
        if (usePingPong)
        {
            UpdatePingPongMovement();
        }
        else
        {
            UpdateLoopMovement();
        }
    }
    
    void UpdatePingPongMovement()
    {
        if (isPaused)
        {
            pauseTimer -= Time.deltaTime;
            if (pauseTimer <= 0f)
            {
                isPaused = false;
                movingForward = !movingForward;
            }
            return;
        }
        
        // Move back and forth
        if (movingForward)
        {
            timer += Time.deltaTime * speed;
            if (timer >= distance)
            {
                timer = distance;
                if (pauseAtEnds > 0f)
                {
                    isPaused = true;
                    pauseTimer = pauseAtEnds;
                }
                else
                {
                    movingForward = false;
                }
            }
        }
        else
        {
            timer -= Time.deltaTime * speed;
            if (timer <= 0f)
            {
                timer = 0f;
                if (pauseAtEnds > 0f)
                {
                    isPaused = true;
                    pauseTimer = pauseAtEnds;
                }
                else
                {
                    movingForward = true;
                }
            }
        }
        
        UpdatePosition(timer / distance);
    }
    
    void UpdateLoopMovement()
    {
        timer += Time.deltaTime * speed;
        float t = Mathf.PingPong(timer, distance) / distance;
        
        UpdatePosition(t);
    }
    
    void UpdatePosition(float t)
    {
        Vector3 offset = Vector3.zero;
        
        switch (movementDirection)
        {
            case Direction.X_AXIS:
                offset = new Vector3(t * distance, 0, 0);
                break;
                
            case Direction.Z_AXIS:
                offset = new Vector3(0, 0, t * distance);
                break;
                
            case Direction.BOTH_AXES:
                offset = new Vector3(t * distance, 0, t * distance);
                break;
                
            case Direction.CUSTOM:
                offset = customDirection.normalized * (t * distance);
                break;
        }
        
        transform.position = startPos + offset;
    }
    
    // Visual debugging in Scene view
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying)
        {
            startPos = transform.position;
        }
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(startPos, 0.3f);
        
        Gizmos.color = Color.cyan;
        Vector3 endPos = startPos;
        
        switch (movementDirection)
        {
            case Direction.X_AXIS:
                endPos = startPos + new Vector3(distance, 0, 0);
                break;
                
            case Direction.Z_AXIS:
                endPos = startPos + new Vector3(0, 0, distance);
                break;
                
            case Direction.BOTH_AXES:
                endPos = startPos + new Vector3(distance, 0, distance);
                break;
                
            case Direction.CUSTOM:
                endPos = startPos + customDirection.normalized * distance;
                break;
        }
        
        Gizmos.DrawLine(startPos, endPos);
        Gizmos.DrawSphere(endPos, 0.3f);
        
        // Draw movement path
        Gizmos.color = new Color(0, 1, 1, 0.3f);
        for (int i = 0; i < 10; i++)
        {
            float t1 = i / 10f;
            float t2 = (i + 1) / 10f;
            
            Vector3 pos1 = startPos;
            Vector3 pos2 = startPos;
            
            switch (movementDirection)
            {
                case Direction.X_AXIS:
                    pos1 += new Vector3(t1 * distance, 0, 0);
                    pos2 += new Vector3(t2 * distance, 0, 0);
                    break;
                    
                case Direction.Z_AXIS:
                    pos1 += new Vector3(0, 0, t1 * distance);
                    pos2 += new Vector3(0, 0, t2 * distance);
                    break;
                    
                case Direction.BOTH_AXES:
                    pos1 += new Vector3(t1 * distance, 0, t1 * distance);
                    pos2 += new Vector3(t2 * distance, 0, t2 * distance);
                    break;
                    
                case Direction.CUSTOM:
                    pos1 += customDirection.normalized * (t1 * distance);
                    pos2 += customDirection.normalized * (t2 * distance);
                    break;
            }
            
            Gizmos.DrawLine(pos1, pos2);
        }
    }
    
    // Reset to start position (useful for testing)
    public void ResetToStart()
    {
        transform.position = startPos;
        timer = 0f;
        movingForward = true;
        isPaused = false;
    }
    
    // Get current progress (0 to 1)
    public float GetProgress()
    {
        return timer / distance;
    }
    
    // Check if crate is currently paused
    public bool IsPaused()
    {
        return isPaused;
    }
}