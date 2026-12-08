using System.Collections.Generic;
using UnityEngine;

// Pooled player shots. Swept casts prevent small sprites tunnelling through enemies.
public class ArcaneProjectile : MonoBehaviour, IPoolable
{
    private AmmoLoadout owner;
    private AmmoLoadout.AmmoKind kind;
    private VongAmEffect artwork;
    private readonly RaycastHit2D[] collisions = new RaycastHit2D[64];
    private readonly HashSet<long> hitLives = new HashSet<long>();
    private Vector2 direction;
    private float damage, speed, age, distance, orbitAngle;
    private int bounces;
    private bool returning, fragment, captured, capturedOnce, split;
    public bool IsCaptured => captured;
    public void OnSpawn() { hitLives.Clear(); owner = null; artwork = null; }
    public void Init(AmmoLoadout source, AmmoLoadout.AmmoKind type, Vector2 aim, float power, float velocity, bool shard = false)
    {
        owner = source; kind = type; direction = aim.sqrMagnitude > 0f ? aim.normalized : Vector2.right;
        damage = power; speed = Mathf.Clamp(velocity, 8f, 24f); age = distance = 0f; bounces = 0;
        returning = captured = capturedOnce = split = false; fragment = shard;
        transform.right = direction;
        string name = shard ? "FrostShard" : type == AmmoLoadout.AmmoKind.Ricochet ? "RicochetProjectile" : type == AmmoLoadout.AmmoKind.Pin ? "PinProjectile" : "ReturnProjectile";
        artwork = owner.Skills.PlayEffect(name, transform.position, null, transform);
        if (artwork != null) artwork.transform.right = direction;
        owner.Register(this);
    }
    private void Update()
    {
        if (owner == null) { Release(); return; }
        if (!owner.CombatActive) return;
        if (captured)
        {
            orbitAngle += Time.deltaTime * 240f;
            float rad = orbitAngle * Mathf.Deg2Rad;
            transform.position = owner.Skills.GravityCenter + new Vector2(Mathf.Cos(rad) * 1.8f, Mathf.Sin(rad) * 1.1f);
            direction = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));
            SyncArt(); return;
        }
        if (!capturedOnce && !fragment && owner.TryCapture(this)) { Capture(); return; }
        age += Time.deltaTime;
        if (age >= 4f) { Release(); return; }
        if (kind == AmmoLoadout.AmmoKind.Return && !fragment)
        {
            if (!returning && distance >= 4.5f)
            {
                returning = true; hitLives.Clear(); owner.Skills.PlayEffect("ReturnTurn", transform.position);
            }
            if (returning)
            {
                Vector2 delta = owner.transform.position - transform.position;
                if (delta.magnitude <= speed * Time.deltaTime + 0.18f) { Release(); return; }
                direction = delta.normalized;
            }
        }
        Vector2 start = transform.position;
        float step = speed * Time.deltaTime;
        var filter = new ContactFilter2D { useTriggers = true }; filter.SetLayerMask(owner.Skills.enemyLayer);
        int count = Physics2D.CircleCast(start, 0.1f, direction, filter, collisions, step);
        // Process in distance order; a piercing return shot may cross multiple targets.
        for (int a = 0; a < count; a++) for (int b = a + 1; b < count; b++)
            if (collisions[b].distance < collisions[a].distance) { var swap = collisions[a]; collisions[a] = collisions[b]; collisions[b] = swap; }
        for (int i = 0; i < count; i++)
        {
            var collider = collisions[i].collider;
            var enemy = collider != null ? collider.GetComponentInParent<EnemyBase>() : null;
            if (enemy == null || enemy.IsDead || !hitLives.Add(AmmoLoadout.Life(enemy))) continue;
            Vector2 point = collisions[i].point;
            bool frozen = enemy.GetComponent<EnemyElementalState>()?.IsFrozen == true;
            owner.Hit(enemy, kind, damage, direction, point, fragment);
            if (owner == null || !owner.CombatActive) return;
            if (fragment || kind == AmmoLoadout.AmmoKind.Pin) { Release(); return; }
            if (kind == AmmoLoadout.AmmoKind.Ricochet)
            {
                if (frozen && !split) { split = true; owner.SplitFrost(point, direction, damage, enemy); }
                var next = bounces < 2 ? owner.Nearest(point, 3f, hitLives) : null;
                if (next == null) { Release(); return; }
                bounces++; damage *= 0.8f;
                direction = ((Vector2)next.transform.position - point).normalized;
                transform.position = point + direction * 0.12f;
                SyncArt(); return;
            }
        }
        transform.position = start + direction * step; distance += step;
        if (kind != AmmoLoadout.AmmoKind.Return && distance >= 12f) { Release(); return; }
        SyncArt();
    }
    private void Capture()
    {
        captured = capturedOnce = true;
        Vector2 delta = transform.position - (Vector3)owner.Skills.GravityCenter;
        orbitAngle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
    }
    public void LaunchFromWell(Vector2 aim)
    {
        if (!captured) return;
        captured = false; returning = false; age = distance = 0f;
        direction = aim.normalized; damage *= 1.2f; SyncArt();
    }
    private void SyncArt()
    {
        transform.right = direction;
        if (artwork != null) { artwork.transform.position = transform.position; artwork.transform.right = transform.right; }
    }
    public void Release() => gameObject.SetActive(false);
    public void IgnoreEnemy(EnemyBase enemy) { if (enemy != null) hitLives.Add(AmmoLoadout.Life(enemy)); }
    private void OnDisable()
    {
        if (artwork != null) artwork.Release(); artwork = null;
        if (owner != null) owner.Unregister(this); owner = null;
        hitLives.Clear(); captured = false;
    }
}
