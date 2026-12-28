using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The one focus look of the game, for any Selectable: a lance cursor beside a list line or a cyan frame around a tile.
/// Mouse and keyboard share it, so there is never a hovered and a selected item at the same time.
/// </summary>
public class MenuFocus : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ISubmitHandler, IMoveHandler
{
    private const float Slide = 4f, Speed = 24f;
    private TextMeshProUGUI label;
    private Color normal;
    private Image cursor, frame;
    private float labelX, shown;
    private bool focused, hovered;
    /// <summary>Tiles whose details stay on screen turn this off, or crossing them with the mouse would change the details.</summary>
    public bool followsMouse = true;
    public event Action Focused, Clicked, Submitted;
    /// <summary>Left (-1) or right (+1) on an item that has no neighbour there.</summary>
    public event Action<int> Nudged;

    public void Lance(TextMeshProUGUI text, Color color)
    {
        label = text; normal = color; labelX = text.rectTransform.anchoredPosition.x;
        cursor = MenuUi.Picture("Lance", transform, MenuUi.Left, -44f, 0f, MenuArt.Load().lance);
        Apply();
    }
    public void Frame(Image ring) { frame = ring; Apply(); }
    public void SetNormal(Color color) { normal = color; Apply(); }

    private void Update()
    {
        float target = focused || hovered ? 1f : 0f;
        if (Mathf.Approximately(shown, target)) return;
        shown = Mathf.MoveTowards(Mathf.Lerp(shown, target, 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime)), target, 0.02f);
        Apply();
    }
    private void Apply()
    {
        if (cursor != null)
        {
            cursor.color = new Color(1f, 1f, 1f, shown);
            cursor.rectTransform.anchoredPosition = new Vector2(-52f + 8f * shown, 0f);
            label.color = Color.Lerp(normal, normal == MenuUi.Gold ? MenuUi.Bright : MenuUi.Echo, shown);
            label.rectTransform.anchoredPosition = new Vector2(labelX + Mathf.Round(Slide * shown), label.rectTransform.anchoredPosition.y);
        }
        // A hovered tile that is not focused only gets a faint frame.
        if (frame != null) frame.color = new Color(1f, 1f, 1f, focused ? shown : shown * 0.45f);
    }

    public void OnSelect(BaseEventData data) { focused = true; MenuSound.Move(); Apply(); Focused?.Invoke(); }
    public void OnDeselect(BaseEventData data) { focused = false; Apply(); }
    public void OnPointerEnter(PointerEventData data)
    {
        if (followsMouse) EventSystem.current.SetSelectedGameObject(gameObject); else hovered = true;
    }
    public void OnPointerExit(PointerEventData data) => hovered = false;
    public void OnPointerClick(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) { Confirm(); Clicked?.Invoke(); } }
    public void OnSubmit(BaseEventData data) { Confirm(); Submitted?.Invoke(); }
    public void OnMove(AxisEventData data)
    {
        if (Nudged == null || data.moveDir != MoveDirection.Left && data.moveDir != MoveDirection.Right) return;
        MenuSound.Move(); Nudged(data.moveDir == MoveDirection.Left ? -1 : 1);
    }
    // Buttons confirm with a sound here; tiles decide themselves what a press means.
    private void Confirm() { if (TryGetComponent(out Button button) && button.IsInteractable()) MenuSound.Confirm(); }
    private void OnDisable() { focused = hovered = false; shown = 0f; Apply(); }
}
