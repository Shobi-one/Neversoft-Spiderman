using UnityEngine;

namespace Nightline.Gameplay
{
    /// <summary>Player state, health, tether meter and ground/air movement. Traversal and combat are in sibling files.</summary>
    public sealed partial class PlayerController : Actor, IDamageable
    {
        enum Mode { Normal, Swing, Zip, Wall, ClimbOver, Dead }

        public static PlayerController Current { get; private set; }
        public bool IsAlive => mode != Mode.Dead;

        CharacterController cc;
        CameraRig cam;
        TetherLine line;
        Mode mode = Mode.Normal;
        Vector3 velocity;
        float health = Tuning.PlayerHealth, tether = Tuning.TetherMax;
        float lastTetherUse = -10f, lastGrounded = -10f, jumpQueued = -10f;
        float invulnerableUntil, staggerUntil, noticeUntil;
        float sentTether = -1f;
        bool announced;
        readonly object notice = new object();

        void Awake()
        {
            Current = this;
            cc = AddController();
            BuildRig(CharacterKind.Hero);
            line = TetherLine.Create(transform);
        }

        void Start() => cam = CameraRig.Attach(this);

        void OnDestroy()
        {
            Prompts.Hide(notice);
            if (Current == this) Current = null;
        }

        void Update()
        {
            if (!announced)
            {
                // Sent on the first Update so listeners created after us still receive it.
                announced = true;
                GameEvents.Health(health, Tuning.PlayerHealth);
                SendTether(true);
            }
            if (Time.timeScale <= 0f) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (Time.time >= noticeUntil) Prompts.Hide(notice);

            if (mode == Mode.Dead)
            {
                TickDead(dt);
                return;
            }
            if (transform.position.y < Tuning.KillHeight)
            {
                Die();
                return;
            }

            if (Time.time >= staggerUntil) HandleActions();

            switch (mode)
            {
                case Mode.Normal: TickNormal(dt); break;
                case Mode.Swing: TickSwing(dt); break;
                case Mode.Zip: TickZip(dt); break;
                case Mode.Wall: TickWall(dt); break;
                case Mode.ClimbOver: TickClimbOver(dt); break;
            }

            TickCombat();
            RegenTether(dt);
            Animate();
        }

        void HandleActions()
        {
            if (mode == Mode.ClimbOver) return;
            if (GameInput.ZipPressed) TryZip();
            else if (GameInput.SwingPressed && mode != Mode.Zip) TrySwing();
            if (mode == Mode.Normal)
            {
                if (GameInput.MeleePressed) Melee();
                if (GameInput.ShotPressed) Shoot();
            }
        }

        Vector3 WishDirection()
        {
            Vector2 input = GameInput.Move;
            float yaw = cam != null ? cam.Yaw : transform.eulerAngles.y;
            return Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);
        }

        void TickNormal(float dt)
        {
            bool grounded = cc.isGrounded;
            if (grounded) lastGrounded = Time.time;
            bool stunned = Time.time < staggerUntil;
            Vector3 wish = stunned || Attacking ? Vector3.zero : WishDirection();
            if (GameInput.JumpPressed && !stunned) jumpQueued = Time.time;

            var flat = new Vector3(velocity.x, 0f, velocity.z);
            if (grounded && velocity.y <= 0f)
            {
                float speed = GameInput.Sprint ? Tuning.SprintSpeed : Tuning.RunSpeed;
                flat = Vector3.MoveTowards(flat, wish * speed, Tuning.GroundAccel * dt);
                velocity.y = -3f; // keeps the controller pressed to slopes and steps
            }
            else
            {
                // Air control steers without killing the momentum carried out of a swing.
                float cap = Mathf.Max(flat.magnitude, Tuning.AirSpeed);
                flat = Vector3.ClampMagnitude(flat + wish * (Tuning.AirAccel * dt), cap);
                velocity.y -= Tuning.Gravity * dt;
            }
            velocity.x = flat.x;
            velocity.z = flat.z;

            if (Time.time - jumpQueued <= Tuning.JumpBuffer && Time.time - lastGrounded <= Tuning.CoyoteTime)
            {
                velocity.y = Tuning.JumpSpeed;
                jumpQueued = lastGrounded = -10f;
            }

            velocity = Vector3.ClampMagnitude(velocity, Tuning.MaxSpeed);
            Move(velocity * dt);
            if (!Attacking) Face(wish.sqrMagnitude > 0.01f ? wish : flat, Tuning.TurnRate);

            if (!cc.isGrounded && !stunned && !Attacking) TryGrabWall(wish);
        }

        void Move(Vector3 delta)
        {
            var flags = cc.Move(delta);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Lose the part of the velocity that runs into whatever we bumped.
            if (mode == Mode.Dead) return;
            float into = Vector3.Dot(velocity, hit.normal);
            if (into < 0f && hit.normal.y < 0.7f) velocity -= hit.normal * into;
        }

        bool SpendTether(float amount)
        {
            if (tether < amount)
            {
                Notice("Tether recharging");
                return false;
            }
            tether -= amount;
            lastTetherUse = Time.time;
            SendTether(true);
            return true;
        }

        void RegenTether(float dt)
        {
            if (mode != Mode.Swing && mode != Mode.Zip && Time.time - lastTetherUse >= Tuning.TetherRegenDelay)
                tether = Mathf.Min(Tuning.TetherMax, tether + Tuning.TetherRegen * dt);
            SendTether(false);
        }

        void SendTether(bool force)
        {
            bool edge = (tether >= Tuning.TetherMax || tether <= 0f) && sentTether != tether;
            if (!force && !edge && Mathf.Abs(tether - sentTether) < 1f) return;
            sentTether = tether;
            GameEvents.Tether(tether, Tuning.TetherMax);
        }

        void Notice(string text)
        {
            noticeUntil = Time.time + 1.5f;
            Prompts.Show(notice, text);
        }

        public void TakeDamage(float amount, Vector3 impulse)
        {
            if (mode == Mode.Dead || Time.time < invulnerableUntil) return;
            invulnerableUntil = Time.time + Tuning.HurtInvulnerability;
            health = Mathf.Max(0f, health - amount);
            GameEvents.Health(health, Tuning.PlayerHealth);
            if (mode == Mode.ClimbOver) FinishClimb();
            LeaveTraversal();
            CancelAttack();
            velocity += impulse;
            staggerUntil = Time.time + Tuning.HurtStagger;
            if (health <= 0f) Die();
        }

        void Die()
        {
            if (mode == Mode.Dead) return;
            if (mode == Mode.ClimbOver) FinishClimb();
            line.Hide();
            CancelAttack();
            mode = Mode.Dead;
            health = 0f;
            velocity.x = velocity.z = 0f;
            Prompts.Hide(notice);
            GameEvents.Health(0f, Tuning.PlayerHealth);
            Rig.SetState(AnimState.Down);
            GameEvents.Died();
        }

        void TickDead(float dt)
        {
            if (!cc.enabled) return;
            if (transform.position.y < Tuning.KillHeight - 10f)
            {
                cc.enabled = false;
                return;
            }
            velocity.y = cc.isGrounded ? -3f : velocity.y - Tuning.Gravity * dt;
            cc.Move(velocity * dt);
        }

        void Animate()
        {
            if (Time.time < staggerUntil) { Rig.SetState(AnimState.Hit); return; }
            if (Attacking) return; // set once when the attack starts
            var flat = new Vector2(velocity.x, velocity.z);
            switch (mode)
            {
                case Mode.Swing:
                case Mode.Zip: Rig.SetState(AnimState.Swing); break;
                case Mode.Wall: Rig.SetState(AnimState.Crawl, Mathf.Clamp01(velocity.magnitude / Tuning.CrawlSpeed)); break;
                case Mode.ClimbOver: Rig.SetState(AnimState.Crawl, 1f); break;
                default:
                    if (!cc.isGrounded && Time.time - lastGrounded > Tuning.CoyoteTime)
                        Rig.SetState(velocity.y > 0f ? AnimState.Jump : AnimState.Fall);
                    else if (flat.magnitude > 0.3f)
                        Rig.SetState(AnimState.Run, Mathf.Clamp01(flat.magnitude / Tuning.SprintSpeed));
                    else
                        Rig.SetState(AnimState.Idle);
                    break;
            }
        }
    }
}
