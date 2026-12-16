using UnityEngine;

namespace Nightline.Gameplay
{
    /// <summary>Physics queries against level geometry: triggers and gameplay actors are ignored.</summary>
    static class WorldQuery
    {
        static readonly RaycastHit[] Hits = new RaycastHit[32];
        static readonly Collider[] Overlaps = new Collider[32];

        public static bool IsActor(Collider c) => c.GetComponentInParent<Actor>() != null;
        public static bool Climbable(Collider c) => c.GetComponentInParent<NoClimb>() == null;

        public static bool Ray(Vector3 origin, Vector3 direction, float distance, out RaycastHit hit)
        {
            int n = Physics.RaycastNonAlloc(origin, direction.normalized, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return Closest(n, out hit);
        }

        public static bool Sphere(Vector3 origin, float radius, Vector3 direction, float distance, out RaycastHit hit)
        {
            int n = Physics.SphereCastNonAlloc(origin, radius, direction.normalized, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return Closest(n, out hit);
        }

        static bool Closest(int count, out RaycastHit hit)
        {
            hit = default;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                // distance 0 means the cast started inside the collider; point/normal are meaningless then
                if (Hits[i].distance <= 0f || Hits[i].distance >= best || IsActor(Hits[i].collider)) continue;
                best = Hits[i].distance;
                hit = Hits[i];
            }
            return best < float.MaxValue;
        }

        public static bool LineOfSight(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            return !Ray(from, d, Mathf.Max(0f, d.magnitude - 0.15f), out _);
        }

        /// <summary>True if a standing body fits with its feet at this point.</summary>
        public static bool RoomToStand(Vector3 feet)
        {
            float r = Tuning.BodyRadius * 0.9f;
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (r + 0.08f), feet + Vector3.up * (Tuning.BodyHeight - r), r,
                Overlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!IsActor(Overlaps[i])) return false;
            return true;
        }
    }
}
