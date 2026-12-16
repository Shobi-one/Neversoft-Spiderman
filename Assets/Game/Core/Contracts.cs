using System;
using UnityEngine;

namespace Nightline
{
    public enum CharacterKind { Hero, Thug, Captive }

    public enum AnimState { Idle, Run, Jump, Fall, Swing, Crawl, Punch, Kick, Hit, Down, Tied }

    /// <summary>Visual body of a character. Gameplay drives it; art implements it.</summary>
    public abstract class CharacterRig : MonoBehaviour
    {
        /// <param name="speed">Normalised 0..1 movement speed, used by Run and Crawl.</param>
        public abstract void SetState(AnimState state, float speed = 0f);
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount, Vector3 impulse);
    }

    /// <summary>Colliders under an object with this component cannot be crawled on or tethered to.</summary>
    public sealed class NoClimb : MonoBehaviour { }

    /// <summary>Factories registered by each area at startup (RuntimeInitializeLoadType.BeforeSceneLoad).</summary>
    public static class Factory
    {
        // Art registers this. The rig's origin is at the feet, facing +Z, about 1.8 units tall.
        public static Func<CharacterKind, Transform, CharacterRig> Rig;

        // Gameplay registers these. Positions are feet positions on the ground.
        public static Func<Vector3, Quaternion, GameObject> Player;
        public static Func<Vector3, Quaternion, GameObject> Thug;
        public static Func<Vector3, Quaternion, GameObject> Captive;
    }

    /// <summary>Gameplay and level raise these; UI listens.</summary>
    public static class GameEvents
    {
        public static event Action<float, float> HealthChanged;     // current, max
        public static event Action<float, float> TetherChanged;     // current, max
        public static event Action<int, int> RescueCountChanged;    // rescued, total
        public static event Action<string> ObjectiveChanged;
        public static event Action<string> PromptChanged;           // empty hides it
        public static event Action PlayerDied;
        public static event Action LevelCompleted;

        public static void Health(float current, float max) => HealthChanged?.Invoke(current, max);
        public static void Tether(float current, float max) => TetherChanged?.Invoke(current, max);
        public static void Rescues(int rescued, int total) => RescueCountChanged?.Invoke(rescued, total);
        public static void Objective(string text) => ObjectiveChanged?.Invoke(text);
        public static void Prompt(string text) => PromptChanged?.Invoke(text);
        public static void Died() => PlayerDied?.Invoke();
        public static void Completed() => LevelCompleted?.Invoke();
    }
}
