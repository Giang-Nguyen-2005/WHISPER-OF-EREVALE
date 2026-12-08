using System.Collections.Generic;
using UnityEngine;

// One reusable query per caller; multi-collider enemies appear only once.
public sealed class EnemyQuery
{
    private readonly Collider2D[] colliders = new Collider2D[256];
    private readonly HashSet<EnemyBase> seen = new HashSet<EnemyBase>();
    private readonly List<EnemyBase> enemies = new List<EnemyBase>(128);
    public List<EnemyBase> Find(Vector2 center, float radius, LayerMask layer)
    {
        enemies.Clear();
        seen.Clear();
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(layer);
        int count = Physics2D.OverlapCircle(center, radius, filter, colliders);
        for (int i = 0; i < count; i++)
        {
            var enemy = colliders[i].GetComponentInParent<EnemyBase>();
            colliders[i] = null;
            if (enemy != null && enemy.gameObject.activeInHierarchy && !enemy.IsDead && seen.Add(enemy)) enemies.Add(enemy);
        }
        return enemies;
    }
}
