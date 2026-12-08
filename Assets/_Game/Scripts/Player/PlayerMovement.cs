using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public PlayerData data;
    public float currentSpeed;
    public Vector2 lastDirection = Vector2.down;
    public bool isDashing;
    public bool isRunSkillActive;
    [SerializeField] private float runDuration = 10f;
    [SerializeField] private float runCooldown = 15f;
    [SerializeField] private float dashCooldown = 7f;
    public float bonusSpeed;
    // Temporary buffs never enter the permanent upgrade calculation.
    public float UltimateSpeedBonus { get; set; }
    public float DashCooldownReduction { get; set; }
    private float nextRunTime;
    private float nextDashTime;
    private PlayerManager player;
    private void Awake()
    {
        player = GetComponent<PlayerManager>();
        lastDirection = Vector2.down;
    }
    private void Update()
    {
        if (!GameManager.AllowsGameplay) return;
        Vector2 look = (player.inputHandler.mouseWorldPosition - (Vector2)transform.position).normalized;
        if (look != Vector2.zero) lastDirection = look;
        if (player.inputHandler.isRunSkillDown && Time.time >= nextRunTime && !isDashing)
            StartCoroutine(RunSkill());
        if (player.inputHandler.isDashKeyDown && Time.time >= nextDashTime && !isDashing && player.inputHandler.moveInput != Vector2.zero)
            StartCoroutine(Dash());
    }
    private void FixedUpdate()
    {
        if (!GameManager.AllowsGameplay) { player.rb.linearVelocity = Vector2.zero; return; }
        if (isDashing) return;
        currentSpeed = (isRunSkillActive ? data.runSpeed : data.walkSpeed) + bonusSpeed + UltimateSpeedBonus;
        player.rb.linearVelocity = player.inputHandler.moveInput * currentSpeed;
    }
    private IEnumerator RunSkill()
    {
        isRunSkillActive = true;
        nextRunTime = Time.time + runCooldown;
        yield return new WaitForSeconds(runDuration);
        isRunSkillActive = false;
    }
    private IEnumerator Dash()
    {
        isDashing = true;
        nextDashTime = Time.time + Mathf.Max(1f, dashCooldown - DashCooldownReduction);
        player.rb.linearVelocity = player.inputHandler.moveInput * data.dashSpeed;
        player.anim.TriggerDash();
        yield return new WaitForSeconds(data.dashDuration);
        isDashing = false;
    }
    public void StopMovement()
    {
        StopAllCoroutines();
        isDashing = isRunSkillActive = false;
        currentSpeed = 0f;
        if (player != null && player.rb != null) player.rb.linearVelocity = Vector2.zero;
    }
}
