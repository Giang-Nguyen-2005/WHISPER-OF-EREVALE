using UnityEngine;

// Added once to a pooled enemy. All mark state is cleared when that enemy dies/recycles.
public class ResonanceMark : MonoBehaviour
{
    private VongAmCombat owner;
    private VongAmEffect visual;
    private float remaining;
    public VongAmCombat Owner => owner;
    public bool IsMarked => owner != null && remaining > 0f;
    public float RemainingTime => remaining;

    public void Apply(VongAmCombat source, float lifetime)
    {
        if (owner != null && owner != source) Clear();
        owner = source;
        remaining = lifetime;
        owner.RegisterMark(this);
        if (visual != null && visual.gameObject.activeSelf) return;
        var collider = GetComponent<Collider2D>();
        float top = collider != null ? collider.bounds.max.y - transform.position.y : 0.4f;
        var sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) top = Mathf.Max(top, sprite.bounds.max.y - transform.position.y);
        visual = owner.PlayMark(transform, new Vector3(0f, top + 0.35f, 0f));
    }

    public bool Consume(VongAmCombat source)
    {
        if (!IsMarked || owner != source) return false;
        Clear();
        return true;
    }

    public void Clear()
    {
        VongAmCombat previous = owner;
        owner = null;
        remaining = 0f;
        if (visual != null && visual.gameObject.activeSelf) visual.Release();
        visual = null;
        if (previous != null) previous.ForgetMark(this);
    }

    private void Update()
    {
        if (owner == null || !owner.isActiveAndEnabled) { Clear(); return; }
        if (!GameManager.AllowsGameplay) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0f) Clear();
    }

    private void OnDisable() => Clear();
}
