using UnityEngine;

namespace Nightline.Gameplay
{
    // Tether swing, tether zip, wall crawl and ledge climb-over.
    public sealed partial class PlayerController
    {
        Vector3 anchor;
        float rope;
        Vector3 wallNormal;
        float wallBlockedUntil;
        readonly Vector3[] zipPath = new Vector3[2];
        int zipCount, zipIndex;
        float zipDeadline;
        bool zipEndsOnWall;
        Vector3 zipWallNormal;
        Vector3 climbFrom, climbTo;
        float climbT;

        Vector3 Hand => transform.position + Vector3.up * 1.4f;

        void LeaveTraversal()
        {
            if (mode != Mode.Swing && mode != Mode.Zip && mode != Mode.Wall) return;
            if (mode == Mode.Wall) wallBlockedUntil = Time.time + Tuning.WallRegrabDelay;
            mode = Mode.Normal;
            line.Hide();
        }

        // ---------------------------------------------------------------- swing

        void TrySwing()
        {
            if (!FindAnchor(out var point))
            {
                Notice("No anchor in reach - face a taller structure");
                return;
            }
            if (!SpendTether(Tuning.SwingCost)) return;
            CancelAttack();
            bool fromGround = cc.isGrounded && mode == Mode.Normal;
            if (mode == Mode.Wall) velocity = wallNormal * Tuning.WallJumpOut;
            if (fromGround) velocity.y = Tuning.JumpSpeed;
            anchor = point;
            rope = Mathf.Max(Tuning.SwingMinRope, Vector3.Distance(Hand, anchor));
            mode = Mode.Swing;
            wallBlockedUntil = Time.time + Tuning.WallRegrabDelay;
        }

        /// <summary>Picks the real surface point closest to an ideal spot above and ahead of the player.</summary>
        bool FindAnchor(out Vector3 best)
        {
            Vector3 origin = Hand;
            float yaw = cam != null ? cam.Yaw : transform.eulerAngles.y;
            Vector3 ideal = origin + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 12f, 9f);
            Vector3 result = default;
            float score = float.MaxValue;

            void Consider(Collider c, Vector3 p)
            {
                Vector3 d = p - origin;
                if (d.y < Tuning.SwingMinAnchorHeight || d.magnitude > Tuning.SwingRange) return;
                float s = Vector3.Distance(p, ideal);
                if (s >= score || !WorldQuery.Climbable(c) || !WorldQuery.LineOfSight(origin, p)) return;
                score = s;
                result = p;
            }

            for (int pitch = 25; pitch <= 75; pitch += 10)
                for (int turn = -60; turn <= 60; turn += 20)
                    if (WorldQuery.Ray(origin, Quaternion.Euler(-pitch, yaw + turn, 0f) * Vector3.forward, Tuning.SwingRange, out var hit))
                        Consider(hit.collider, hit.point);

            // Thin beams and antennae slip between rays, so also sample nearby colliders directly.
            foreach (var c in Physics.OverlapSphere(ideal, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                // Concave meshes have no ClosestPoint (their bounds may be empty air); the rays above cover them.
                bool exact = c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider m && m.convex);
                if (exact && !WorldQuery.IsActor(c)) Consider(c, c.ClosestPoint(ideal));
            }

            best = result;
            return score < float.MaxValue;
        }

        void TickSwing(float dt)
        {
            tether = Mathf.Max(0f, tether - Tuning.SwingDrain * dt);
            lastTetherUse = Time.time;

            bool jumped = GameInput.JumpPressed;
            if (jumped || !GameInput.SwingHeld || tether <= 0f)
            {
                velocity *= Tuning.SwingBoost;
                if (jumped) velocity.y = Mathf.Max(velocity.y, 0f) + Tuning.SwingReleaseLift;
                LeaveTraversal();
                return;
            }

            velocity.y -= Tuning.Gravity * dt;
            Vector3 wish = WishDirection();
            Vector3 radial = (Hand - anchor).normalized;
            velocity += Vector3.ProjectOnPlane(wish, radial) * (Tuning.SwingPump * dt);
            velocity = Vector3.ClampMagnitude(velocity * (1f - 0.05f * dt), Tuning.MaxSpeed);

            // Reel in while dragging the ground so the swing can lift off.
            if (cc.isGrounded) rope = Mathf.Max(Tuning.SwingMinRope, rope - Tuning.SwingReelSpeed * dt);

            Vector3 next = Hand + velocity * dt;
            Vector3 offset = next - anchor;
            if (offset.magnitude > rope)
            {
                Vector3 dir = offset.normalized;
                next = anchor + dir * rope;
                velocity -= dir * Mathf.Max(0f, Vector3.Dot(velocity, dir));
            }
            Move(next - Hand);
            line.Show(Hand, anchor);
            Face(velocity, Tuning.TurnRate);
            if (cc.isGrounded) lastGrounded = Time.time;
            else TryGrabWall(wish);
        }

        // ---------------------------------------------------------------- zip

        void TryZip()
        {
            Transform view = cam != null ? cam.transform : transform;
            // Start the aim ray level with the player so geometry between camera and player is skipped.
            float skip = Mathf.Max(0f, Vector3.Dot(Hand - view.position, view.forward));
            Vector3 from = view.position + view.forward * skip;
            if (!WorldQuery.Ray(from, view.forward, Tuning.ZipRange, out var hit) || !WorldQuery.Climbable(hit.collider)
                || hit.normal.y <= -0.3f || !WorldQuery.LineOfSight(Hand, hit.point))
            {
                Notice("No zip point - aim at a surface in range");
                return;
            }

            bool onWall = false;
            Vector3 n = Vector3.zero;
            int count = 1;
            Vector3 first, second = default;
            if (hit.normal.y > 0.7f)
            {
                if (!WorldQuery.RoomToStand(hit.point)) { Notice("No room there"); return; }
                first = hit.point + Vector3.up * 0.05f;
            }
            else
            {
                n = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                Vector3 outside = hit.point + n * (Tuning.BodyRadius + 0.1f);
                if (FindLedge(hit.point - n * 0.4f, 2.5f, out var top))
                {
                    first = new Vector3(outside.x, top.y + 0.15f, outside.z);
                    second = top + Vector3.up * 0.05f;
                    count = 2;
                }
                else
                {
                    first = outside - Vector3.up * 1.2f;
                    onWall = true;
                }
            }

            if (!SpendTether(Tuning.ZipCost)) return;
            LeaveTraversal();
            CancelAttack();
            zipPath[0] = first;
            zipPath[1] = second;
            zipCount = count;
            zipIndex = 0;
            zipEndsOnWall = onWall;
            zipWallNormal = n;
            anchor = hit.point;
            zipDeadline = Time.time + Tuning.ZipRange / Tuning.ZipSpeed + 0.4f;
            mode = Mode.Zip;
        }

        void TickZip(float dt)
        {
            lastTetherUse = Time.time;
            if (GameInput.JumpPressed)
            {
                velocity.y = Mathf.Max(velocity.y, Tuning.JumpSpeed * 0.6f);
                LeaveTraversal();
                return;
            }

            Vector3 to = zipPath[zipIndex] - transform.position;
            float step = Tuning.ZipSpeed * dt;
            velocity = to.normalized * Tuning.ZipSpeed;
            line.Show(Hand, anchor);
            Face(to, Tuning.TurnRate * 2f);

            Vector3 before = transform.position;
            cc.Move(Vector3.ClampMagnitude(to, step));
            bool arrived = Vector3.Distance(transform.position, zipPath[zipIndex]) < 0.35f;
            bool blocked = (transform.position - before).magnitude < Mathf.Min(step, to.magnitude) * 0.15f;

            if (arrived && ++zipIndex < zipCount) return;
            if (!arrived && !blocked && Time.time < zipDeadline) return;

            line.Hide();
            velocity = Vector3.zero;
            mode = Mode.Normal;
            if (zipEndsOnWall && WorldQuery.Ray(Chest, -zipWallNormal, 1f, out var wall) && WorldQuery.Climbable(wall.collider))
                EnterWall(wall.normal);
        }

        // ---------------------------------------------------------------- wall

        /// <summary>Airborne and pushing into a climbable wall: stick to it.</summary>
        void TryGrabWall(Vector3 wish)
        {
            if (Time.time < wallBlockedUntil || wish.sqrMagnitude < 0.25f) return;
            if (!WorldQuery.Ray(Chest, wish, Tuning.BodyRadius + Tuning.WallReach, out var hit)) return;
            if (Mathf.Abs(hit.normal.y) > 0.3f || !WorldQuery.Climbable(hit.collider)) return;
            if (Vector3.Dot(wish.normalized, -hit.normal) < 0.6f) return;
            line.Hide();
            EnterWall(hit.normal);
        }

        void EnterWall(Vector3 normal)
        {
            mode = Mode.Wall;
            wallNormal = Vector3.ProjectOnPlane(normal, Vector3.up).normalized;
            velocity = Vector3.zero;
        }

        void TickWall(float dt)
        {
            if (GameInput.JumpPressed)
            {
                velocity = wallNormal * Tuning.WallJumpOut + Vector3.up * Tuning.WallJumpUp;
                transform.rotation = Quaternion.LookRotation(wallNormal);
                LeaveTraversal();
                return;
            }
            if (GameInput.DropPressed
                || !WorldQuery.Ray(Chest, -wallNormal, 1.2f, out var hit) || !WorldQuery.Climbable(hit.collider)
                || Mathf.Abs(hit.normal.y) > 0.3f)
            {
                LeaveTraversal();
                return;
            }
            wallNormal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            Face(-wallNormal, Tuning.TurnRate);

            Vector2 input = GameInput.Move;
            Vector3 right = Vector3.Cross(Vector3.up, -wallNormal);
            // Keep left/right matching the screen when the camera looks out from the wall.
            if (cam != null && Vector3.Dot(cam.transform.right, right) < -0.2f) input.x = -input.x;

            if (input.y > 0.1f && !WorldQuery.Ray(transform.position + Vector3.up * 1.75f, -wallNormal, 1f, out _)
                && FindLedge(Chest - wallNormal * (hit.distance + 0.3f), 1.5f, out var top))
            {
                StartClimb(top);
                return;
            }

            // Don't crawl sideways off the edge of the wall or onto a forbidden patch.
            if (Mathf.Abs(input.x) > 0.01f)
            {
                Vector3 probe = Chest + right * (Mathf.Sign(input.x) * Tuning.BodyRadius);
                if (!WorldQuery.Ray(probe, -wallNormal, 1.2f, out var side) || !WorldQuery.Climbable(side.collider)) input.x = 0f;
            }

            velocity = (right * input.x + Vector3.up * input.y) * Tuning.CrawlSpeed;
            float gap = hit.distance - (Tuning.BodyRadius + 0.06f);
            cc.Move(velocity * dt - wallNormal * gap);

            if (input.y < -0.1f && cc.isGrounded) LeaveTraversal();
        }

        /// <summary>Looks down for a standable top surface at most maxRise above the given point.</summary>
        static bool FindLedge(Vector3 inside, float maxRise, out Vector3 top)
        {
            top = default;
            Vector3 above = inside + Vector3.up * (maxRise + 0.1f);
            if (!WorldQuery.Ray(above, Vector3.down, maxRise + 0.1f, out var hit)) return false;
            if (hit.normal.y < 0.7f || !WorldQuery.Climbable(hit.collider) || !WorldQuery.RoomToStand(hit.point)) return false;
            top = hit.point;
            return true;
        }

        void StartClimb(Vector3 top)
        {
            mode = Mode.ClimbOver;
            climbFrom = transform.position;
            climbTo = top + Vector3.up * 0.05f;
            climbT = 0f;
            velocity = Vector3.zero;
            cc.enabled = false;
        }

        void TickClimbOver(float dt)
        {
            climbT += dt / Tuning.ClimbOverTime;
            // Up first, then over the lip.
            var corner = new Vector3(climbFrom.x, climbTo.y + 0.1f, climbFrom.z);
            transform.position = climbT < 0.6f
                ? Vector3.Lerp(climbFrom, corner, climbT / 0.6f)
                : Vector3.Lerp(corner, climbTo, (climbT - 0.6f) / 0.4f);
            if (climbT >= 1f) FinishClimb();
        }

        void FinishClimb()
        {
            transform.position = climbTo;
            cc.enabled = true;
            mode = Mode.Normal;
            lastGrounded = Time.time;
            velocity = Vector3.down * 3f;
        }
    }
}
