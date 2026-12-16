using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nightline.UI
{
    /// <summary>Palette and uGUI construction helpers. Look: harbour signal lamps on deep water.</summary>
    static class Kit
    {
        public static readonly Color Ink = new Color(0.025f, 0.045f, 0.085f, 0.86f);
        public static readonly Color Foam = new Color(0.90f, 0.94f, 0.93f);
        public static readonly Color Mist = new Color(0.55f, 0.66f, 0.70f);
        public static readonly Color Sodium = new Color(1.00f, 0.68f, 0.22f);
        public static readonly Color Tide = new Color(0.23f, 0.82f, 0.74f);
        public static readonly Color Flare = new Color(0.95f, 0.27f, 0.24f);

        static Font font;
        static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Node(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Places a rect with its anchor and pivot at the same normalised point.</summary>
        public static RectTransform Place(RectTransform rect, float ax, float ay, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(ax, ay);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image Box(string name, Transform parent, Color color)
        {
            var image = Node(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(string text, Transform parent, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var label = Node("Label", parent).gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.fontStyle = style;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        public static Button MenuButton(string text, Transform parent, Action onClick)
        {
            var back = Box(text, parent, Color.clear);
            back.raycastTarget = true;
            var button = back.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None; // MenuHighlight draws the state
            button.targetGraphic = back;
            button.onClick.AddListener(() => onClick());

            var lamp = Box("Lamp", back.transform, Sodium);
            Place(lamp.rectTransform, 0f, 0.5f, 0f, 0f, 8f, 40f);
            var label = Label(text.ToUpperInvariant(), back.transform, 30, Foam, TextAnchor.MiddleLeft, FontStyle.Bold);
            Stretch(label.rectTransform).offsetMin = new Vector2(30f, 0f);

            var highlight = back.gameObject.AddComponent<MenuHighlight>();
            highlight.Back = back;
            highlight.Lamp = lamp;
            highlight.Label = label;
            highlight.Show(false);
            return button;
        }
    }

    /// <summary>One highlight shared by mouse hover, keyboard and gamepad selection.</summary>
    sealed class MenuHighlight : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        public Image Back, Lamp;
        public Text Label;

        public void Show(bool on)
        {
            Back.color = on ? new Color(1f, 0.68f, 0.22f, 0.16f) : Color.clear;
            Lamp.enabled = on;
            Label.color = on ? Kit.Sodium : Kit.Foam;
        }

        public void OnSelect(BaseEventData data) => Show(true);
        public void OnDeselect(BaseEventData data) => Show(false);

        public void OnPointerEnter(PointerEventData data)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        void OnDisable() => Show(false);
    }
}
