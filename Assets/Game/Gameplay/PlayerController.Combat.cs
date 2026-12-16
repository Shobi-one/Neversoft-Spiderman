using System.Collections.Generic;
using UnityEngine;

namespace Nightline.Gameplay
{
    // Melee combo (punch, punch, kick) and the stunning tether shot.
    public sealed partial class PlayerController
    {
        int comboStep = -1;
        float attackStart, attackEnd, comboExpires, nextShot;
        int nextStep;
        bool attackLanded, attackQueued;
        readonly HashSet<IDamageable> struck = new HashSet<IDamageable>();

        bool Attacking => comboStep >= 0;

        void Melee()
        {
            if (Attacking)
            {
                attackQueued = true;
                return;
            }
            StartAttack(Time.time <= comboExpires ? nextStep : 0);
        }

        void StartAttack(int step)
        {
            comboStep = step;
            attackStart = Time.time;
            attackEnd = Time.time + Tuning.ComboDuration[step];
            attackLanded = attackQueued = false;

            var target = NearestThug(Tuning.MeleeAssist, 110f, transform.forward);
            if (target != null)
            {
                Vector3 to = target.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            }
            Rig.SetState(AnimState.Idle); // restarts the clip on a repeated punch
            Rig.SetState(step == 2 ? AnimState.Kick : AnimState.Punch);
        }

        void CancelAttack()
        {
            comboStep = -1;
            comboExpires = 0f;
            attackQueued = false;
        }

        void TickCombat()
        {
            if (!Attacking) return;
            if (!attackLanded && Time.time >= attackStart + Tuning.ComboDuration[comboStep] * 0.45f)
            {
                attackLanded = true;
                Strike(comboStep);
            }
            if (Time.time < attackEnd) return;

            int next = (comboStep + 1) % Tuning.ComboDamage.Length;
            bool chain = attackQueued;
            comboStep = -1;
            nextStep = next;
            comboExpires = Time.time + Tuning.ComboWindow;
            if (chain && mode == Mode.Normal) StartAttack(next);
        }

        void Strike(int step)
        {
            struck.Clear();
            foreach (var c in Physics.OverlapSphere(Chest, Tuning.MeleeReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var target = c.GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, this) || !target.IsAlive || !struck.Add(target)) continue;
                Vector3 to = c.bounds.center - Chest;
                var flat = new Vector3(to.x, 0f, to.z);
                if (Vector3.Angle(transform.forward, flat) > Tuning.MeleeArc || !WorldQuery.LineOfSight(Chest, c.bounds.center)) continue;
                target.TakeDamage(Tuning.ComboDamage[step], flat.normalized * Tuning.ComboKnockback[step]);
            }
        }

        Thug NearestThug(float range, float arc, Vector3 forward)
        {
            Thug best = null;
            float bestScore = float.MaxValue;
            foreach (var thug in Thug.All)
            {
                if (!thug.IsAlive) continue;
                Vector3 to = thug.Chest - Chest;
                float angle = Vector3.Angle(forward, to);
                if (to.magnitude > range || angle > arc) continue;
                float score = to.magnitude + angle * 0.15f;
                if (score >= bestScore || !WorldQuery.LineOfSight(Chest, thug.Chest)) continue;
                best = thug;
                bestScore = score;
            }
            return best;
        }

        void Shoot()
        {
            if (Attacking || Time.time < nextShot || !SpendTether(Tuning.ShotCost)) return;
            nextShot = Time.time + Tuning.ShotCooldown;
            Vector3 aim = cam != null ? cam.transform.forward : transform.forward;
            // Flatten the aim for target picking so a downward camera pitch doesn't rule out enemies ahead.
            var target = NearestThug(Tuning.ShotRange, Tuning.ShotArc, Vector3.ProjectOnPlane(aim, Vector3.up).normalized);
            if (target == null) target = NearestThug(Tuning.ShotRange, Tuning.ShotArc, aim);

            Vector3 end;
            if (target != null)
            {
                end = target.Chest;
                target.TakeDamage(Tuning.ShotDamage, Vector3.zero);
                target.Stun(Tuning.ShotStun);
            }
            else
            {
                end = WorldQuery.Ray(Hand, aim, Tuning.ShotRange, out var hit) ? hit.point : Hand + aim * Tuning.ShotRange;
            }
            Face(end - transform.position, 100000f);
            line.Show(Hand, end, 0.15f);
        }
    }
}
