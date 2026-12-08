using System.Collections;
using UnityEngine;

public class GunWeapon : WeaponBase
{
    [SerializeField] private GunData data;
    [SerializeField] private string tagBullet;
    private PlayerManager player;
    private VongAmCombat resonance;
    private AmmoLoadout loadout;
    private readonly int[] magazines = { -1, -1, -1 };
    private float nextAttackTime;
    private int currentAmmo;
    private bool initialized;
    private Coroutine reloadRoutine;
    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => loadout != null ? loadout.MagazineSize : data.magSize;
    public bool IsReloading => reloadRoutine != null;
    public float ReloadTimeMultiplier { get; set; } = 1f;
    // bonusFireRate is now an attack-speed fraction: 0.9 means +90% shots/second.
    public float ShotInterval => Mathf.Max(0.05f, data.fireRate / (1f + Mathf.Max(0f, player.combat.bonusFireRate)));

    public override void Setup(PlayerManager owner)
    {
        player = owner;
        resonance = owner.GetComponent<VongAmCombat>();
        loadout = owner.GetComponent<AmmoLoadout>();
        if (!initialized) { currentAmmo = MagazineSize; initialized = true; }
        PublishAmmo();
    }
    public override void Attack()
    {
        if (!GameManager.AllowsGameplay || player == null || player.combat.currentWeapon != this || IsReloading) return;
        if (currentAmmo <= 0) { reloadRoutine = StartCoroutine(Reload()); return; }
        player.anim.SetShootBool(true);
        if (Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + ShotInterval;
        Shoot();
    }
    public override void StopAttack()
    {
        if (player != null) player.anim.SetShootBool(false);
    }
    public override void OnUnequip()
    {
        StopAttack();
        if (reloadRoutine != null) StopCoroutine(reloadRoutine);
        reloadRoutine = null;
        if (player != null) player.anim.SetReloadBool(false);
    }
    private void OnDisable() => OnUnequip();

    private void Shoot()
    {
        Vector2 direction = player.movement.lastDirection;
        Vector2 position = (Vector2)player.transform.position + direction * 0.4f;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (loadout != null)
        {
            if (!loadout.Shoot(position, direction, data.damage + player.combat.bonusDamage, data.speed)) return;
        }
        else
        {
            GameObject obj = ObjectPooler.Instance.GetFromPool(tagBullet, position, Quaternion.Euler(0, 0, angle));
            if (obj == null) return;
            if (obj.TryGetComponent(out Bullet bullet))
                bullet.Init(player.combat.bonusDamage + data.damage, data.speed, LayerMask.GetMask("Player"), data.bulletLifeTime, markSource: resonance);
        }
        currentAmmo--;
        player.anim.TriggerShoot();
        ManualCameraControl.Instance?.RequestShake(data.fireShake);
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.shootSFX);
        PublishAmmo();
    }
    private IEnumerator Reload()
    {
        loadout?.OnReload();
        player.anim.SetShootBool(false);
        player.anim.SetReloadBool(true);
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.reloadSFX);
        yield return new WaitForSeconds(data.reloadTime * Mathf.Clamp(ReloadTimeMultiplier, 0.4f, 1f));
        currentAmmo = MagazineSize;
        reloadRoutine = null;
        player.anim.SetReloadBool(false);
        PublishAmmo();
    }
    public void PublishAmmo()
    {
        if (player != null && player.combat.currentWeapon == this)
            PlayerEvents.OnAmmoChanged?.Invoke(currentAmmo, MagazineSize);
    }
    public void SwitchAmmo(AmmoLoadout.AmmoKind kind)
    {
        if (loadout == null) return;
        magazines[(int)loadout.Kind] = currentAmmo;
        OnUnequip();
        loadout.SetKind(kind);
        currentAmmo = magazines[(int)kind] < 0 ? MagazineSize : magazines[(int)kind];
        nextAttackTime = Mathf.Max(nextAttackTime, Time.time + 0.15f);
        PublishAmmo();
    }
    public void RequestReload()
    {
        if (!GameManager.AllowsGameplay || player == null || player.combat.currentWeapon != this || IsReloading || currentAmmo >= MagazineSize) return;
        reloadRoutine = StartCoroutine(Reload());
    }
}
