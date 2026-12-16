using System.Collections.Generic;
using UnityEngine;

namespace Nightline.Gameplay
{
    /// <summary>Blackout Crew guard: idle, patrol, chase, telegraphed attack, stagger, stun, down.</summary>
    public sealed class Thug : Actor, IDamageable
    {
        enum State { Idle, Patrol, Chase, Telegraph, Recover, Stagger, Stunned, Down }

        internal static readonly List<Thug> All = new List<Thug>();
        public bool IsAlive => state != State.Down;

        CharacterController cc;
        State state = State.Idle;
        float health = Tuning.ThugHealth;
        float stateUntil, lastSeen = -100f, fallSpeed;
        Vector3 home, patrolTarget, lastKnown, knockback;
        Transform marker;

        void Awake()
        {
            cc = AddController();
            BuildRig(CharacterKind.Thug);
            home = transform.position;
            marker = Primitives.Make(PrimitiveType.Sphere, transform, Vector3.up * 2.15f, Vector3.one * 0.2f, Color.red).transform;
            marker.gameObject.SetActive(false);
            stateUntil = Time.time + Random.Range(1f, 3f);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            if (Time.timeScale <= 0f || !cc.enabled) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (transform.position.y < Tuning.KillHeight)
            {
                GoDown();
                cc.enabled = false;
                return;
            }

            var player = PlayerController.Current;
            if (player != null && !player.IsAlive) player = null;
            bool sees = player != null && IsAlive && CanSee(player);
            if (sees)
            {
                lastSeen = Time.time;
                lastKnown = player.transform.position;
            }

            Vector3 walk = Vector3.zero;
            switch (state)
            {
                case State.Idle:
                    Rig.SetState(AnimState.Idle);
                    if (sees) Set(State.Chase);
                    else if (Time.time >= stateUntil) StartPatrol();
                    break;

                case State.Patrol:
                {
                    if (sees) { Set(State.Chase); break; }
                    Vector3 to = Flat(patrolTarget - transform.position);
                    if (to.magnitude < 0.3f || Time.time >= stateUntil || !SafeStep(to.normalized))
                    {
                        Set(State.Idle, Random.Range(1f, 3f));
                        break;
                    }
                    walk = to.normalized * Tuning.ThugPatrolSpeed;
                    Face(to, 360f);
                    Rig.SetState(AnimState.Run, Tuning.ThugPatrolSpeed / Tuning.ThugChaseSpeed);
                    break;
                }

                case State.Chase:
                {
                    if (player == null || Time.time - lastSeen > Tuning.ThugForgetTime) { Set(State.Idle, 1.5f); break; }
                    Vector3 to = Flat(lastKnown - transform.position);
                    Face(to, 540f);
                    if (sees && InStrikeRange(player, Tuning.ThugAttackRange))
                    {
                        Set(State.Telegraph, Tuning.ThugTelegraph);
                        break;
                    }
                    if (to.magnitude > Tuning.ThugAttackRange * 0.8f && SafeStep(to.normalized))
                    {
                        walk = to.normalized * Tuning.ThugChaseSpeed;
                        Rig.SetState(AnimState.Run, 1f);
                    }
                    else Rig.SetState(AnimState.Idle); // at an edge or directly below the player: wait
                    break;
                }

                case State.Telegraph:
                {
                    // Wind-up: the warning marker swells, and the thug stops turning near the end so it can be dodged.
                    Rig.SetState(AnimState.Idle);
                    float charge = 1f - Mathf.Clamp01((stateUntil - Time.time) / Tuning.ThugTelegraph);
                    marker.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.45f, charge);
                    if (player != null && charge < 0.6f) Face(player.transform.position - transform.position, 360f);
                    if (Time.time < stateUntil) break;
                    Set(State.Recover, Tuning.ThugRecover);
                    Rig.SetState(AnimState.Punch);
                    if (player != null && InStrikeRange(player, Tuning.ThugAttackRange + 0.3f)
                        && Vector3.Angle(transform.forward, Flat(player.transform.position - transform.position)) < 60f)
                        player.TakeDamage(Tuning.ThugDamage, transform.forward * 4f);
                    break;
                }

                case State.Recover:
                case State.Stagger:
                case State.Stunned:
                    if (state == State.Stunned)
                    {
                        Rig.SetState(AnimState.Hit);
                        marker.Rotate(0f, 360f * dt, 0f);
                    }
                    if (Time.time >= stateUntil) Set(Time.time - lastSeen <= Tuning.ThugForgetTime ? State.Chase : State.Idle, 1f);
                    break;
            }

            // Knockback never carries a thug off the roof.
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 20f * dt);
            if (knockback.sqrMagnitude > 0.01f && !SafeStep(knockback.normalized)) knockback = Vector3.zero;
            fallSpeed = cc.isGrounded ? -3f : fallSpeed - Tuning.Gravity * dt;
            cc.Move((walk + knockback + Vector3.up * fallSpeed) * dt);

            // A downed body stops colliding once it has settled, so it can be walked over.
            if (state == State.Down && cc.isGrounded && knockback.sqrMagnitude < 0.01f) cc.enabled = false;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        bool CanSee(PlayerController player)
        {
            Vector3 to = player.Chest - Chest;
            float d = to.magnitude;
            if (d > Tuning.ThugSightRange) return false;
            bool alerted = state != State.Idle && state != State.Patrol;
            if (!alerted && d > Tuning.ThugHearRange && Vector3.Angle(transform.forward, Flat(to)) > Tuning.ThugSightAngle) return false;
            return WorldQuery.LineOfSight(transform.position + Vector3.up * 1.6f, player.Chest);
        }

        bool InStrikeRange(PlayerController player, float range)
        {
            Vector3 to = player.transform.position - transform.position;
            return Mathf.Abs(to.y) < 1.4f && Flat(to).magnitude <= range;
        }

        /// <summary>True if there is ground a short way ahead, so walking never leaves the roof.</summary>
        bool SafeStep(Vector3 direction)
        {
            Vector3 probe = transform.position + direction * (Tuning.BodyRadius + 0.4f) + Vector3.up * 0.6f;
            return WorldQuery.Ray(probe, Vector3.down, 0.6f + Tuning.ThugMaxStepDown, out var hit) && hit.normal.y > 0.6f;
        }

        void StartPatrol()
        {
            Vector2 offset = Random.insideUnitCircle * Tuning.ThugPatrolRadius;
            patrolTarget = home + new Vector3(offset.x, 0f, offset.y);
            Set(State.Patrol, 5f);
        }

        void Set(State next, float duration = 0f)
        {
            state = next;
            stateUntil = Time.time + duration;
            bool warn = next == State.Telegraph || next == State.Stunned;
            marker.gameObject.SetActive(warn);
            if (!warn) return;
            Primitives.Tint(marker.GetComponent<Renderer>(), next == State.Stunned ? Color.yellow : Color.red);
            marker.localScale = next == State.Stunned ? new Vector3(0.45f, 0.1f, 0.2f) : Vector3.one * 0.15f;
        }

        public void Stun(float duration)
        {
            if (!IsAlive) return;
            Set(State.Stunned, duration);
            Rig.SetState(AnimState.Hit);
        }

        public void TakeDamage(float amount, Vector3 impulse)
        {
            if (!IsAlive) return;
            health -= amount;
            knockback = Flat(impulse);
            var player = PlayerController.Current;
            if (player != null)
            {
                lastSeen = Time.time;
                lastKnown = player.transform.position;
            }
            if (health <= 0f)
            {
                GoDown();
                return;
            }
            // A stunned thug stays stunned while being hit.
            if (state == State.Stunned) return;
            Set(State.Stagger, Tuning.ThugStagger + impulse.magnitude * 0.04f);
            Rig.SetState(AnimState.Idle);
            Rig.SetState(AnimState.Hit);
        }

        void GoDown()
        {
            if (!IsAlive) return;
            Set(State.Down);
            Rig.SetState(AnimState.Down);
        }
    }
}
