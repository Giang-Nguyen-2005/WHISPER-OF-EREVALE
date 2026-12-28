using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InGameHUD : MonoBehaviour
{
    [Header("Health UI")]
    [SerializeField] private Slider healthSlider;

    [Header("Ammo UI")]
    [SerializeField] private GameObject ammoContainer;
    [SerializeField] private TextMeshProUGUI ammoText;

    [Header("Weapon UI")]
    [SerializeField] private Image weaponIconImage;

    private PixelHudEffects effects;
    private PixelBar health;
    private void Awake() {
        PlaceHealthAboveHotbar();
        if (healthSlider != null)
        {
            health = ExperienceUI.Replace(healthSlider.transform, new Vector2Int(200, 18), PixelBar.Health);
            health.AddLabel(GameLocalization.VietnameseFont, 24f, TextAlignmentOptions.Center);
        }
        if (ammoContainer != null) ammoContainer.SetActive(false);
        effects = gameObject.AddComponent<PixelHudEffects>();
        effects.Setup(health);
    }

    private void OnEnable() {
        PlayerEvents.OnHealthChanged += UpdateHealth;
        PlayerEvents.OnAmmoChanged += UpdateAmmo;
        PlayerEvents.OnWeaponChanged += UpdateWeaponUI;
    }

    private void OnDisable() {
        PlayerEvents.OnHealthChanged -= UpdateHealth;
        PlayerEvents.OnAmmoChanged -= UpdateAmmo;
        PlayerEvents.OnWeaponChanged -= UpdateWeaponUI;
    }

    // The scene places the HP bar at the very bottom, where the runtime combat hotbar now sits.
    // Lift it just above the hotbar (hotbar top = 76 units on the 1280x720 HUD = 114 on this 1920x1080 canvas).
    private void PlaceHealthAboveHotbar() {
        if (healthSlider == null) return;
        var rect = (RectTransform)healthSlider.transform;
        if (rect.anchorMin.y > 0.01f || rect.anchorMax.y > 0.01f) return;
        float halfHeight = rect.rect.height * rect.localScale.y * rect.pivot.y;
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 118f + halfHeight);
    }

    private void UpdateHealth(int current, int max) {
        healthSlider.maxValue = max;
        healthSlider.value = current;
        effects.Health(current, max);
        if (health == null) return;
        health.SetSegments(Mathf.Max(1, Mathf.RoundToInt(max / 20f)));
        health.Set((float)current / Mathf.Max(1, max)); health.SetLabel(current + " / " + max);
    }

    private void UpdateAmmo(int current, int max) {
        ammoText.text = $"{current} / {max}";
    }

    private void UpdateWeaponUI(WeaponBase weapon) {
        if (weapon == null) {
            weaponIconImage.enabled = false;
            ammoContainer.SetActive(false);
            return;
        }

        weaponIconImage.enabled = true;
        weaponIconImage.sprite = weapon.weaponIcon;
        // The combat hotbar already shows the magazine (classic) and Simple Controls reload
        // automatically, so this older bottom-left counter would only duplicate it.
        ammoContainer.SetActive(false);
        // In Simple Controls the gun fires by itself: the lone weapon icon in the corner is noise.
        var weaponContainer = weaponIconImage.transform.parent != null ? weaponIconImage.transform.parent.parent : null;
        if (weaponContainer != null && weaponContainer.GetComponent<Canvas>() == null)
            weaponContainer.gameObject.SetActive(!PlayerProfile.SimpleControls);
        if (weapon is GunWeapon gun) UpdateAmmo(gun.CurrentAmmo, gun.MagazineSize);
    }
}