using UnityEngine;

namespace Nightline.Gameplay
{
    /// <summary>Capsule body used when no art factory is registered.</summary>
    sealed class FallbackRig : CharacterRig
    {
        Transform body;

        public static CharacterRig Create(CharacterKind kind, Transform parent)
        {
            var root = new GameObject("FallbackRig");
            root.transform.SetParent(parent, false);
            var rig = root.AddComponent<FallbackRig>();
            Color color = kind == CharacterKind.Hero ? new Color(0.1f, 0.7f, 0.8f)
                : kind == CharacterKind.Thug ? new Color(0.8f, 0.25f, 0.2f) : new Color(0.95f, 0.8f, 0.3f);
            rig.body = Primitives.Make(PrimitiveType.Capsule, root.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), color).transform;
            Primitives.Make(PrimitiveType.Cube, rig.body, new Vector3(0f, 0.5f, 0.45f), new Vector3(0.6f, 0.15f, 0.2f), Color.white);
            return rig;
        }

        public override void SetState(AnimState state, float speed = 0f)
        {
            float lean = state == AnimState.Down ? -90f : state == AnimState.Punch ? 15f : state == AnimState.Kick ? -20f
                : state == AnimState.Hit ? -12f : state == AnimState.Run ? 10f * speed : 0f;
            float height = state == AnimState.Down ? 0.35f : state == AnimState.Tied ? 0.65f : 0.9f;
            body.localRotation = Quaternion.Euler(lean, 0f, 0f);
            body.localPosition = new Vector3(0f, height, 0f);
        }
    }

    static class Primitives
    {
        /// <summary>A collider-free coloured primitive.</summary>
        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Tint(go.GetComponent<Renderer>(), color);
            return go;
        }

        public static void Tint(Renderer renderer, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }
    }
}
