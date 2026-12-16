using UnityEngine;

namespace Nightline.Characters
{
    internal enum Joint
    {
        Hips, Spine, Chest, Head,
        ShoulderL, ElbowL, ShoulderR, ElbowR,
        HipL, KneeL, AnkleL, HipR, KneeR, AnkleR,
        Scarf1, Scarf2, Count
    }

    /// <summary>Joint hierarchy shared by all characters. About 1.8 units tall, origin at the feet, facing +Z.</summary>
    internal static class Skeleton
    {
        public static readonly int[] Parent =
        {
            -1, (int)Joint.Hips, (int)Joint.Spine, (int)Joint.Chest,
            (int)Joint.Chest, (int)Joint.ShoulderL, (int)Joint.Chest, (int)Joint.ShoulderR,
            (int)Joint.Hips, (int)Joint.HipL, (int)Joint.KneeL, (int)Joint.Hips, (int)Joint.HipR, (int)Joint.KneeR,
            (int)Joint.Chest, (int)Joint.Scarf1,
        };

        // Rest position relative to the parent joint (the hips: relative to the root).
        public static readonly Vector3[] Offset =
        {
            new Vector3(0f, 0.96f, 0f), new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.18f, 0f), new Vector3(0f, 0.32f, 0f),
            new Vector3(-0.245f, 0.22f, 0f), new Vector3(0f, -0.29f, 0f), new Vector3(0.245f, 0.22f, 0f), new Vector3(0f, -0.29f, 0f),
            new Vector3(-0.1f, -0.02f, 0f), new Vector3(0f, -0.43f, 0f), new Vector3(0f, -0.42f, 0f),
            new Vector3(0.1f, -0.02f, 0f), new Vector3(0f, -0.43f, 0f), new Vector3(0f, -0.42f, 0f),
            new Vector3(0.06f, 0.27f, -0.16f), new Vector3(0f, -0.24f, 0f),
        };

        public const float SoleDepth = 0.09f;   // ankle joint to sole
        public const float Toe = 0.17f, Heel = -0.07f;
    }
}
