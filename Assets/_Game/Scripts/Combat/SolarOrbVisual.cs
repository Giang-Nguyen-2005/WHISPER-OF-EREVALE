using UnityEngine;

// Replace artwork only. The original orbit, trigger and damage component remain in charge.
public class SolarOrbVisual : MonoBehaviour
{
    private ElementalSkills owner;
    private SpriteRenderer[] original;
    private bool[] visible;
    private VongAmEffect effect;
    private Vector3 previous;
    private float phase;
    private bool hasPosition;

    private void Awake()
    {
        original = GetComponentsInChildren<SpriteRenderer>(true);
        visible = new bool[original.Length];
        for (int i = 0; i < original.Length; i++) visible[i] = original[i].enabled;
    }
    public void Setup(ElementalSkills skills, float normalizedPhase) { owner = skills; phase = normalizedPhase; }
    private void LateUpdate()
    {
        if (owner == null || !owner.isActiveAndEnabled) { Restore(); return; }
        if (!owner.CombatActive)
        {
            if (GameManager.Instance != null && (GameManager.Instance.State == RunState.Ended || GameManager.Instance.State == RunState.Ending)) Restore();
            return;
        }
        if (effect == null)
        {
            effect = owner.PlayEffect("SolarOrb", transform.position, null, transform);
            if (effect == null) return;
            for (int i = 0; i < original.Length; i++) original[i].enabled = false;
            var animator = effect.GetComponent<Animator>(); animator.Play(0, 0, phase); animator.Update(0f);
        }
        Vector2 direction = hasPosition ? transform.position - previous : Vector2.Perpendicular(transform.position - owner.transform.position);
        if (direction.sqrMagnitude > 0.000001f) effect.transform.right = direction;
        effect.transform.position = transform.position;
        previous = transform.position; hasPosition = true;
    }
    private void Restore()
    {
        if (effect != null) effect.Release(); effect = null; hasPosition = false;
        if (original != null) for (int i = 0; i < original.Length; i++) if (original[i] != null) original[i].enabled = visible[i];
    }
    private void OnDisable() => Restore();
}
