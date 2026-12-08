using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CampCameraFrame : MonoBehaviour
{
    public Vector2 nativeSize = new Vector2(896, 576);
    public float pixelsPerUnit = 32;
    private Camera view;
    private int width, height;
    private void OnEnable() { view = GetComponent<Camera>(); Fit(); }
    private void Update() { if (width != Screen.width || height != Screen.height) Fit(); }
    private void Fit()
    {
        width = Screen.width; height = Screen.height;
        float target = nativeSize.x / nativeSize.y, window = (float)width / Mathf.Max(1, height);
        if (window >= target)
        {
            float w = target / window; view.rect = new Rect((1f - w) / 2f, 0, w, 1);
        }
        else
        {
            float h = window / target; view.rect = new Rect(0, (1f - h) / 2f, 1, h);
        }
        view.orthographic = true; view.orthographicSize = nativeSize.y / pixelsPerUnit / 2f - 0.02f;
    }
}
