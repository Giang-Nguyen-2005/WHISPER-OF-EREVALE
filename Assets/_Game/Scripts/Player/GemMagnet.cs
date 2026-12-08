using UnityEngine;

public class GemMagnet : MonoBehaviour
{
    public float Radius { get; private set; } = 1f;
    private readonly Collider2D[] hits = new Collider2D[128];
    private float nextScan;
    public void ApplyRank(int rank) => Radius = 1f + Mathf.Clamp(rank, 0, 3) * 0.35f;
    private void Update()
    {
        if (!GameManager.AllowsGameplay || Time.time < nextScan) return;
        nextScan = Time.time + 0.1f;
        var filter = new ContactFilter2D { useTriggers = true }; filter.SetLayerMask(LayerMask.GetMask("Gem"));
        int count = Physics2D.OverlapCircle(transform.position, Radius, filter, hits);
        for (int i = 0; i < count; i++) { hits[i].GetComponentInParent<ExpGem>()?.BeginPull(transform); hits[i] = null; }
    }
}
