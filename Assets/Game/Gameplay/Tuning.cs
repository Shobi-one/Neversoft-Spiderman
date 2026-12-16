namespace Nightline.Gameplay
{
    /// <summary>All tunable gameplay numbers. Metres, seconds, degrees.</summary>
    public static class Tuning
    {
        public const float BodyHeight = 1.8f, BodyRadius = 0.35f, KillHeight = -20f, Gravity = 22f;

        // Player movement
        public const float RunSpeed = 6f, SprintSpeed = 9.5f, GroundAccel = 60f, AirAccel = 14f;
        public const float AirSpeed = 8f, MaxSpeed = 30f, JumpSpeed = 8.5f, CoyoteTime = 0.12f, JumpBuffer = 0.12f, TurnRate = 720f;

        // Swing
        public const float SwingRange = 30f, SwingMinRope = 4f, SwingMinAnchorHeight = 3f, SwingPump = 9f;
        public const float SwingBoost = 1.08f, SwingReleaseLift = 4f, SwingReelSpeed = 6f;

        // Zip
        public const float ZipRange = 35f, ZipSpeed = 28f;

        // Wall
        public const float CrawlSpeed = 3.5f, WallReach = 0.45f, WallJumpOut = 6f, WallJumpUp = 8f;
        public const float WallRegrabDelay = 0.35f, ClimbOverTime = 0.45f;

        // Tether meter
        public const float TetherMax = 100f, TetherRegen = 20f, TetherRegenDelay = 0.6f;
        public const float SwingCost = 8f, SwingDrain = 6f, ZipCost = 15f, ShotCost = 25f;

        // Player health and combat
        public const float PlayerHealth = 100f, HurtInvulnerability = 0.5f, HurtStagger = 0.25f;
        public const float MeleeReach = 1.9f, MeleeArc = 75f, MeleeAssist = 3f, ComboWindow = 0.35f;
        public static readonly float[] ComboDamage = { 12f, 12f, 28f };
        public static readonly float[] ComboDuration = { 0.32f, 0.32f, 0.55f };
        public static readonly float[] ComboKnockback = { 2f, 2f, 7f };
        public const float ShotRange = 18f, ShotArc = 25f, ShotDamage = 4f, ShotCooldown = 0.6f, ShotStun = 3.5f;

        // Thugs
        public const float ThugHealth = 60f, ThugPatrolSpeed = 1.6f, ThugChaseSpeed = 4.2f, ThugPatrolRadius = 4f;
        public const float ThugSightRange = 16f, ThugSightAngle = 70f, ThugHearRange = 4f, ThugForgetTime = 4f;
        public const float ThugAttackRange = 1.6f, ThugDamage = 12f, ThugTelegraph = 0.6f, ThugRecover = 0.9f;
        public const float ThugStagger = 0.35f, ThugMaxStepDown = 1f;

        // Captive
        public const float InteractRange = 2.2f, FreedReaction = 1.4f;

        // Camera
        public const float CameraDistance = 5f, CameraHeight = 1.5f, CameraShoulder = 0.5f, CameraRadius = 0.25f;
        public const float MouseSensitivity = 0.12f, StickLookSpeed = 170f, PitchMin = -55f, PitchMax = 75f;
    }
}
