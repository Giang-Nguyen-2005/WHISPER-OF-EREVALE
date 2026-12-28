using System.Collections.Generic;
using UnityEngine;

public class FireballDamage : MonoBehaviour
{
    [Header("Damage Settings")]
    public int baseDamage = 15; 
    public float hitCooldown = 0.5f;
    private PlayerManager player;
    private ElementalSkills elemental;
    private Dictionary<Collider2D, float> lastHitTimes = new Dictionary<Collider2D, float>();

    public void Setup(PlayerManager _player)
    {
        player = _player;
        elemental = player != null ? player.GetComponent<ElementalSkills>() : null;
        lastHitTimes.Clear();
    }

    // Dùng Stay vì cầu lửa bay xuyên qua và có thể nằm trên người quái nhiều frame
    private void OnTriggerStay2D(Collider2D other)
    {
        if (!GameManager.AllowsGameplay) return;
        if (other.TryGetComponent(out IDamageable hitTarget))
        {
            if (other.CompareTag("Player")) return;

            if (lastHitTimes.TryGetValue(other, out float lastHitTime))
            {
                if (Time.time < lastHitTime + hitCooldown) return;
            }

            int finalDamage = baseDamage;
            if (player != null && player.combat != null)
            {
                finalDamage = player.combat.ScaleDamage(baseDamage);
            }

            EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy != null) elemental?.Ignite(enemy);
            // Apply burn before the direct hit, so a lethal flame hit can explode.
            if (enemy != null) enemy.TakeHit(finalDamage, DamageSource.Fire); else hitTarget.TakeDamage(finalDamage);

            // 5. Ghi lại thời gian vừa đốt
            lastHitTimes[other] = Time.time;
        }
    }

    // Dọn dẹp bộ nhớ khi quái đi ra khỏi cầu lửa (hoặc chết)
    private void OnTriggerExit2D(Collider2D other)
    {
        if (lastHitTimes.ContainsKey(other))
        {
            lastHitTimes.Remove(other);
        }
    }
    private void OnDisable() => lastHitTimes.Clear();
}
