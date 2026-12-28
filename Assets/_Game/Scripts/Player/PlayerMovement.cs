using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public PlayerData data;
    public float currentSpeed;
    public Vector2 lastDirection = Vector2.down;
    public bool isDashing;
    [Header("Dash lance (Space)")]
    [Tooltip("Shared by the dash and its lance thrust. Quickstep ranks shorten it, never below one second.")]
    [SerializeField] private float dashLanceCooldown = 2.5f;
    [Tooltip("Extra time without damage after the dash ends.")]
    [SerializeField] private float dashGrace = 0.1f;
    private const float MinDashCooldown = 1f;
    public float bonusSpeed;
    // Temporary buffs never enter the permanent upgrade calculation.
    public float UltimateSpeedBonus { get; set; }
    public float DashCooldownReduction { get; set; }
    public float DashCooldown => Mathf.Max(MinDashCooldown, dashLanceCooldown - DashCooldownReduction);
    public float DashCooldownRemaining => Mathf.Max(0f, nextDashTime - Time.time);
    public bool DashReady => !isDashing && DashCooldownRemaining <= 0f;
    public bool IsInvulnerable => isDashing || Time.time < invulnerableUntil;
    public Vector2 DashDirection { get; private set; }
    private float nextDashTime;
    private float invulnerableUntil;
    private int dashStepsLeft;
    private PlayerManager player;
    private PlayerHealth health;
    private Collider2D[] bodyColliders;
    private LayerMask[] savedExcludeLayers;
    private bool enemiesExcluded;

    private void Awake()
    {
        player = GetComponent<PlayerManager>();
        health = GetComponent<PlayerHealth>();
        lastDirection = Vector2.down;
    }
    private void Update()
    {
        if (!GameManager.AllowsGameplay) return;
        Vector2 look = (player.inputHandler.mouseWorldPosition - (Vector2)transform.position).normalized;
        if (look != Vector2.zero) lastDirection = look;
        if (player.inputHandler.isDashKeyDown) TryDash();
    }
    private void FixedUpdate()
    {
        if (!GameManager.AllowsGameplay) { player.rb.linearVelocity = Vector2.zero; return; }
        if (isDashing)
        {
            // Counting physics steps keeps the distance the same at any frame rate and across a pause.
            if (dashStepsLeft-- > 0)
            {
                player.rb.linearVelocity = DashDirection * data.dashSpeed;
                return;
            }
            EndDash();
            invulnerableUntil = Time.time + dashGrace;
        }
        currentSpeed = data.walkSpeed + bonusSpeed + UltimateSpeedBonus;
        player.rb.linearVelocity = player.inputHandler.moveInput * currentSpeed;
    }

    /// <summary>Dashes along the movement input, or along the aim when standing still, and thrusts the lance.</summary>
    public bool TryDash()
    {
        // The guide freezes time without leaving the Playing state, so it is checked separately.
        if (!isActiveAndEnabled || !GameManager.AllowsGameplay || HowToPlayGuideUI.IsOpen || !DashReady) return false;
        if (health != null && health.IsDead) return false;
        Vector2 direction = player.inputHandler.moveInput.sqrMagnitude > 0f ? player.inputHandler.moveInput : lastDirection;
        if (direction.sqrMagnitude <= 0f) return false;
        DashDirection = direction.normalized;
        dashStepsLeft = Mathf.Max(1, Mathf.RoundToInt(data.dashDuration / Time.fixedDeltaTime));
        nextDashTime = Time.time + DashCooldown;
        isDashing = true;
        ExcludeEnemies();
        AudioManager.Play(GameSound.Dash);
        player.rb.linearVelocity = DashDirection * data.dashSpeed;
        if (player.anim.Fx != null) player.anim.Fx.BeginDashTrail();
        // Awakening keeps the dash but replaces the lance, so only the dash animation plays then.
        if (player.combat.TryDashThrust(DashDirection, transform.position)) player.anim.TriggerDashShadow();
        else player.anim.TriggerDash();
        return true;
    }
    private void EndDash()
    {
        isDashing = false;
        dashStepsLeft = 0;
        RestoreEnemies();
    }
    private void ExcludeEnemies()
    {
        if (enemiesExcluded) return;
        var skills = GetComponent<ElementalSkills>();
        int enemyMask = skills != null ? skills.enemyLayer.value : 0;
        if (bodyColliders == null)
        {
            bodyColliders = GetComponents<Collider2D>();
            savedExcludeLayers = new LayerMask[bodyColliders.Length];
        }
        for (int i = 0; i < bodyColliders.Length; i++)
        {
            savedExcludeLayers[i] = bodyColliders[i].excludeLayers;
            if (!bodyColliders[i].isTrigger) bodyColliders[i].excludeLayers = savedExcludeLayers[i] | enemyMask;
        }
        enemiesExcluded = true;
    }
    private void RestoreEnemies()
    {
        if (!enemiesExcluded) return;
        enemiesExcluded = false;
        for (int i = 0; i < bodyColliders.Length; i++)
            if (bodyColliders[i] != null) bodyColliders[i].excludeLayers = savedExcludeLayers[i];
    }
    public void StopMovement()
    {
        EndDash();
        currentSpeed = 0f;
        if (player != null && player.rb != null) player.rb.linearVelocity = Vector2.zero;
    }
    private void OnDisable() => EndDash();
}
