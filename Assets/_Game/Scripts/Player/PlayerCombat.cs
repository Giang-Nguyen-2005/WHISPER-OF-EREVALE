using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerCombat : MonoBehaviour
{
    public WeaponBase currentWeapon;
    public WeaponBase spearWeapon;
    public WeaponBase gunWeapon;
    [Tooltip("Fractional attack-speed bonus; 0.9 = +90% shots per second.")]
    public float bonusFireRate;
    public int bonusDamage;
    [SerializeField] private bool mouseCombat;
    private bool quickThrustActive;
    private float quickThrustEndsAt;
    public bool UsesMouseCombat => mouseCombat;
    public bool IsQuickThrustActive => quickThrustActive;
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
            HandleMouseCombat(player.inputHandler.isPrimaryAttackHeld, player.inputHandler.isSecondaryAttackDown,
                EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
            return;
        }
        if (player.inputHandler.isWeapon1KeyDown) SwitchWeapon(null);
        if (player.inputHandler.isWeapon2KeyDown) SwitchWeapon(spearWeapon);
        if (player.inputHandler.isWeapon3KeyDown) SwitchWeapon(gunWeapon);
        if (currentWeapon == null) return;
        if (Input.GetMouseButton(0) && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())) currentWeapon.Attack();
        else currentWeapon.StopAttack();
    }

    // Runtime input and PlayMode tests share this routing, including UI and ultimate guards.
    public void HandleMouseCombat(bool primaryHeld, bool secondaryPressed, bool pointerOverUI)
    {
        if (!mouseCombat || !GameManager.AllowsGameplay || (ultimate != null && ultimate.isUltimateActive)) return;
        if (quickThrustActive)
        {
            if (Time.time < quickThrustEndsAt) return;
            quickThrustActive = false;
            SwitchWeapon(gunWeapon);
        }
        if (pointerOverUI) { currentWeapon?.StopAttack(); return; }
        if (secondaryPressed && spearWeapon is SpearWeapon spear && spear.CanAttack)
        {
            Vector2 aim = player.inputHandler.mouseWorldPosition - (Vector2)transform.position;
            if (aim.sqrMagnitude > 0f) player.movement.lastDirection = aim.normalized;
            SwitchWeapon(spearWeapon);
            quickThrustActive = true;
            quickThrustEndsAt = Time.time + spear.AttackDuration;
            spear.Attack();
            return;
        }
        if (currentWeapon != gunWeapon) return;
        if (primaryHeld) gunWeapon.Attack();
        else gunWeapon.StopAttack();
    }
    public void SwitchWeapon(WeaponBase newWeapon)
    {
        if (currentWeapon == newWeapon) return;
        if (newWeapon != spearWeapon) quickThrustActive = false;
        currentWeapon?.OnUnequip();
        player.anim.CancelWeaponActions();
        currentWeapon = newWeapon;
        if (currentWeapon != null) currentWeapon.Setup(player);
        player.anim.UpdateWeaponAnimation(currentWeapon != null ? currentWeapon.animationID : 0);
        PlayerEvents.OnWeaponChanged?.Invoke(currentWeapon);
    }
    private void OnDisable() => quickThrustActive = false;
}
