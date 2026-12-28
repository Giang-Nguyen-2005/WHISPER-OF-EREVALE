using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class FrontEndMotion : MonoBehaviour
{
    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 origin;
    private void Awake() { rect = (RectTransform)transform; origin = rect.anchoredPosition; group = gameObject.AddComponent<CanvasGroup>(); }
    private void OnEnable() { StopAllCoroutines(); StartCoroutine(Animate(true, null)); }
    public void Close(Action finished) { StopAllCoroutines(); StartCoroutine(Animate(false, finished)); }
    private IEnumerator Animate(bool opening, Action finished)
    {
        group.blocksRaycasts = false;
        group.interactable = opening; // so buttons do not open in their disabled look; clicks are blocked above
        float time = 0f, duration = opening ? 0.18f : 0.12f;
        while (time < duration)
        {
            float t = Mathf.Clamp01(time / duration); t = 1f - (1f - t) * (1f - t);
            float visible = opening ? t : 1f - t;
            group.alpha = visible; rect.anchoredPosition = origin + Vector2.down * Mathf.Round((1f - visible) * 10f);
            time += Time.unscaledDeltaTime; yield return null;
        }
        group.alpha = opening ? 1f : 0f; rect.anchoredPosition = origin;
        group.blocksRaycasts = opening;
        group.interactable = opening;
        finished?.Invoke();
        if (!opening) gameObject.SetActive(false);
    }
    private void OnDisable() { StopAllCoroutines(); if (rect != null) rect.anchoredPosition = origin; }
}

public class FrontEndButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private RectTransform rect;
    private Button button;
    private Vector2 origin;
    private bool hover, pressed;
    private void Awake() { rect = (RectTransform)transform; origin = rect.anchoredPosition; button = GetComponent<Button>(); }
    /// <summary>Moves the button for good; setting only its position would be undone by the hover motion.</summary>
    public void MoveTo(Vector2 position) { ((RectTransform)transform).anchoredPosition = origin = position; }
    private void Update()
    {
        float offset = button.interactable ? pressed ? -2f * GothicUIKit.UnitsPerPixel : hover ? GothicUIKit.UnitsPerPixel : 0f : 0f;
        rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, origin + Vector2.up * offset, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
    }
    public void OnPointerEnter(PointerEventData _) => hover = true;
    public void OnPointerExit(PointerEventData _) { hover = pressed = false; }
    public void OnPointerDown(PointerEventData _) { if (_.button == PointerEventData.InputButton.Left) pressed = true; }
    public void OnPointerUp(PointerEventData _) => pressed = false;
    private void OnDisable() { hover = pressed = false; if (rect != null) rect.anchoredPosition = origin; }
}

public class FrontEndSpriteLoop : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 16f;
    private Image image;
    private RectTransform rect;
    private Vector2 origin;
    private float elapsed;
    private void Awake() { image = GetComponent<Image>(); rect = (RectTransform)transform; origin = rect.anchoredPosition; }
    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        elapsed += Time.unscaledDeltaTime;
        image.sprite = frames[Mathf.FloorToInt(elapsed * fps) % frames.Length];
        rect.anchoredPosition = origin + Vector2.up * Mathf.Round(Mathf.Sin(elapsed * 2f) * 4f);
    }
}
