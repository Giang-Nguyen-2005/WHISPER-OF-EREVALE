using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(SortingGroup))]
public class CampActorSort : MonoBehaviour
{
    private SortingGroup group;
    private void Awake() => group = GetComponent<SortingGroup>();
    private void LateUpdate() => group.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100f);
}
