using UnityEngine;
using UnityEngine.EventSystems;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Smooth floating touch joystick for Android mobile play.
    /// Feeds normalized Vector2 direction directly into PitchInputController.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform background;
        public RectTransform handle;
        public float handleRange = 64f;
        public PitchInputController pitchInput;

        public Vector2 Value { get; private set; }
        private int _pointerId = int.MinValue; // multi-touch: only the owning finger drives/reset

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != int.MinValue) return;
            _pointerId = eventData.pointerId;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            if (background == null || handle == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, eventData.pressEventCamera, out Vector2 local);

            Vector2 clamped = Vector2.ClampMagnitude(local, handleRange);
            handle.anchoredPosition = clamped;
            Value = clamped / Mathf.Max(1f, handleRange);
            if (Value.magnitude < 0.14f) Value = Vector2.zero; // FC deadzone
            pitchInput?.SetMoveDirection(Value);
        }

        /// <summary>P0 super: recover from a missed pointer-up (focus loss etc.).</summary>
        public void ForceRelease()
        {
            _pointerId = int.MinValue;
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            pitchInput?.SetMoveDirection(Vector2.zero);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _pointerId = int.MinValue;
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            pitchInput?.SetMoveDirection(Vector2.zero);
        }
    }
}
