using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    public PlayerData data;
    private int currentHealth;
    private bool isDead;
    private bool isInvincible;
    private float bonusMaxHealth;
    private PlayerManager player;
    private VongAmCombat resonance;
    public int CurrentHealth => currentHealth;
    public bool IsDead => isDead;
    public int GetTotalMaxHealth() => data.maxHealth + Mathf.RoundToInt(bonusMaxHealth);

    private void Awake()
    {
        player = GetComponent<PlayerManager>();
        resonance = GetComponent<VongAmCombat>();
        currentHealth = GetTotalMaxHealth();
    }
    private void Start() => PublishHealth();
    private void PublishHealth() => PlayerEvents.OnHealthChanged?.Invoke(currentHealth, GetTotalMaxHealth());
    public int Heal(int amount)
    {
        return GameManager.AllowsGameplay ? Restore(amount) : 0;
    }
    /// <summary>Heals even while the game is held, which is when upgrade cards are applied.</summary>
    public int Restore(int amount)
    {
        if (isDead || amount <= 0) return 0;
        int before = currentHealth;
        currentHealth = Mathf.Min(GetTotalMaxHealth(), currentHealth + amount);
        if (currentHealth != before) { PublishHealth(); CombatJuiceSystem.ShowPlayer(transform.position, currentHealth - before, true); }
        return currentHealth - before;
    }
    public void UpdateMaxHealth(float value, StatModifier.StatOperation operation)
    {
        int oldMax = GetTotalMaxHealth();
        if (operation == StatModifier.StatOperation.Add) bonusMaxHealth += value;
        else bonusMaxHealth = oldMax * value - data.maxHealth;
        currentHealth = Mathf.Clamp(currentHealth + Mathf.Max(0, GetTotalMaxHealth() - oldMax), 0, GetTotalMaxHealth());
        PublishHealth();
    }
    public void TakeDamage(int damage)
    {
        if (!GameManager.AllowsGameplay || isDead || isInvincible || damage <= 0) return;
        // Checked before the Echo guard, so a dash never spends it.
        if (player != null && player.movement != null && player.movement.IsInvulnerable) return;
        if (resonance != null && resonance.TryBlockDamage())
        {
            AudioManager.Play(GameSound.GuardBlock);
            StartCoroutine(Invincibility());
            return;
        }
        int before = currentHealth;
        currentHealth = Mathf.Max(0, currentHealth - damage);
        PlayerEvents.OnDamageTaken?.Invoke(before - currentHealth);
        CombatJuiceSystem.ShowPlayer(transform.position, before - currentHealth, false);
        PublishHealth();
        StartCoroutine(HitFlash());
        AudioManager.Play(GameSound.PlayerHurt);
        if (currentHealth == 0) Die();
        else StartCoroutine(Invincibility());
    }
    private IEnumerator Invincibility()
    {
        isInvincible = true;
        yield return new WaitForSeconds(data.invincibilityDuration);
        isInvincible = false;
    }
    private IEnumerator HitFlash()
    {
        SpriteRenderer sprite = player.anim.GetComponentInChildren<SpriteRenderer>();
        if (sprite == null) yield break;
        Transform visual = sprite.transform;
        Vector3 scale = visual.localScale;
        // White blinks instead of a red tint: red vanished inside the red attack warnings.
        if (player.anim.Fx != null) player.anim.Fx.HurtFlash();
        visual.localScale = scale * 1.15f;
        yield return new WaitForSecondsRealtime(0.08f);
        visual.localScale = scale;
    }
    private void Die()
    {
        if (isDead) return;
        isDead = true;
        player.movement.StopMovement();
        player.anim.TriggerDeath();
        AudioManager.Play(GameSound.PlayerDeath);
        PlayerEvents.OnPlayerDeath?.Invoke();
        GameManager.Instance?.EndGame();
    }
}
