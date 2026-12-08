using UnityEngine;

public class HostileProjectile : MonoBehaviour
{
    public enum Motion { Straight, Return }
    private CampaignBoss owner;
    private int life, damage;
    private Vector2 direction;
    private float speed, age;
    private bool poison, resolved;
    private Motion motion;
    public void Init(CampaignBoss source, Vector2 aim, float velocity, int power, Motion path, bool leavePoison)
    {
        owner = source; life = source.SpawnVersion; direction = aim.normalized; speed = velocity; damage = power;
        motion = path; poison = leavePoison; age = 0f; resolved = false; transform.right = direction;
    }
    private bool Valid => owner != null && owner.SpawnVersion == life && owner.CanResolve;
    private void Update()
    {
        if (owner == null || owner.SpawnVersion != life || owner.IsDead || !owner.isActiveAndEnabled) { Finish(false); return; }
        if (!Valid) { if (GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended)) Finish(false); return; }
        age += Time.deltaTime;
        if (motion == Motion.Return && age >= 0.8f)
        {
            Vector2 delta = owner.transform.position - transform.position;
            if (delta.magnitude < 0.45f) { Finish(false); return; }
            direction = delta.normalized;
        }
        float multiplier = AmmoLoadout.Instance != null ? AmmoLoadout.Instance.SteamMultiplier(transform.position) : 1f;
        transform.position += (Vector3)(direction * speed * multiplier * Time.deltaTime); transform.right = direction;
        if (age >= (poison ? 1.5f : 3.2f)) Finish(poison, poison);
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (resolved || !Valid) return;
        var health = other.GetComponentInParent<PlayerHealth>(); if (health == null || health.IsDead) return;
        health.TakeDamage(damage); Finish(poison, true);
    }
    private void Finish(bool pool, bool showHit = false)
    {
        if (resolved) return; resolved = true;
        if (showHit && Valid) owner.ProjectileImpact(transform.position);
        if (pool && Valid) owner.PoisonLand(transform.position);
        gameObject.SetActive(false);
    }
    private void OnDisable() { if (owner != null) owner.Unregister(this); owner = null; resolved = true; }
}
