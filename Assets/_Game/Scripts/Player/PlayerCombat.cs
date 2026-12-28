using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerCombat : MonoBehaviour
{
    public WeaponBase currentWeapon;
    public WeaponBase spearWeapon;
    public WeaponBase gunWeapon;
    [Tooltip("Fractional attack-speed bonus; 0.9 = +90% shots per second.")]
    public float bonusFireRate;
    [Tooltip("Flat bonus from the camp shop, added to each hit before the percentage.")]
    public int bonusDamage;
    [Tooltip("Fractional damage bonus of this run; 1.5 = +150% for every source.")]
    public float bonusDamagePercent;
    /// <summary>
    /// Final damage of one player hit. Call it once per source: values derived from an already scaled hit
    /// (pins, bounces, frost shards) must not be scaled again. flatShare 0 is for damage-over-time ticks.
    /// </summary>
    public int ScaleDamage(float baseDamage, float flatShare = 1f) =>
        Mathf.RoundToInt((baseDamage + bonusDamage * flatShare) * (1f + Mathf.Max(0f, bonusDamagePercent)));
    [SerializeField] private bool mouseCombat;
    private bool quickThrustActive, dashThrustActive;
    private float quickThrustEndsAt;
    public bool UsesMouseCombat => mouseCombat;
    public bool IsQuickThrustActive => quickThrustActive;
    // Cooldown of the standing thrust only; the dash lance has its own in PlayerMovement.
    public float SecondaryCooldownRemaining => spearWeapon is SpearWeapon spear ? spear.CooldownRemaining : 0f;
    public WeaponBase WeaponToRestore => mouseCombat ? gunWeapon : currentWeapon;
    private PlayerManager player;
    private UltimateController ultimate;

    private void Awake()
    {
        player = GetComponent<PlayerManager>();
        ultimate = GetComponent<UltimateController>();
    }
    private void Start()
    {
        WeaponBase initial = mouseCombat ? gunWeapon : currentWeapon != null ? currentWeapon : gunWeapon;
        currentWeapon = null;
        SwitchWeapon(initial);
    }
    private void Update()
    {
        if (HowToPlayGuideUI.IsOpen) return;
        if (!GameManager.AllowsGameplay)
        {
            currentWeapon?.StopAttack();
            if (GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended))
                quickThrustActive = false;
            return;
        }
        if (ultimate != null && ultimate.isUltimateActive) return;
        if (mouseCombat)
        {
            // Auto-fire does not come from the mouse, so a cursor resting on a HUD button must not stop it.
            bool pointerOverUI = !PlayerProfile.SimpleControls && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            HandleMouseCombat(player.inputHandler.isPrimaryAttackHeld, false, pointerOverUI);
            return;
        }
        if (player.inputHandler.isWeapon1KeyDown) SwitchWeapon(null);
        if (player.inputHandler.isWeapon2KeyDown) SwitchWeapon(spearWeapon);
        if (player.inputHandler.isWeapon3KeyDown) SwitchWeapon(gunWeapon);
        if (currentWeapon == null) return;
        if (Input.GetMouseButton(0) && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())) currentWeapon.Attack();
        else currentWeapon.StopAttack();
    }

    // The lance half of the Space dash. PlayerMovement owns the shared cooldown.
    public bool TryDashThrust(Vector2 direction, Vector2 dashStart)
    {
        if (!mouseCombat || !GameManager.AllowsGameplay || !(spearWeapon is SpearWeapon spear)) return false;
        if (ultimate != null && ultimate.isUltimateActive) return false;
        Equip(spearWeapon, true);
        if (!spear.BeginDashThrust(direction, dashStart)) return false;
        quickThrustActive = dashThrustActive = true;
        return true;
    }

    // Runtime input and PlayMode tests share this routing, including UI and ultimate guards.
    // The standing thrust (secondaryPressed) has no key any more; Space thrusts through TryDashThrust.
    public void HandleMouseCombat(bool primaryHeld, bool secondaryPressed, bool pointerOverUI)
    {
        if (!mouseCombat || !GameManager.AllowsGameplay || (ultimate != null && ultimate.isUltimateActive)) return;
        if (quickThrustActive)
        {
            // A dash thrust gives the gun back as soon as its hit has landed, which is when the dash ends.
            bool fromDash = dashThrustActive;
            if (fromDash ? player.movement.isDashing || ((SpearWeapon)spearWeapon).IsHitPending : Time.time < quickThrustEndsAt) return;
            quickThrustActive = false;
            Equip(gunWeapon, fromDash);
        }
        if (pointerOverUI) { currentWeapon?.StopAttack(); return; }
        if (secondaryPressed && spearWeapon is SpearWeapon spear && spear.CanAttack)
        {
            Vector2 aim = player.inputHandler.mouseWorldPosition - (Vector2)transform.position;
            if (aim.sqrMagnitude > 0f) player.movement.lastDirection = aim.normalized;
            SwitchWeapon(spearWeapon);
            quickThrustActive = true;
            dashThrustActive = false;
            quickThrustEndsAt = Time.time + spear.AttackDuration;
            spear.Attack();
            return;
        }
        if (currentWeapon != gunWeapon) return;
        if (primaryHeld) gunWeapon.Attack();
        else gunWeapon.StopAttack();
    }
    public void SwitchWeapon(WeaponBase newWeapon) => Equip(newWeapon, false);
    /// <summary>Cancels everything in progress, including a reload that is running behind a dash thrust.</summary>
    public void StopWeapons()
    {
        currentWeapon?.OnUnequip();
        if (gunWeapon != null) gunWeapon.OnUnequip();
        if (spearWeapon != null) spearWeapon.OnUnequip();
    }
    private void Equip(WeaponBase newWeapon, bool forDash)
    {
        if (currentWeapon == newWeapon) return;
        if (newWeapon != spearWeapon) quickThrustActive = false;
        if (forDash) currentWeapon?.OnDashSwap();
        else StopWeapons();
        player.anim.CancelWeaponActions();
        if (forDash && newWeapon == gunWeapon) player.anim.ShowGunPose();
        currentWeapon = newWeapon;
        if (currentWeapon != null) currentWeapon.Setup(player);
        player.anim.UpdateWeaponAnimation(currentWeapon != null ? currentWeapon.animationID : 0);
        PlayerEvents.OnWeaponChanged?.Invoke(currentWeapon);
    }
    private void OnDisable() => quickThrustActive = false;
}
