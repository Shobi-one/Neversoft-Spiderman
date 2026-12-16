using UnityEngine;
using UnityEngine.UI;

namespace Nightline.UI
{
    /// <summary>In-game overlay. Holds no game state; UIRoot pushes values into it.</summary>
    sealed class Hud
    {
        readonly GameObject root;
        readonly RectTransform healthFill, tetherFill;
        readonly Image healthColor, flash, objectiveEdge;
        readonly Text rescues, objective, prompt;
        readonly GameObject rescuePanel, objectivePanel, promptPanel;
        float flashAlpha, objectiveGlow;

        public Hud(Transform canvas)
        {
            root = Kit.Stretch(Kit.Node("Hud", canvas)).gameObject;
            var t = root.transform;

            flash = Kit.Box("DamageFlash", t, Color.clear);
            Kit.Stretch(flash.rectTransform);

            var vitals = Kit.Box("Vitals", t, Kit.Ink).rectTransform;
            Kit.Place(vitals, 0f, 0f, 48f, 48f, 460f, 104f);
            healthFill = Bar(vitals, "VITALS", 56f, 22f, Kit.Foam, out healthColor);
            tetherFill = Bar(vitals, "TETHER", 24f, 12f, Kit.Tide, out _);

            var goal = Kit.Box("Objective", t, Kit.Ink).rectTransform;
            Kit.Place(goal, 0f, 1f, 48f, -48f, 660f, 112f);
            objectivePanel = goal.gameObject;
            objectiveEdge = Kit.Box("Edge", goal, Kit.Sodium);
            Kit.Place(objectiveEdge.rectTransform, 0f, 0.5f, 0f, 0f, 6f, 112f);
            var heading = Kit.Label("OBJECTIVE", goal, 18, Kit.Sodium, TextAnchor.MiddleLeft, FontStyle.Bold);
            Kit.Place(heading.rectTransform, 0f, 1f, 28f, -10f, 600f, 26f);
            objective = Kit.Label("", goal, 28, Kit.Foam);
            Kit.Place(objective.rectTransform, 0f, 0f, 28f, 8f, 608f, 68f);
            objective.resizeTextForBestFit = true;
            objective.resizeTextMinSize = 18;
            objective.resizeTextMaxSize = 28;
            objective.verticalOverflow = VerticalWrapMode.Truncate;

            var count = Kit.Box("Rescues", t, Kit.Ink).rectTransform;
            Kit.Place(count, 1f, 1f, -48f, -48f, 330f, 66f);
            rescuePanel = count.gameObject;
            rescues = Kit.Label("", count, 28, Kit.Foam, TextAnchor.MiddleCenter, FontStyle.Bold);
            Kit.Stretch(rescues.rectTransform);

            var ask = Kit.Box("Prompt", t, Kit.Ink).rectTransform;
            Kit.Place(ask, 0.5f, 0f, 0f, 220f, 560f, 62f);
            promptPanel = ask.gameObject;
            var underline = Kit.Box("Underline", ask, Kit.Sodium);
            Kit.Place(underline.rectTransform, 0.5f, 0f, 0f, 0f, 560f, 3f);
            prompt = Kit.Label("", ask, 28, Kit.Foam, TextAnchor.MiddleCenter);
            Kit.Stretch(prompt.rectTransform);
            prompt.resizeTextForBestFit = true;
            prompt.resizeTextMinSize = 16;
            prompt.resizeTextMaxSize = 28;

            // Reticle: a centre dot between two short side ticks.
            ReticleMark(t, 0f, 4f, 4f);
            ReticleMark(t, -12f, 8f, 2f);
            ReticleMark(t, 12f, 8f, 2f);

            Clear();
        }

        static void ReticleMark(Transform parent, float x, float w, float h)
        {
            var tick = Kit.Box("Reticle", parent, new Color(0.9f, 0.94f, 0.93f, 0.8f));
            Kit.Place(tick.rectTransform, 0.5f, 0.5f, x, 0f, w, h);
        }

        static RectTransform Bar(Transform parent, string name, float y, float height, Color color, out Image fill)
        {
            var label = Kit.Label(name, parent, 18, Kit.Mist, TextAnchor.MiddleLeft, FontStyle.Bold);
            Kit.Place(label.rectTransform, 0f, 0f, 20f, y + height * 0.5f - 13f, 90f, 26f);
            var track = Kit.Box(name + "Track", parent, new Color(1f, 1f, 1f, 0.10f)).rectTransform;
            Kit.Place(track, 0f, 0f, 116f, y, 324f, height);
            fill = Kit.Box("Fill", track, color);
            Kit.Stretch(fill.rectTransform);
            // Notches split the bar into cells.
            for (int i = 1; i < 10; i++)
            {
                var notch = Kit.Box("Notch", track, Kit.Ink).rectTransform;
                notch.anchorMin = new Vector2(i / 10f, 0f);
                notch.anchorMax = new Vector2(i / 10f, 1f);
                notch.sizeDelta = new Vector2(2f, 0f);
            }
            return fill.rectTransform;
        }

        public bool Visible { set => root.SetActive(value); }

        /// <summary>Back to the state shown before any event has arrived.</summary>
        public void Clear()
        {
            SetHealth(1f);
            SetTether(1f);
            SetObjective("");
            SetPrompt("");
            rescuePanel.SetActive(false);
            flashAlpha = objectiveGlow = 0f;
            flash.color = Color.clear;
        }

        public void SetHealth(float fraction)
        {
            healthFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            healthColor.color = fraction > 0.3f ? Kit.Foam : Kit.Flare;
        }

        public void SetTether(float fraction) => tetherFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);

        public void SetRescues(int rescued, int total)
        {
            rescuePanel.SetActive(total > 0);
            rescues.text = $"ENGINEERS FREED  {rescued}/{total}";
            rescues.color = total > 0 && rescued >= total ? Kit.Tide : Kit.Foam;
        }

        public void SetObjective(string text)
        {
            objectivePanel.SetActive(!string.IsNullOrEmpty(text));
            objective.text = text;
            objectiveGlow = 1f;
        }

        public void SetPrompt(string text)
        {
            promptPanel.SetActive(!string.IsNullOrEmpty(text));
            prompt.text = text;
        }

        public void Hurt() => flashAlpha = 0.42f;

        public void Tick(float deltaTime)
        {
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, deltaTime * 0.9f);
            flash.color = new Color(Kit.Flare.r, Kit.Flare.g, Kit.Flare.b, flashAlpha);
            objectiveGlow = Mathf.MoveTowards(objectiveGlow, 0f, deltaTime * 0.4f);
            objectiveEdge.rectTransform.sizeDelta = new Vector2(6f + 14f * objectiveGlow, 112f);
        }
    }
}
