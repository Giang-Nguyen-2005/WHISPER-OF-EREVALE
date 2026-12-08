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
        if (!GameManager.AllowsGameplay || isDead || amount <= 0) return 0;
        int before = currentHealth;
        currentHealth = Mathf.Min(GetTotalMaxHealth(), currentHealth + amount);
        if (currentHealth != before) PublishHealth();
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
        if (resonance != null && resonance.TryBlockDamage())
        {
            StartCoroutine(Invincibility());
            return;
        }
        currentHealth = Mathf.Max(0, currentHealth - damage);
        PublishHealth();
        StartCoroutine(HitFlash());
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.hitSFX);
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
        Color color = sprite.color;
        Vector3 scale = visual.localScale;
        sprite.color = new Color(2f, 2f, 2f, 1f);
        visual.localScale = scale * 1.15f;
        yield return new WaitForSecondsRealtime(0.08f);
        sprite.color = new Color(2.4f, 0.6f, 0.6f, 1f);
        visual.localScale = scale;
        yield return new WaitForSecondsRealtime(0.075f);
        sprite.color = color;
    }
    private void Die()
    {
        if (isDead) return;
        isDead = true;
        player.movement.StopMovement();
        player.anim.TriggerDeath();
        PlayerEvents.OnPlayerDeath?.Invoke();
        GameManager.Instance?.EndGame();
    }
}
