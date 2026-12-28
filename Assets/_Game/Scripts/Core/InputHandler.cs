using UnityEngine;

[DefaultExecutionOrder(-100)]
public class InputHandler : MonoBehaviour
{
    public Vector2 moveInput;
    public Vector2 mouseWorldPosition;
    
    [Header("Skill Inputs")]
    public bool isDashKeyDown;
    public bool isAttackKeyDown;
    public bool isPrimaryAttackHeld;

    [Header("Weapon Switch")]
    public bool isWeapon1KeyDown;
    public bool isWeapon2KeyDown;
    public bool isWeapon3KeyDown;

    // Auto-aim: the gun aims at the nearest enemy and fires on its own, so only movement,
    // the dash lance and Awakening are left to the player (and to touch later).
    private const float AutoAimRadius = 7f, AutoAimRefresh = 0.1f;
    private readonly EnemyQuery autoAimQuery = new EnemyQuery();
    private EnemyBase autoAimTarget;
    private float nextAutoAimAt;
    private LayerMask autoAimLayer;
    public EnemyBase AutoAimTarget => autoAimTarget;

    void Awake()
    {
        // Search enemies only: gems and projectiles would otherwise fill the query buffer in a crowded fight.
        var skills = GetComponent<ElementalSkills>();
        autoAimLayer = skills != null && skills.enemyLayer.value != 0 ? skills.enemyLayer : (LayerMask)Physics2D.AllLayers;
    }

    void Update()
    {
        if (!GameManager.AllowsGameplay || HowToPlayGuideUI.IsOpen)
        {
            moveInput = Vector2.zero;
            isDashKeyDown = isAttackKeyDown = false;
            isPrimaryAttackHeld = false;
            isWeapon1KeyDown = isWeapon2KeyDown = isWeapon3KeyDown = false;
            return;
        }
        float moveY = Input.GetAxisRaw("Vertical");
        float moveX = Input.GetAxisRaw("Horizontal");
        moveInput = new Vector2(moveX, moveY).normalized;

        if (Camera.main != null)
        {
            mouseWorldPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        }

        isDashKeyDown = Input.GetKeyDown(KeyCode.Space);
        isAttackKeyDown = Input.GetMouseButtonDown(0);
        isPrimaryAttackHeld = Input.GetMouseButton(0);
        if (PlayerProfile.SimpleControls) ApplyAutoAim();

        HandleWeaponInput();
    }

    private void ApplyAutoAim()
    {
        Vector2 origin = transform.position;
        if (Time.time >= nextAutoAimAt || autoAimTarget == null || autoAimTarget.IsDead || !autoAimTarget.gameObject.activeInHierarchy)
        {
            nextAutoAimAt = Time.time + AutoAimRefresh;
            autoAimTarget = null;
            float best = float.MaxValue;
            foreach (EnemyBase enemy in autoAimQuery.Find(origin, AutoAimRadius, autoAimLayer))
            {
                float distance = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (distance < best) { best = distance; autoAimTarget = enemy; }
            }
        }
        if (autoAimTarget != null)
        {
            mouseWorldPosition = autoAimTarget.transform.position;
            isPrimaryAttackHeld = true;
        }
        else
        {
            // No target: face the walking direction and hold fire to save ammo.
            if (moveInput.sqrMagnitude > 0f) mouseWorldPosition = origin + moveInput * 2f;
            isPrimaryAttackHeld = false;
        }
    }

    private void HandleWeaponInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SetWeapon(1);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SetWeapon(2);
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SetWeapon(3);
        else 
        {
            isWeapon1KeyDown = false;
            isWeapon2KeyDown = false;
            isWeapon3KeyDown = false;
        }
    }

    private void SetWeapon(int id)
    {
        isWeapon1KeyDown = (id == 1);
        isWeapon2KeyDown = (id == 2);
        isWeapon3KeyDown = (id == 3);
    }
}
