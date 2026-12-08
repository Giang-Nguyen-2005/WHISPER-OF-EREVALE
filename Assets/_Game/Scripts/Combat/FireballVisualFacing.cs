using UnityEngine;

// The parent owns the orbit and trigger. Only the artwork follows the flight direction.
public class FireballVisualFacing : MonoBehaviour
{
    private Vector3 previousPosition;
    private bool hasPosition;

    private void OnEnable() => hasPosition = false;

    private void LateUpdate()
    {
        Vector3 position = transform.parent.position;
        Vector2 direction = position - previousPosition;
        if (!hasPosition)
        {
            var orbit = GetComponentInParent<OrbitController>();
            if (orbit == null) return;
            Vector2 radius = position - orbit.transform.position;
            direction = Vector2.Perpendicular(radius) * Mathf.Sign(orbit.orbitSpeed);
            if (radius.sqrMagnitude == 0f) return;
        }

        if (direction.sqrMagnitude > 0.00000001f)
            transform.right = direction;
        previousPosition = position;
        hasPosition = true;
    }
}
