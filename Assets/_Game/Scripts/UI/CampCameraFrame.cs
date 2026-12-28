using UnityEngine;

/// <summary>Shows the whole camp while walking, and moves in on one spot while a menu is open over it.</summary>
[RequireComponent(typeof(Camera))]
public class CampCameraFrame : MonoBehaviour
{
    public Vector2 nativeSize = new Vector2(896, 576);
    public float pixelsPerUnit = 32;
    private Camera view;
    private int width, height;
    private Vector3 home;
    private float slack;
    private Transform avatar;
    private const float ShotSeconds = 0.45f;
    private Vector2 shotPoint, shotView;
    private float shotHalfHeight, walkHalfHeight, shotBlend;
    private bool inShot, snap;

    /// <summary>Moves in until the world point sits at this place of the window (0..1). Half height 5.625 is three screen pixels per art pixel at 1080p.</summary>
    public void Shot(Vector2 worldPoint, Vector2 viewportPoint, float halfHeight, bool immediately = false)
    {
        shotPoint = worldPoint; shotView = viewportPoint; shotHalfHeight = halfHeight; inShot = true; snap |= immediately;
    }
    public void Walk() => inShot = false;
    private void OnEnable() { view = GetComponent<Camera>(); home = transform.position; Fit(); }
    private void Update() { if (width != Screen.width || height != Screen.height) Fit(); }
    private void LateUpdate()
    {
        Vector3 walk = WalkPosition();
        shotBlend = snap ? 1f : Mathf.MoveTowards(shotBlend, inShot ? 1f : 0f, Time.unscaledDeltaTime / ShotSeconds); snap = false;
        if (shotBlend <= 0f) { transform.position = walk; view.orthographicSize = walkHalfHeight; return; }
        float t = Mathf.SmoothStep(0f, 1f, shotBlend), half = Mathf.Min(shotHalfHeight, walkHalfHeight), halfWidth = half * view.aspect;
        Vector2 size = nativeSize / pixelsPerUnit, centre = shotPoint - new Vector2((shotView.x - 0.5f) * 2f * halfWidth, (shotView.y - 0.5f) * 2f * half);
        // Never show anything beyond the edge of the camp.
        centre.x = halfWidth * 2f >= size.x ? home.x : Mathf.Clamp(centre.x, home.x - size.x / 2f + halfWidth, home.x + size.x / 2f - halfWidth);
        centre.y = Mathf.Clamp(centre.y, home.y - size.y / 2f + half, home.y + size.y / 2f - half);
        transform.position = Vector3.Lerp(walk, new Vector3(centre.x, centre.y, home.z), t);
        view.orthographicSize = Mathf.Lerp(walkHalfHeight, half, t);
    }
    private Vector3 WalkPosition()
    {
        if (slack <= 0f) return home;
        if (avatar == null) { var hub = FindFirstObjectByType<CampHub>(); if (hub == null || hub.avatar == null) return home; avatar = hub.avatar.transform; }
        float y = Mathf.Clamp(avatar.position.y - home.y, -slack, slack);
        return home + Vector3.up * (Mathf.Round(y * pixelsPerUnit) / pixelsPerUnit);
    }
    private void Fit()
    {
        width = Screen.width; height = Screen.height;
        float target = nativeSize.x / nativeSize.y, window = (float)width / Mathf.Max(1, height);
        if (window >= target)
        {
            // Fill the window: show the full width and follow the player up and down over the part that no longer fits.
            view.rect = new Rect(0, 0, 1, 1); view.orthographic = true;
            view.orthographicSize = walkHalfHeight = nativeSize.x / pixelsPerUnit / 2f / window - 0.02f;
            slack = Mathf.Max(0f, nativeSize.y / pixelsPerUnit / 2f - view.orthographicSize - 0.02f);
            return;
        }
        else
        {
            slack = 0f; transform.position = home;
            float h = window / target; view.rect = new Rect(0, (1f - h) / 2f, 1, h);
        }
        view.orthographic = true; view.orthographicSize = walkHalfHeight = nativeSize.y / pixelsPerUnit / 2f - 0.02f;
    }
}
