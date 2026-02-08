using UnityEngine;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    
    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float dashDuration = 0.3f;
    [SerializeField] private float dashCooldown = 1f;
    [SerializeField] private float staminaCost = 30f;
    
    [Header("Stamina Settings")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRegenRate = 20f;
    [SerializeField] private float staminaRegenDelay = 1f;
    
    // Components
    private Camera playerCamera;
    
    // Dash state
    private bool isDashing = false;
    private bool canDash = true;
    private bool isDashOnCooldown = false;
    private float dashTimer = 0f;
    private float cooldownTimer = 0f;
    private Vector3 dashDirection;
    
    // Stamina state
    private float currentStamina;
    private float staminaRegenTimer = 0f;
    private bool canRegenStamina = true;
    
    void Start()
    {
        playerCamera = Camera.main;
        
        // Initialize stamina
        currentStamina = maxStamina;
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    
    void Update()
    {
        HandleMovement();
        
        // Handle dash input
        HandleDash();
        
        // Update timers
        UpdateDashTimers();
        UpdateStaminaRegen();
        
        // Debug stamina refill
        if (Input.GetKeyDown(KeyCode.R))
        {
            RefillStamina();
        }
    }
    
    void HandleMovement()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        
        Vector3 movement = new Vector3(horizontal, 0, vertical);
        
        if (movement.magnitude > 1f)
        {
            movement.Normalize();
        }
        
        if (isDashing)
        {
            // During dash, maintain dash direction
            movement = dashDirection * dashSpeed * Time.deltaTime;
        }
        else
        {
            // Normal movement
            movement *= moveSpeed * Time.deltaTime;
        }
        
        transform.Translate(movement, Space.World);
        
        // Face movement direction
        if (movement != Vector3.zero && !isDashing)
        {
            Quaternion targetRotation = Quaternion.LookRotation(movement);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.deltaTime);
        }
    }
    
    void HandleDash()
    {
        // Check if we can dash
        bool hasEnoughStamina = currentStamina >= staminaCost;
        bool wantsToDash = Input.GetKeyDown(KeyCode.Space); // Spacebar for dash in top-down
        
        if (wantsToDash && canDash && hasEnoughStamina && !isDashing && !isDashOnCooldown)
        {
            StartDash();
        }
    }
    
    void StartDash()
    {
        // Get movement input for dash direction
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        
        // If no movement input, dash forward (in current facing direction)
        if (Mathf.Approximately(horizontal, 0) && Mathf.Approximately(vertical, 0))
        {
            dashDirection = transform.forward;
        }
        else
        {
            // Dash in movement direction
            dashDirection = new Vector3(horizontal, 0, vertical).normalized;
        }
        
        // Start dash
        isDashing = true;
        canDash = false;
        dashTimer = dashDuration;
        
        // Consume stamina
        currentStamina -= staminaCost;
        
        // Start stamina regen delay
        canRegenStamina = false;
        staminaRegenTimer = staminaRegenDelay;
    }
    
    void UpdateDashTimers()
    {
        // Update dash duration timer
        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            
            if (dashTimer <= 0f)
            {
                EndDash();
            }
        }
        
        // Update dash cooldown timer
        if (isDashOnCooldown)
        {
            cooldownTimer -= Time.deltaTime;
            
            if (cooldownTimer <= 0f)
            {
                isDashOnCooldown = false;
                canDash = true;
            }
        }
    }
    
    void EndDash()
    {
        isDashing = false;
        isDashOnCooldown = true;
        cooldownTimer = dashCooldown;
    }
    
    void UpdateStaminaRegen()
    {
        // Update regen delay timer
        if (!canRegenStamina)
        {
            staminaRegenTimer -= Time.deltaTime;
            
            if (staminaRegenTimer <= 0f)
            {
                canRegenStamina = true;
            }
        }
        
        // Regenerate stamina if we can
        if (canRegenStamina && currentStamina < maxStamina && !isDashing)
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            currentStamina = Mathf.Min(currentStamina, maxStamina);
        }
    }
    
    void RefillStamina()
    {
        currentStamina = maxStamina;
    }
    
    // Public methods for other scripts to check dash state
    public bool IsDashing()
    {
        return isDashing;
    }
    
    public float GetCurrentStamina()
    {
        return currentStamina;
    }
    
    public float GetStaminaPercentage()
    {
        return currentStamina / maxStamina;
    }
    
    // For debugging in the editor
    /*void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 12;
        style.normal.textColor = Color.white;
        
        string dashInfo = $"TOP-DOWN CONTROLS\n" +
                         $"WASD: Move\n" +
                         $"Space: Dash\n" +
                         $"R: Refill Stamina\n\n" +
                         $"Stamina: {currentStamina:F0}/{maxStamina}\n" +
                         $"Dashing: {isDashing}\n" +
                         $"Cooldown: {isDashOnCooldown} ({cooldownTimer:F1}s)";
        
        GUI.Box(new Rect(10, 10, 200, 140), dashInfo, style);
    }*/
    
    // Visual feedback for dash (optional)
    void OnDrawGizmosSelected()
    {
        if (Application.isPlaying && isDashing)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, dashDirection * 3f);
            Gizmos.DrawWireSphere(transform.position + dashDirection * 2f, 0.5f);
        }
        
        // Show movement direction
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 2f);
    }
}