using UnityEngine;

public class UltimateController : MonoBehaviour
{
    public int maxMana = 100;
    public int currentMana;
    public float duration = 10f;
    public float speedBoost = 2f;
    public GameObject specialGunObject;
    public string specialBulletTag = "SpecialBullet";
    public float fireRate = 0.1f;
    public GameObject screenVFX;
    public bool isUltimateActive;
    private PlayerManager player;
    private WeaponBase savedWeapon;
    private float fireTimer;
    private float timeLeft;
    private void Awake() => player = GetComponent<PlayerManager>();
    private void Start()
    {
        if (specialGunObject != null) specialGunObject.SetActive(false);
        PlayerEvents.OnManaChanged?.Invoke(currentMana, maxMana);
    }
    private void Update()
    {
        if (!GameManager.AllowsGameplay) return;
        if (Input.GetKeyDown(KeyCode.R)) ActivateUltimate();
        if (!isUltimateActive) return;
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { CancelUltimate(); return; }
        fireTimer -= Time.deltaTime;
        if (fireTimer > 0f) return;
        fireTimer = Mathf.Max(0.05f, fireRate);
        Vector2 direction = player.movement.lastDirection;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        GameObject obj = ObjectPooler.Instance.GetFromPool(specialBulletTag,
            transform.position + (Vector3)direction * 0.5f, Quaternion.Euler(0, 0, angle));
        if (obj != null && obj.TryGetComponent(out Bullet bullet))
            bullet.Init(50f + player.combat.bonusDamage, 15f, LayerMask.GetMask("Player"), 2f);
    }
    public void ActivateUltimate()
    {
        if (!GameManager.AllowsGameplay || isUltimateActive || currentMana < maxMana) return;
        savedWeapon = player.combat.WeaponToRestore;
        player.combat.SwitchWeapon(null);
        isUltimateActive = true;
        timeLeft = duration;
        fireTimer = 0f;
        currentMana = 0;
        player.movement.UltimateSpeedBonus = speedBoost;
        if (specialGunObject != null) specialGunObject.SetActive(true);
        if (screenVFX != null) screenVFX.SetActive(true);
        PlayerEvents.OnManaChanged?.Invoke(currentMana, maxMana);
    }
    public void CancelUltimate() => EndUltimate(GameManager.AllowsGameplay);

    private void EndUltimate(bool restoreWeapon)
    {
        if (!isUltimateActive) return;
        isUltimateActive = false;
        if (player != null)
        {
            if (player.movement != null) player.movement.UltimateSpeedBonus = 0f;
            if (restoreWeapon) player.combat.SwitchWeapon(savedWeapon);
        }
        savedWeapon = null;
        if (specialGunObject != null) specialGunObject.SetActive(false);
        if (screenVFX != null) screenVFX.SetActive(false);
    }
    // Scene teardown must not switch weapons on objects that are being destroyed.
    private void OnDisable() => EndUltimate(false);
    public void AddMana(int amount)
    {
        if (isUltimateActive) return;
        currentMana = Mathf.Clamp(currentMana + amount, 0, maxMana);
        PlayerEvents.OnManaChanged?.Invoke(currentMana, maxMana);
    }
}
