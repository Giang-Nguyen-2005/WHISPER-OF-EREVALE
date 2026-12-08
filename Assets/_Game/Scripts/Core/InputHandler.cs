using UnityEngine;

[DefaultExecutionOrder(-100)]
public class InputHandler : MonoBehaviour
{
    public Vector2 moveInput;
    public Vector2 mouseWorldPosition;
    
    [Header("Skill Inputs")]
    public bool isRunSkillDown;
    public bool isDashKeyDown;
    public bool isAttackKeyDown;
    public bool isPrimaryAttackHeld;
    public bool isSecondaryAttackDown;

    [Header("Weapon Switch")]
    public bool isWeapon1KeyDown;
    public bool isWeapon2KeyDown;
    public bool isWeapon3KeyDown;

    void Update()
    {
        if (!GameManager.AllowsGameplay)
        {
            moveInput = Vector2.zero;
            isRunSkillDown = isDashKeyDown = isAttackKeyDown = false;
            isPrimaryAttackHeld = isSecondaryAttackDown = false;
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

        isRunSkillDown = Input.GetKeyDown(KeyCode.Z); 
        isDashKeyDown = Input.GetKeyDown(KeyCode.Space);
        isAttackKeyDown = Input.GetMouseButtonDown(0);
        isPrimaryAttackHeld = Input.GetMouseButton(0);
        isSecondaryAttackDown = Input.GetMouseButtonDown(1);

        HandleWeaponInput();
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
