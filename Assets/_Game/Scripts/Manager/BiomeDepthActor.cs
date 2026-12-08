using UnityEngine;
using UnityEngine.Rendering;

// Runtime grouping avoids changing any character or boss prefab assets.
[RequireComponent(typeof(SortingGroup))]
public class BiomeDepthActor : MonoBehaviour
{
    private SortingGroup group;
    private void Awake() { group = GetComponent<SortingGroup>(); group.sortingLayerName = "Enemy"; }
    private void LateUpdate() => group.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100);
    public static void Attach(GameObject actor)
    { if (actor != null && actor.GetComponent<BiomeDepthActor>() == null) actor.AddComponent<BiomeDepthActor>(); }
}
