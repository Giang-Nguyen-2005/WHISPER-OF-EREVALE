using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class CampDepthSort : MonoBehaviour
{
    private SpriteRenderer sprite;
    private void Awake() => sprite = GetComponent<SpriteRenderer>();
    private void LateUpdate() => sprite.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100f);
}
