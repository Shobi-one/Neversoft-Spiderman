using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nightline.UI
{
    /// <summary>A full-screen menu: left-hand column with a title and a vertical list of buttons.</summary>
    sealed class MenuScreen
    {
        public readonly RectTransform Column;
        public readonly Text Subtitle;
        readonly GameObject root;
        readonly CanvasGroup group;
        readonly List<Button> buttons = new List<Button>();
        GameObject lastSelected;
        float unlockAt;

        public MenuScreen(Transform canvas, string title, string subtitle, float shade, float width = 660f)
        {
            var back = Kit.Box(title, canvas, new Color(Kit.Ink.r, Kit.Ink.g, Kit.Ink.b, shade));
            back.raycastTarget = true; // swallow clicks behind the menu
            Kit.Stretch(back.rectTransform);
            root = back.gameObject;
            group = root.AddComponent<CanvasGroup>();

            Column = Kit.Box("Column", back.transform, Kit.Ink).rectTransform;
            Column.anchorMin = Vector2.zero;
            Column.anchorMax = new Vector2(0f, 1f);
            Column.pivot = new Vector2(0f, 0.5f);
            Column.anchoredPosition = new Vector2(120f, 0f);
            Column.sizeDelta = new Vector2(width, 0f);

            var heading = Kit.Label(title, Column, 72, Kit.Foam, TextAnchor.LowerLeft, FontStyle.Bold);
            Kit.Place(heading.rectTransform, 0f, 1f, 60f, -110f, width - 80f, 96f);
            var rule = Kit.Box("Rule", Column, Kit.Sodium);
            Kit.Place(rule.rectTransform, 0f, 1f, 60f, -218f, 120f, 6f);
            Subtitle = Kit.Label(subtitle, Column, 28, Kit.Mist, TextAnchor.UpperLeft);
            Kit.Place(Subtitle.rectTransform, 0f, 1f, 60f, -244f, width - 100f, 80f);

            root.SetActive(false);
        }

        public MenuScreen Add(string text, Action onClick)
        {
            var button = Kit.MenuButton(text, Column, onClick);
            Kit.Place((RectTransform)button.transform, 0f, 0f, 60f, 0f, 480f, 70f);
            buttons.Add(button);

            // Stack upwards from the bottom of the column, and wrap navigation top to bottom.
            int n = buttons.Count;
            for (int i = 0; i < n; i++)
            {
                ((RectTransform)buttons[i].transform).anchoredPosition = new Vector2(60f, 90f + (n - 1 - i) * 82f);
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = buttons[(i + n - 1) % n],
                    selectOnDown = buttons[(i + 1) % n],
                };
            }
            return this;
        }

        /// <param name="inputDelay">Seconds before buttons respond, so mashed gameplay input is ignored.</param>
        public void Show(float inputDelay = 0f)
        {
            root.SetActive(true);
            unlockAt = Time.unscaledTime + inputDelay;
            group.interactable = inputDelay <= 0f;
            lastSelected = null;
            KeepSelection();
        }

        public void Hide() => root.SetActive(false);

        /// <summary>Call every frame while shown: a click on empty space must not strand a gamepad.</summary>
        public void KeepSelection()
        {
            if (!group.interactable && Time.unscaledTime >= unlockAt) group.interactable = true;

            var events = EventSystem.current;
            if (events == null || buttons.Count == 0) return;
            var current = events.currentSelectedGameObject;
            if (current != null && current.activeInHierarchy && current.transform.IsChildOf(root.transform))
                lastSelected = current;
            else
                events.SetSelectedGameObject(lastSelected != null ? lastSelected : buttons[0].gameObject);
        }
    }
}
