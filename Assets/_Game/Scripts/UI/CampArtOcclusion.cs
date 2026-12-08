using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class CampArtOcclusion : MonoBehaviour
{
    public Transform player, footAnchor;
    public float widthPixels, heightPixels;
    private SpriteRenderer sprite;
    private void Awake() => sprite = GetComponent<SpriteRenderer>();
    private void LateUpdate()
    {
        if (player == null || footAnchor == null) return;
        Vector2 delta = player.position - footAnchor.position;
        bool behind = delta.y > 0 && Mathf.Abs(delta.x) < widthPixels * 0.44f / 32f && delta.y < heightPixels * 0.85f / 32f;
        var color = sprite.color;
        color.a = Mathf.MoveTowards(color.a, behind ? 0.52f : 1f, Time.unscaledDeltaTime * 4f);
        sprite.color = color;
    }
}
