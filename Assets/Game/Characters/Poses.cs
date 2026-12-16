using UnityEngine;

namespace Nightline.Characters
{
    internal sealed class Pose
    {
        public readonly Quaternion[] Rotation = new Quaternion[(int)Joint.Count];
        public Vector3 Hips;

        public void Reset()
        {
            for (int i = 0; i < Rotation.Length; i++) Rotation[i] = Quaternion.identity;
            Hips = Skeleton.Offset[0];
        }

        public void CopyFrom(Pose other)
        {
            System.Array.Copy(other.Rotation, Rotation, Rotation.Length);
            Hips = other.Hips;
        }

        public void Set(Joint joint, float x, float y = 0f, float z = 0f) => Rotation[(int)joint] = Quaternion.Euler(x, y, z);
    }

    internal struct PoseInput
    {
        public AnimState State;
        public CharacterKind Kind;
        public float Time;     // seconds since the state began
        public float Cycle;    // locomotion phase in radians
        public float Speed;    // 0..1
        public float Side;     // punching arm: +1 right, -1 left
    }

    /// <summary>
    /// Code-driven animation. Angles are in degrees. Sides are -1 (left) and +1 (right).
    /// "forward" swings a limb towards +Z, "outward" lifts it away from the body.
    /// </summary>
    internal static class Poses
    {
        const float Left = -1f, Right = 1f;

        static void Arm(Pose p, float side, float forward, float outward, float elbow)
        {
            var shoulder = side < 0f ? Joint.ShoulderL : Joint.ShoulderR;
            p.Set(shoulder, -forward, 0f, side * outward);
            p.Set(shoulder + 1, -elbow);
        }

        static void Leg(Pose p, float side, float forward, float outward, float knee, float foot = float.NaN)
        {
            var hip = side < 0f ? Joint.HipL : Joint.HipR;
            p.Set(hip, -forward, 0f, side * outward);
            p.Set(hip + 1, knee);
            // By default the sole stays level with the hips.
            p.Set(hip + 2, float.IsNaN(foot) ? forward - knee : foot, 0f, -side * outward);
        }

        static void Scarf(Pose p, float lift, float flutter, float time)
        {
            p.Set(Joint.Scarf1, lift * 0.85f + Mathf.Sin(time * 11f) * flutter, Mathf.Sin(time * 7f) * flutter * 0.5f);
            p.Set(Joint.Scarf2, lift * 0.15f + Mathf.Sin(time * 11f - 1.6f) * flutter * 1.6f);
        }

        // Attack timeline: ready -> wind up (0.09 s) -> strike (0.16 s), held briefly -> recover (0.35 s).
        static float Attack(float t, float ready, float windUp, float strike, float recover)
        {
            if (t < 0.09f) return Mathf.Lerp(ready, windUp, Mathf.SmoothStep(0f, 1f, t / 0.09f));
            if (t < 0.16f) return Mathf.Lerp(windUp, strike, (t - 0.09f) / 0.07f);
            if (t < 0.22f) return strike;
            return Mathf.Lerp(strike, recover, Mathf.SmoothStep(0f, 1f, (t - 0.22f) / 0.13f));
        }

        public static void Evaluate(Pose p, in PoseInput input)
        {
            p.Reset();
            float t = input.Time, speed = input.Speed;
            bool thug = input.Kind == CharacterKind.Thug;

            switch (input.State)
            {
                case AnimState.Idle: Idle(p, t, thug); break;
                case AnimState.Run: Run(p, t, input.Cycle, speed, thug); break;
                case AnimState.Jump: Jump(p, t); break;
                case AnimState.Fall: Fall(p, t); break;
                case AnimState.Swing: Swing(p, t); break;
                case AnimState.Crawl: Crawl(p, t, input.Cycle, speed); break;
                case AnimState.Punch: Punch(p, t, input.Side); break;
                case AnimState.Kick: Kick(p, t); break;
                case AnimState.Hit: Hit(p, t); break;
                case AnimState.Down: Down(p, t); break;
                case AnimState.Tied: Tied(p, t); break;
            }
        }

        static void Idle(Pose p, float t, bool thug)
        {
            float breath = Mathf.Sin(t * 2.1f);
            float spread = thug ? 14f : 7f;
            p.Set(Joint.Spine, thug ? 7f : 2f);
            p.Set(Joint.Chest, breath * 1.5f, Mathf.Sin(t * 0.7f) * 3f);
            p.Set(Joint.Head, thug ? -4f : 0f, Mathf.Sin(t * 0.53f) * 14f);
            foreach (float s in new[] { Left, Right })
            {
                Arm(p, s, thug ? 8f : 3f, spread + breath * 1.5f, thug ? 28f : 14f);
                Leg(p, s, thug ? 8f : 2f, thug ? 8f : 4f, thug ? 16f : 5f);
            }
            Scarf(p, 6f, 2f, t * 0.35f);
            Ground(p);
        }

        static void Run(Pose p, float t, float cycle, float speed, bool thug)
        {
            float sin = Mathf.Sin(cycle), stride = Mathf.Lerp(0.35f, 1f, speed) * Mathf.Clamp01(speed * 8f);
            p.Set(Joint.Spine, 3f + 12f * speed);
            p.Set(Joint.Chest, 2f + 5f * speed, sin * 9f * stride);
            p.Set(Joint.Head, -8f * speed, -sin * 7f * stride);
            foreach (float s in new[] { Left, Right })
            {
                float phase = cycle + (s < 0f ? 0f : Mathf.PI);
                float swing = Mathf.Sin(phase);
                float lift = Mathf.Max(0f, Mathf.Cos(phase));   // knee folds while the leg travels forward
                Leg(p, s, (swing * 46f + 8f) * stride, 2f, 8f + (lift * 90f + 8f) * stride);
                Arm(p, s, -swing * 52f * stride, thug ? 13f : 8f, 20f + 65f * stride);
            }
            Scarf(p, Mathf.Lerp(8f, 78f, speed), 4f + 8f * speed, t);
            Ground(p);
            p.Hips.y += Mathf.Abs(Mathf.Cos(cycle)) * 0.055f * stride;
        }

        static void Jump(Pose p, float t)
        {
            p.Set(Joint.Spine, 8f);
            p.Set(Joint.Chest, -4f, -8f);
            p.Set(Joint.Head, -8f);
            Arm(p, Left, 130f, 18f, 35f);
            Arm(p, Right, 35f, 28f, 70f);
            Leg(p, Left, 72f, 4f, 105f, 20f);
            Leg(p, Right, -12f, 4f, 38f, 30f);
            Scarf(p, 25f, 7f, t);
        }

        static void Fall(Pose p, float t)
        {
            float flail = Mathf.Sin(t * 8f);
            p.Set(Joint.Spine, 6f);
            p.Set(Joint.Head, 12f);
            Arm(p, Left, 25f + flail * 9f, 82f + flail * 12f, 28f);
            Arm(p, Right, 25f - flail * 9f, 82f - flail * 12f, 28f);
            Leg(p, Left, 32f + flail * 6f, 9f, 55f, 15f);
            Leg(p, Right, 4f - flail * 6f, 9f, 35f, 20f);
            Scarf(p, 152f, 10f, t);
        }

        static void Swing(Pose p, float t)
        {
            float sway = Mathf.Sin(t * 3.2f);
            p.Set(Joint.Hips, 10f + sway * 5f);
            p.Set(Joint.Spine, -6f);
            p.Set(Joint.Chest, -6f, -12f);
            p.Set(Joint.Head, -6f, 8f);
            Arm(p, Right, 168f, 6f, 8f);                    // tether arm
            Arm(p, Left, -28f + sway * 6f, 48f, 35f);
            Leg(p, Left, 42f + sway * 8f, 4f, 68f, 25f);
            Leg(p, Right, -4f + sway * 8f, 4f, 38f, 35f);
            Scarf(p, 70f, 9f, t);
        }

        // Upright climb: the root stays vertical and faces the wall (+Z).
        static void Crawl(Pose p, float t, float cycle, float speed)
        {
            float reach = Mathf.Sin(cycle);
            p.Set(Joint.Hips, 6f, reach * 7f);
            p.Set(Joint.Spine, 3f);
            p.Set(Joint.Chest, -4f, -reach * 10f, reach * 4f);
            p.Set(Joint.Head, -24f, reach * 8f);
            foreach (float s in new[] { Left, Right })
            {
                float r = reach * s;
                Arm(p, s, 124f + r * 30f, 26f, 48f - r * 30f);
                Leg(p, s, 62f - r * 26f, 30f, 104f - r * 30f, 30f);
            }
            p.Hips = new Vector3(0f, 0.84f + Mathf.Abs(Mathf.Cos(cycle)) * 0.03f * speed, 0.06f);
            Scarf(p, 4f, 1.5f + 3f * speed, t);
        }

        static void Punch(Pose p, float t, float side)
        {
            p.Set(Joint.Hips, 0f, -side * Attack(t, 0f, -8f, 14f, 6f));
            p.Set(Joint.Spine, Attack(t, 6f, 2f, 16f, 9f));
            p.Set(Joint.Chest, 3f, -side * Attack(t, 8f, -24f, 30f, 12f));
            p.Set(Joint.Head, 0f, side * Attack(t, 0f, 14f, -26f, -10f));
            Arm(p, side, Attack(t, 40f, 8f, 94f, 58f), Attack(t, 14f, 24f, -4f, 10f), Attack(t, 105f, 132f, 2f, 82f));
            Arm(p, -side, Attack(t, 40f, 62f, 28f, 42f), 14f, Attack(t, 105f, 92f, 128f, 112f));
            Leg(p, side, -14f, 8f, 18f);
            Leg(p, -side, Attack(t, 18f, 12f, 34f, 24f), 8f, Attack(t, 22f, 18f, 40f, 28f));
            Scarf(p, Attack(t, 8f, 0f, 42f, 14f), 5f, t);
            Ground(p);
        }

        static void Kick(Pose p, float t)
        {
            p.Set(Joint.Hips, 0f, -Attack(t, 0f, -6f, 22f, 6f));
            p.Set(Joint.Spine, Attack(t, 4f, 8f, -16f, -2f));
            p.Set(Joint.Chest, Attack(t, 2f, 4f, -10f, 0f), Attack(t, 0f, -8f, 18f, 5f));
            p.Set(Joint.Head, Attack(t, 0f, 0f, 16f, 4f));
            Arm(p, Left, Attack(t, 38f, 50f, 65f, 40f), Attack(t, 16f, 20f, 38f, 18f), Attack(t, 100f, 105f, 62f, 95f));
            Arm(p, Right, Attack(t, 38f, 40f, -32f, 25f), Attack(t, 16f, 24f, 34f, 18f), Attack(t, 100f, 100f, 30f, 90f));
            Leg(p, Left, Attack(t, 4f, -4f, -10f, 0f), 6f, Attack(t, 12f, 22f, 14f, 14f));
            Leg(p, Right, Attack(t, 0f, 68f, 96f, 36f), 4f, Attack(t, 8f, 115f, 4f, 62f));
            Scarf(p, Attack(t, 8f, 4f, 36f, 14f), 5f, t);
            Ground(p);
        }

        static void Hit(Pose p, float t)
        {
            float k = t < 0.07f ? t / 0.07f : Mathf.Lerp(1f, 0.25f, Mathf.SmoothStep(0f, 1f, (t - 0.07f) / 0.28f));
            p.Set(Joint.Spine, -16f * k);
            p.Set(Joint.Chest, -18f * k, 16f * k);
            p.Set(Joint.Head, -28f * k, -14f * k);
            Arm(p, Left, 6f + 38f * k, 10f + 46f * k, 20f + 40f * k);
            Arm(p, Right, 6f - 30f * k, 10f + 30f * k, 20f + 50f * k);
            Leg(p, Left, 4f + 18f * k, 6f, 8f + 26f * k);
            Leg(p, Right, -16f * k, 6f, 8f + 16f * k);
            Scarf(p, 6f, 2f + 8f * k, t);
            Ground(p);
        }

        // Knocked onto the back; the head ends up towards -Z.
        static void Down(Pose p, float t)
        {
            float k = Mathf.Clamp01(t / 0.45f);
            float fall = k * k;
            float bounce = k < 1f ? 0f : Mathf.Max(0f, Mathf.Sin((t - 0.45f) * 16f)) * Mathf.Max(0f, 1f - (t - 0.45f) * 4f);
            p.Set(Joint.Hips, -90f * fall + bounce * 4f);
            p.Set(Joint.Spine, 14f * Mathf.Sin(k * Mathf.PI));
            p.Set(Joint.Head, Mathf.Lerp(-25f, 4f, fall), 28f * fall);
            Arm(p, Left, Mathf.Lerp(50f, 4f, fall), 68f * k, 24f);
            Arm(p, Right, Mathf.Lerp(70f, 10f, fall), 38f * k, 46f);
            Leg(p, Left, Mathf.Lerp(20f, 3f, fall), 10f, Mathf.Lerp(40f, 6f, fall), 25f);
            Leg(p, Right, 30f * k, 8f, 58f * k, 30f);
            p.Hips = new Vector3(0f, Mathf.Lerp(Skeleton.Offset[0].y, 0.18f, fall) + bounce * 0.04f, -0.15f * fall);
            Scarf(p, 4f, 0f, 0f);
        }

        // Sitting on the floor, knees up, wrists bound behind the back.
        static void Tied(Pose p, float t)
        {
            float struggle = Mathf.Max(0f, Mathf.Sin(t * 1.3f)) * Mathf.Sin(t * 13f);
            p.Set(Joint.Spine, 4f, struggle * 4f);
            p.Set(Joint.Chest, 8f + Mathf.Sin(t * 2.4f) * 1.5f, struggle * 6f);
            p.Set(Joint.Head, 10f + Mathf.Sin(t * 0.8f) * 8f, Mathf.Sin(t * 0.47f) * 30f);
            Arm(p, Left, -36f + struggle * 3f, -16f, 34f);
            Arm(p, Right, -36f - struggle * 3f, -16f, 34f);
            Leg(p, Left, 122f, -3f, 80f);
            Leg(p, Right, 122f, -3f, 80f);
            p.Hips = new Vector3(0f, 0.15f, -0.2f);
        }

        /// <summary>Moves the hips vertically so the lowest sole rests on the ground.</summary>
        static void Ground(Pose p)
        {
            float lowest = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                int ankle = (int)(i < 2 ? Joint.AnkleL : Joint.AnkleR);
                var point = new Vector3(0f, -Skeleton.SoleDepth, (i & 1) == 0 ? Skeleton.Heel : Skeleton.Toe);
                for (int j = ankle; j > 0; j = Skeleton.Parent[j])
                    point = Skeleton.Offset[j] + p.Rotation[j] * point;
                point = p.Rotation[0] * point;
                lowest = Mathf.Min(lowest, point.y);
            }
            p.Hips.y = -lowest;
        }
    }
}
