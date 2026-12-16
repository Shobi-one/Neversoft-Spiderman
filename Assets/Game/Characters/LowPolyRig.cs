using System.Collections.Generic;
using UnityEngine;

namespace Nightline.Characters
{
    /// <summary>
    /// Procedural character body. The root transform belongs to gameplay; only the child joints move.
    /// The right forearm carries a child called "TetherHand" marking the gauntlet nozzle.
    /// </summary>
    public sealed class LowPolyRig : CharacterRig
    {
        const float OneShotSeconds = 0.35f;

        readonly Transform[] joints = new Transform[(int)Joint.Count];
        readonly List<GameObject> ropes = new List<GameObject>();
        readonly Pose current = new Pose(), from = new Pose(), target = new Pose();

        static int thugsBuilt;

        CharacterKind kind;
        AnimState state = AnimState.Idle;
        float speed, smoothedSpeed, stateTime, cycle, blendTime, blendDuration;
        float punchSide = -1f;
        int lastSetFrame = -10;
        bool posed;   // false until the first frame, so the initial state is applied without a blend

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Factory.Rig = Create;

        static CharacterRig Create(CharacterKind kind, Transform parent)
        {
            var root = new GameObject(kind == CharacterKind.Hero ? "Kestrel" : kind + "Rig");
            root.transform.SetParent(parent, false);
            var rig = root.AddComponent<LowPolyRig>();
            rig.Build(kind);
            return rig;
        }

        void Build(CharacterKind characterKind)
        {
            kind = characterKind;
            int variant = kind == CharacterKind.Thug ? thugsBuilt++ % CharacterModels.ThugVariants : 0;
            var model = CharacterModels.Get(kind, variant);
            var materials = CharacterMaterials.Shared;

            for (int i = 0; i < joints.Length; i++)
            {
                var joint = new GameObject(((Joint)i).ToString()).transform;
                joint.SetParent(Skeleton.Parent[i] < 0 ? transform : joints[Skeleton.Parent[i]], false);
                joint.localPosition = Skeleton.Offset[i];
                joints[i] = joint;
                if (model.Parts[i] != null) AddMesh(joint.gameObject, model.Parts[i], materials);
                if (model.Ropes[i] != null)
                {
                    var rope = new GameObject("Rope");
                    rope.transform.SetParent(joint, false);
                    AddMesh(rope, model.Ropes[i], materials);
                    rope.SetActive(false);
                    ropes.Add(rope);
                }
            }

            var hand = new GameObject("TetherHand").transform;
            hand.SetParent(joints[(int)Joint.ElbowR], false);
            hand.localPosition = new Vector3(0f, -0.3f, 0.074f);

            Advance(0f);
        }

        static void AddMesh(GameObject host, Mesh mesh, Material[] materials)
        {
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            host.AddComponent<MeshRenderer>().sharedMaterials = materials;
        }

        public override void SetState(AnimState next, float speed = 0f)
        {
            this.speed = Mathf.Clamp01(speed);
            int frame = Time.frameCount;
            bool calledContinuously = frame - lastSetFrame <= 1;
            lastSetFrame = frame;

            if (next == state)
            {
                // A new request for a finished one-shot replays it; calling every frame does not.
                bool oneShot = next == AnimState.Punch || next == AnimState.Kick || next == AnimState.Hit;
                if (!oneShot || calledContinuously || stateTime < OneShotSeconds) return;
            }

            state = next;
            stateTime = 0f;
            if (state == AnimState.Punch) punchSide = -punchSide;
            if (state == AnimState.Run) smoothedSpeed = this.speed;
            foreach (var rope in ropes) rope.SetActive(state == AnimState.Tied);

            from.CopyFrom(current);
            blendTime = 0f;
            blendDuration = posed ? BlendSeconds(state) : 0f;
            if (!posed) Advance(0f);
        }

        static float BlendSeconds(AnimState s)
        {
            switch (s)
            {
                case AnimState.Punch:
                case AnimState.Kick:
                case AnimState.Hit: return 0.05f;
                case AnimState.Down: return 0.08f;
                case AnimState.Tied: return 0.25f;
                default: return 0.16f;
            }
        }

        // LateUpdate so a state set during gameplay's Update shows the same frame.
        void LateUpdate()
        {
            posed = true;
            if (Time.deltaTime > 0f) Advance(Time.deltaTime);
        }

        void Advance(float dt)
        {
            stateTime += dt;
            blendTime += dt;
            smoothedSpeed = Mathf.MoveTowards(smoothedSpeed, speed, dt * 4f);

            if (state == AnimState.Run) cycle += dt * Mathf.Lerp(1.1f, 2.1f, smoothedSpeed) * 2f * Mathf.PI;
            else if (state == AnimState.Crawl) cycle += dt * smoothedSpeed * 1.5f * 2f * Mathf.PI;
            cycle %= 2f * Mathf.PI;

            Poses.Evaluate(target, new PoseInput
            {
                State = state,
                Kind = kind,
                Time = stateTime,
                Cycle = cycle,
                Speed = smoothedSpeed,
                Side = punchSide,
            });

            float w = blendDuration > 0f ? Mathf.SmoothStep(0f, 1f, blendTime / blendDuration) : 1f;
            current.Hips = Vector3.Lerp(from.Hips, target.Hips, w);
            for (int i = 0; i < joints.Length; i++)
            {
                current.Rotation[i] = w >= 1f ? target.Rotation[i] : Quaternion.Slerp(from.Rotation[i], target.Rotation[i], w);
                joints[i].localRotation = current.Rotation[i];
            }
            joints[0].localPosition = current.Hips;
        }
    }
}
