using UnityEngine;

public class PlayerVisuals : MonoBehaviour
{
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private Animator shadowAnimator;

    private PlayerManager player;
    /// <summary>Flashes and dash trail; null until Start.</summary>
    public PlayerSpriteFx Fx { get; private set; }

    void Start()
    {
        player = GetComponent<PlayerManager>();
        if (playerAnimator == null) playerAnimator = transform.Find("Visuals")?.GetComponent<Animator>();
        if (shadowAnimator == null) shadowAnimator = transform.Find("Shadow")?.GetComponent<Animator>();
        Fx = gameObject.AddComponent<PlayerSpriteFx>();
        Fx.Setup(playerAnimator != null ? playerAnimator.GetComponent<SpriteRenderer>() : null, player.movement);
    }

    void Update()
    {
        if (playerAnimator == null || !GameManager.AllowsGameplay) return;

        Vector2 moveInput = player.inputHandler.moveInput;
        Vector2 lookDir = player.movement.lastDirection; 
        if (player.combat.currentWeapon is SpearWeapon spear && spear.IsArcaneThrustActive)
            lookDir = spear.ThrustDirection;
        float speed = moveInput.magnitude * player.movement.currentSpeed;

        playerAnimator.SetFloat("Speed", speed, 0.03f, Time.deltaTime);

        const float blendMultiplier = 0.5f; // Walk ring of the blend tree; the outer ring was the old sprint.

        playerAnimator.SetFloat("InputX", lookDir.x * blendMultiplier);
        playerAnimator.SetFloat("InputY", lookDir.y * blendMultiplier);

        if (moveInput.magnitude > 0.05f)
        {
            shadowAnimator.SetFloat("InputX", moveInput.x);
            shadowAnimator.SetFloat("InputY", moveInput.y);
        }
    }

    public void TriggerDash() 
    { 
        playerAnimator.SetTrigger("Dash"); 
        TriggerDashShadow();
    }
    // The dash lance plays the thrust on the body, so only the shadow uses its dash clip.
    public void TriggerDashShadow() { if (shadowAnimator != null) shadowAnimator.SetTrigger("Dash Shadow"); }

    public void TriggerAttack() => playerAnimator.SetTrigger("Attack");
    public void TriggerDeath() { playerAnimator.SetTrigger("Death"); if(shadowAnimator != null) shadowAnimator.SetTrigger("Death Shadow"); }
    public void TriggerShoot() => playerAnimator.SetTrigger("TriggerShoot");
    public void SetShootBool(bool isShooting) => playerAnimator.SetBool("Shoot", isShooting);
    public void SetReloadBool(bool isReloading) => playerAnimator.SetBool("isReloading", isReloading);
    public void CancelWeaponActions()
    {
        playerAnimator.ResetTrigger("Attack");
        playerAnimator.ResetTrigger("TriggerShoot");
        playerAnimator.SetBool("Shoot", false);
        playerAnimator.SetBool("isReloading", false);
    }
    // Leaves the long thrust clip at once, so the gun never fires from the spear pose.
    public void ShowGunPose() => playerAnimator.Play("Idle_Gun", 0);
    public void UpdateWeaponAnimation(int id) => playerAnimator.SetInteger("WeaponType", id);
}
