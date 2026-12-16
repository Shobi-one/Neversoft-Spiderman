using System.Collections.Generic;
using UnityEngine;

namespace Nightline.Level
{
    /// <summary>Accumulates boxes into one mesh. UVs are in metres divided by the tile size.</summary>
    internal sealed class BoxMesh
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> sides = new List<int>();
        readonly List<int> caps = new List<int>();

        public void Add(Vector3 center, Vector3 size, float tile)
        {
            Vector3 h = size * 0.5f;
            Face(center, h, Vector3.right, Vector3.up, tile, sides);
            Face(center, h, Vector3.left, Vector3.up, tile, sides);
            Face(center, h, Vector3.forward, Vector3.up, tile, sides);
            Face(center, h, Vector3.back, Vector3.up, tile, sides);
            Face(center, h, Vector3.right, Vector3.forward, tile, caps);
            Face(center, h, Vector3.right, Vector3.back, tile, caps);
        }

        void Face(Vector3 center, Vector3 half, Vector3 u, Vector3 v, float tile, List<int> tris)
        {
            Vector3 n = Vector3.Cross(v, u);
            Vector3 origin = center + Vector3.Scale(n - u - v, half);
            Vector3 du = Vector3.Scale(u, half) * 2f;
            Vector3 dv = Vector3.Scale(v, half) * 2f;
            float w = du.magnitude / tile, t = dv.magnitude / tile;
            int i = verts.Count;
            verts.Add(origin); verts.Add(origin + dv); verts.Add(origin + du + dv); verts.Add(origin + du);
            for (int k = 0; k < 4; k++) normals.Add(n);
            // V counts down from the top edge so window rows line up under every roof line.
            uvs.Add(new Vector2(0, -t)); uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(w, 0)); uvs.Add(new Vector2(w, -t));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        /// <summary>Submesh 0 is the four sides, submesh 1 is top and bottom.</summary>
        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(sides, 0);
            mesh.SetTriangles(caps, 1);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Procedural textures and materials. Everything created here is tracked for disposal.</summary>
    internal sealed class LevelArt
    {
        const int Cell = 16, FacadeSize = Cell * 8;

        readonly List<Object> owned = new List<Object>();
        readonly Material litTemplate, glowTemplate, unlitTemplate;
        readonly System.Random random = new System.Random(1907);

        public LevelArt(Material lit, Material glow, Material unlit)
        {
            litTemplate = lit ? lit : Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            glowTemplate = glow ? glow : litTemplate;
            unlitTemplate = unlit ? unlit : Own(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
        }

        public T Own<T>(T obj) where T : Object
        {
            owned.Add(obj);
            return obj;
        }

        public void Dispose()
        {
            foreach (var o in owned) if (o) Object.Destroy(o);
            owned.Clear();
        }

        public Material Lit(Color color, float smoothness = 0.15f, Texture2D map = null)
        {
            var m = Own(new Material(litTemplate));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            if (map) m.SetTexture("_BaseMap", map);
            return m;
        }

        public Material Glow(Color color, float intensity, Texture2D emission = null, Texture2D map = null)
        {
            var m = Own(new Material(glowTemplate));
            m.SetColor("_BaseColor", map ? Color.white : color * 0.4f);
            m.SetFloat("_Smoothness", 0.2f);
            if (map) m.SetTexture("_BaseMap", map);
            m.EnableKeyword("_EMISSION");
            if (emission) m.SetTexture("_EmissionMap", emission);
            m.SetColor("_EmissionColor", color * intensity);
            return m;
        }

        public Material Unlit(Color color, Texture2D map = null)
        {
            var m = Own(new Material(unlitTemplate));
            m.SetColor("_BaseColor", color);
            if (map) m.SetTexture("_BaseMap", map);
            return m;
        }

        public Texture2D Noise(int size, float low, float high)
        {
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++)
            {
                float v = Mathf.Lerp(low, high, (float)random.NextDouble());
                px[i] = new Color(v, v, v, 1f);
            }
            return Texture(size, px);
        }

        /// <summary>An 8 x 8 grid of windows; returns the facade colour map and the matching emission map.</summary>
        public void Windows(Color wall, Color light, float litChance, out Texture2D map, out Texture2D emission)
        {
            var colour = new Color[FacadeSize * FacadeSize];
            var glow = new Color[FacadeSize * FacadeSize];
            for (int cy = 0; cy < 8; cy++)
                for (int cx = 0; cx < 8; cx++)
                {
                    bool lit = random.NextDouble() < litChance;
                    float level = 0.35f + 0.65f * (float)random.NextDouble();
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                        {
                            int i = (cy * Cell + y) * FacadeSize + cx * Cell + x;
                            bool pane = x >= 4 && x < 12 && y >= 4 && y < 13;
                            bool frame = pane && (x == 8 || y == 9);
                            colour[i] = pane ? new Color(0.05f, 0.07f, 0.1f) : wall * (y < 2 ? 1.35f : 1f);
                            colour[i].a = 1f;
                            glow[i] = pane && !frame && lit ? light * level : Color.black;
                            glow[i].a = 1f;
                        }
                }
            map = Texture(FacadeSize, colour);
            emission = Texture(FacadeSize, glow);
        }

        /// <summary>Distant facade with the window light painted straight into the colour, for unlit use.</summary>
        public Texture2D Backdrop(Color wall, Color light, float litChance)
        {
            var px = new Color[FacadeSize * FacadeSize];
            for (int cy = 0; cy < 8; cy++)
                for (int cx = 0; cx < 8; cx++)
                {
                    bool lit = random.NextDouble() < litChance;
                    for (int y = 0; y < Cell; y++)
                        for (int x = 0; x < Cell; x++)
                            px[(cy * Cell + y) * FacadeSize + cx * Cell + x] =
                                lit && x >= 5 && x < 11 && y >= 5 && y < 12 ? light : wall;
                }
            return Texture(FacadeSize, px);
        }

        Texture2D Texture(int size, Color[] px)
        {
            var t = Own(new Texture2D(size, size, TextureFormat.RGBA32, true));
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }
    }
}
