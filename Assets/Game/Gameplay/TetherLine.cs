using UnityEngine;

namespace Nightline.Gameplay
{
    /// <summary>The visible tether strand.</summary>
    sealed class TetherLine : MonoBehaviour
    {
        LineRenderer line;
        Material material;
        float hideAt;

        public static TetherLine Create(Transform owner)
        {
            var go = new GameObject("TetherLine");
            go.transform.SetParent(owner, false);
            var t = go.AddComponent<TetherLine>();
            t.line = go.AddComponent<LineRenderer>();
            t.line.useWorldSpace = true;
            t.line.positionCount = 2;
            t.line.startWidth = t.line.endWidth = 0.05f;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                t.material = new Material(shader) { color = new Color(0.4f, 1f, 0.95f) };
                t.line.sharedMaterial = t.material;
            }
            t.line.enabled = false;
            return t;
        }

        /// <param name="duration">0 keeps the line until Hide is called.</param>
        public void Show(Vector3 from, Vector3 to, float duration = 0f)
        {
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.enabled = true;
            hideAt = duration > 0f ? Time.time + duration : float.MaxValue;
        }

        public void Hide() => line.enabled = false;

        void Update()
        {
            if (line.enabled && Time.time >= hideAt) Hide();
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
