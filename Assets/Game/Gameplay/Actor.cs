using UnityEngine;

namespace Nightline.Gameplay
{
    /// <summary>Base for gameplay characters. The transform origin is at the feet.</summary>
    public abstract class Actor : MonoBehaviour
    {
        protected CharacterRig Rig;

        public Vector3 Chest => transform.position + Vector3.up * 1.2f;

        protected void BuildRig(CharacterKind kind)
        {
            Rig = Factory.Rig?.Invoke(kind, transform);
            if (Rig == null) Rig = FallbackRig.Create(kind, transform);
            Rig.transform.SetParent(transform, false);
            Rig.transform.localPosition = Vector3.zero;
            Rig.transform.localRotation = Quaternion.identity;
        }

        protected CharacterController AddController()
        {
            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = Tuning.BodyHeight;
            cc.radius = Tuning.BodyRadius;
            cc.center = Vector3.up * (Tuning.BodyHeight * 0.5f);
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;
            cc.stepOffset = 0.35f;
            return cc;
        }

        protected void Face(Vector3 direction, float degreesPerSecond)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), degreesPerSecond * Time.deltaTime);
        }
    }
}
