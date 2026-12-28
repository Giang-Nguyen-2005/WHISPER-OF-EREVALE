using UnityEngine;

public class SmiteDamage : MonoBehaviour
{
    private int damage;
    private PlayerManager player;

    public void Init(int smiteDamage, PlayerManager pManager)
    {
        damage = smiteDamage;
        player = pManager;
        
        Destroy(gameObject, 0.28f); 
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!GameManager.AllowsGameplay) return;
        if (other.TryGetComponent(out IDamageable hitTarget))
        {
            if (other.CompareTag("Player")) return;
            
            int finalDamage = damage;
            if (player != null && player.combat != null)
            {
                finalDamage = player.combat.ScaleDamage(damage);
            }

            if (hitTarget is EnemyBase enemy) enemy.TakeHit(finalDamage, DamageSource.Storm); else hitTarget.TakeDamage(finalDamage);
            
            GetComponent<Collider2D>().enabled = false;
        }
    }
}