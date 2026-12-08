using UnityEngine;
using UnityEngine.Rendering;

// Keep the smooth camera/aim transform intact; only quantize its render view.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public class BiomePixelCamera : MonoBehaviour
{
    private Camera view;
    private bool applied;
    private void OnEnable()
    {
        view = GetComponent<Camera>();
        RenderPipelineManager.beginCameraRendering += BeginRender;
        RenderPipelineManager.endCameraRendering += EndRender;
    }
    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginRender;
        RenderPipelineManager.endCameraRendering -= EndRender;
        RestoreView();
    }
    private void BeginRender(ScriptableRenderContext context, Camera camera)
    {
        if (camera != view || !view.orthographic || view.pixelHeight <= 0) return;
        float step = 2f * view.orthographicSize / view.pixelHeight;
        Vector3 position = view.transform.position, right = view.transform.right, up = view.transform.up;
        float x = Vector3.Dot(position, right), y = Vector3.Dot(position, up);
        Vector3 offset = right * (x - Mathf.Round(x / step) * step) + up * (y - Mathf.Round(y / step) * step);
        view.worldToCameraMatrix = view.worldToCameraMatrix * Matrix4x4.Translate(offset);
        applied = true;
    }
    private void EndRender(ScriptableRenderContext context, Camera camera) { if (camera == view) RestoreView(); }
    private void RestoreView()
    {
        if (applied && view != null) view.ResetWorldToCameraMatrix();
        applied = false;
    }
}
