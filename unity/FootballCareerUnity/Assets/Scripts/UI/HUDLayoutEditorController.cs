using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Attach to each customizable button in the "Customize Controls" edit overlay.
    /// Allows players to drag buttons anywhere on screen and adjust scale & opacity.
    /// </summary>
    public class DraggableControlHandle : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public ControlButtonId ButtonId;
        public RectTransform TargetRect;
        public CanvasGroup TargetCanvasGroup;

        private HUDLayoutEditorController _editor;

        public void Bind(HUDLayoutEditorController editor) => _editor = editor;

        public void OnPointerDown(PointerEventData eventData)
        {
            _editor?.SelectButton(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (TargetRect == null) return;

            float normX = Mathf.Clamp(eventData.position.x / Screen.width, 0.05f, 0.95f);
            float normY = Mathf.Clamp(eventData.position.y / Screen.height, 0.05f, 0.95f);

            TargetRect.anchorMin = new Vector2(normX, normY);
            TargetRect.anchorMax = new Vector2(normX, normY);
            TargetRect.anchoredPosition = Vector2.zero;

            _editor?.RecordButtonTransform(ButtonId, normX, normY, TargetRect.localScale.x,
                TargetCanvasGroup != null ? TargetCanvasGroup.alpha : 0.88f);
        }
    }

    /// <summary>
    /// Screen controller for customizing button size (0.6x-1.6x), position, opacity,
    /// left/right-handed preset, and resetting to default FC Mobile layout.
    /// Persists automatically offline into CareerSave.
    /// </summary>
    public class HUDLayoutEditorController : MonoBehaviour
    {
        [SerializeField] private FCMobileControlsController controlsController;
        [SerializeField] private Slider sizeSlider;
        [SerializeField] private Slider opacitySlider;
        [SerializeField] private Toggle leftHandedToggle;

        private DraggableControlHandle _selected;

        private void OnEnable()
        {
            if (sizeSlider != null)
            {
                sizeSlider.minValue = ControlLayoutConfig.MinScale;
                sizeSlider.maxValue = ControlLayoutConfig.MaxScale;
                sizeSlider.onValueChanged.AddListener(OnSizeSliderChanged);
            }
            if (opacitySlider != null)
            {
                opacitySlider.minValue = ControlLayoutConfig.MinOpacity;
                opacitySlider.maxValue = ControlLayoutConfig.MaxOpacity;
                opacitySlider.onValueChanged.AddListener(OnOpacitySliderChanged);
            }
        }

        private void OnDisable()
        {
            if (sizeSlider != null)
                sizeSlider.onValueChanged.RemoveListener(OnSizeSliderChanged);
            if (opacitySlider != null)
                opacitySlider.onValueChanged.RemoveListener(OnOpacitySliderChanged);
        }

        public void SelectButton(DraggableControlHandle handle)
        {
            _selected = handle;
            if (sizeSlider != null && handle.TargetRect != null)
                sizeSlider.SetValueWithoutNotify(handle.TargetRect.localScale.x);
            if (opacitySlider != null && handle.TargetCanvasGroup != null)
                opacitySlider.SetValueWithoutNotify(handle.TargetCanvasGroup.alpha);
        }

        public void RecordButtonTransform(ControlButtonId id, float anchorX, float anchorY, float scale, float opacity)
        {
            var gm = GameManager.Instance;
            if (gm?.ActiveSave == null) return;
            gm.Engine.UpdateControlButtonLayout(gm.ActiveSave, id, anchorX, anchorY, scale, opacity);
        }

        public void OnSizeSliderChanged(float scale)
        {
            if (_selected?.TargetRect == null) return;
            _selected.TargetRect.localScale = Vector3.one * scale;
            RecordButtonTransform(_selected.ButtonId, _selected.TargetRect.anchorMin.x, _selected.TargetRect.anchorMin.y,
                scale, _selected.TargetCanvasGroup != null ? _selected.TargetCanvasGroup.alpha : 0.88f);
        }

        public void OnOpacitySliderChanged(float opacity)
        {
            if (_selected?.TargetCanvasGroup == null) return;
            _selected.TargetCanvasGroup.alpha = opacity;
            RecordButtonTransform(_selected.ButtonId, _selected.TargetRect.anchorMin.x, _selected.TargetRect.anchorMin.y,
                _selected.TargetRect.localScale.x, opacity);
        }

        public void OnSaveAndClose()
        {
            GameManager.Instance?.SaveGame(1);
            controlsController?.ApplySavedLayout();
            gameObject.SetActive(false);
        }

        public void OnResetDefault()
        {
            var gm = GameManager.Instance;
            if (gm?.ActiveSave == null) return;
            bool leftHanded = leftHandedToggle != null && leftHandedToggle.isOn;
            gm.Engine.ResetControlLayout(gm.ActiveSave, leftHanded);
            controlsController?.ApplySavedLayout();
        }
    }
}
