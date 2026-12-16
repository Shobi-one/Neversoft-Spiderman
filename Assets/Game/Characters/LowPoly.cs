using System.Collections.Generic;
using UnityEngine;

namespace Nightline.Characters
{
    /// <summary>Palette entries. Every part is coloured by pointing its UVs at one texel.</summary>
    internal enum Swatch
    {
        Skin, SkinDeep, Hair, Black, Boot, Charcoal, Slate, Olive, OliveDark, Ochre, Teal, TealDark,
        Leather, Metal, Purple, Moss, Rust, Steel, Grey, Mustard, Cream, Denim, Rope, Hazard,
        Amber, GlowTeal, GlowWhite, Count
    }

    internal struct Ring
    {
        public float Y, W, D, X, Z;   // height, half width, half depth, centre offset
        public Ring(float y, float w, float d, float z = 0f, float x = 0f) { Y = y; W = w; D = d; X = x; Z = z; }
    }

    /// <summary>Builds flat-shaded low-poly meshes out of convex pieces.</summary>
    internal sealed class LowPoly
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> lit = new List<int>();
        readonly List<int> glow = new List<int>();

        public bool IsEmpty => vertices.Count == 0;

        static bool Glows(Swatch s) => s == Swatch.Amber || s == Swatch.GlowTeal || s == Swatch.GlowWhite;

        // Winding is derived from the piece centre, so callers never have to think about it.
        void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 centre, Swatch s)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, (a + b + c) / 3f - centre) < 0f)
            {
                Vector3 t = b; b = c; c = t;
                n = -n;
            }
            n = n.normalized;
            var uv = new Vector2(((int)s + 0.5f) / (int)Swatch.Count, 0.5f);
            var indices = Glows(s) ? glow : lit;
            Add(a, n, uv, indices);
            Add(b, n, uv, indices);
            Add(c, n, uv, indices);
        }

        void Add(Vector3 v, Vector3 n, Vector2 uv, List<int> indices)
        {
            indices.Add(vertices.Count);
            vertices.Add(v);
            normals.Add(n);
            uvs.Add(uv);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 centre, Swatch s)
        {
            Triangle(a, b, c, centre, s);
            Triangle(a, c, d, centre, s);
        }

        /// <summary>A capped tube through the given cross sections (4 sides makes a tapered box).</summary>
        public LowPoly Loft(Swatch s, int sides, params Ring[] rings)
        {
            float grow = 1f / Mathf.Cos(Mathf.PI / sides);
            var points = new Vector3[rings.Length][];
            for (int r = 0; r < rings.Length; r++)
            {
                points[r] = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = Mathf.PI / sides + i * 2f * Mathf.PI / sides;
                    var ring = rings[r];
                    points[r][i] = new Vector3(ring.X + Mathf.Cos(a) * ring.W * grow, ring.Y, ring.Z + Mathf.Sin(a) * ring.D * grow);
                }
            }
            for (int r = 0; r + 1 < rings.Length; r++)
            {
                Vector3 centre = (Centre(rings[r]) + Centre(rings[r + 1])) * 0.5f;
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    Quad(points[r][i], points[r][j], points[r + 1][j], points[r + 1][i], centre, s);
                }
            }
            int last = rings.Length - 1;
            Vector3 first = (Centre(rings[0]) + Centre(rings[1])) * 0.5f;
            Vector3 final = (Centre(rings[last - 1]) + Centre(rings[last])) * 0.5f;
            for (int i = 1; i + 1 < sides; i++)
            {
                Triangle(points[0][0], points[0][i], points[0][i + 1], first, s);
                Triangle(points[last][0], points[last][i], points[last][i + 1], final, s);
            }
            return this;
        }

        static Vector3 Centre(Ring r) => new Vector3(r.X, r.Y, r.Z);

        public LowPoly Box(Swatch s, float x, float y, float z, float width, float height, float depth,
            float pitch = 0f, float yaw = 0f, float roll = 0f)
        {
            var centre = new Vector3(x, y, z);
            var rotation = Quaternion.Euler(pitch, yaw, roll);
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
                p[i] = centre + rotation * new Vector3(
                    ((i & 1) == 0 ? -0.5f : 0.5f) * width,
                    ((i & 2) == 0 ? -0.5f : 0.5f) * height,
                    ((i & 4) == 0 ? -0.5f : 0.5f) * depth);
            Quad(p[0], p[1], p[3], p[2], centre, s);
            Quad(p[4], p[5], p[7], p[6], centre, s);
            Quad(p[0], p[1], p[5], p[4], centre, s);
            Quad(p[2], p[3], p[7], p[6], centre, s);
            Quad(p[0], p[2], p[6], p[4], centre, s);
            Quad(p[1], p[3], p[7], p[5], centre, s);
            return this;
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(lit, 0);
            mesh.SetTriangles(glow, 1);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
