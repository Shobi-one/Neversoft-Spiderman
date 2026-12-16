using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nightline.Level
{
    /// <summary>
    /// Level 1 "Dead Air". Builds the harbour district from code, spawns the actors and runs the objectives.
    /// The route runs towards +Z. Roof heights and gaps assume a 2.5 m high / 6 m long jump and a 35 m tether.
    /// </summary>
    public sealed class LevelBuilder : MonoBehaviour
    {
        // Saved into the scene by SceneSetup so the shader variants survive a player build.
        [SerializeField] Material litTemplate;
        [SerializeField] Material glowTemplate;
        [SerializeField] Material unlitTemplate;

        const float Ground = -30f;       // street and water level, visual only
        const float KillHeight = -22f;   // fallback only; gameplay is expected to act at -20
        const float FacadeTile = 24f;    // 8 windows of 3 m
        const float RoofTile = 4f;
        const float TrimChunk = 40f;     // trim is merged per this much route, to keep light lists short

        static readonly Color Night = new Color(0.035f, 0.055f, 0.10f);
        static readonly Vector3 SpawnPoint = new Vector3(0f, 4f, -5f);
        static readonly Vector3 TowerBase = new Vector3(0f, 12f, 232f);
        const float TowerTop = 27f;

        public void SetTemplates(Material lit, Material glow, Material unlit)
        {
            litTemplate = lit;
            glowTemplate = glow;
            unlitTemplate = unlit;
        }

        LevelArt art;
        Transform solids, obstacles, decor;
        readonly Dictionary<(Vector3, float), Mesh> meshes = new Dictionary<(Vector3, float), Mesh>();
        readonly Dictionary<(Material, int), BoxMesh> trimBatches = new Dictionary<(Material, int), BoxMesh>();
        Material[] facades;
        Material roof, concrete, steel, craneRed, water, street, amber, cyan, redLamp, paleTrim, streetLamp, goalGlow;
        Light beacon;

        Transform player;
        readonly List<GameObject> captives = new List<GameObject>();
        int rescued;
        bool ready, completed, killSent;
        string objective;

        IEnumerator Start()
        {
            art = new LevelArt(litTemplate, glowTemplate, unlitTemplate);
            solids = Group("Solid", false);
            obstacles = Group("Obstacles", true);
            decor = Group("Decor", true);

            Atmosphere();
            Materials();
            Route();
            Anchors();
            Tower();
            Neighbourhood();
            Harbour();
            Skyline();
            FlushTrim();
            Physics.SyncTransforms();

            yield return null;
            Spawn();
            yield return null;   // let spawned actors and UI finish their own Start
            SetUpCameras();
            GameEvents.Rescues(rescued, captives.Count);
            ready = true;
            UpdateObjective();
        }

        void OnDestroy()
        {
            art?.Dispose();
        }

        // ---------------------------------------------------------------- layout

        void Route()
        {
            // name, centre x, z from, z to, width, roof height, facade
            Roof("R0 Fish Exchange", 0f, -9f, 9f, 16f, 4f, 0);
            Roof("R1 Net Loft", 0f, 12.5f, 26.5f, 14f, 4.5f, 1);       // 3.5 m jump
            Roof("R2 Chandlery", 0f, 30.5f, 44.5f, 14f, 3.5f, 2);      // 4 m jump
            Roof("R3 Weigh House", 0f, 64.5f, 84.5f, 18f, 3.5f, 0);    // 20 m swing
            Roof("R4 Cold Store", 0f, 84.5f, 110.5f, 22f, 15.5f, 1);   // 12 m wall
            Roof("R5 Sail Works", -4f, 115f, 135f, 20f, 12f, 2);       // 4.5 m jump, down
            Roof("R6 Customs Annex", -4f, 157f, 183f, 24f, 11f, 0);    // 22 m swing
            Roof("R7 Pilot Station", 0f, 188f, 210f, 22f, 12f, 1);     // 5 m jump
            Roof("R8 Relay Yard", 0f, 214f, 248f, 32f, 12f, 2);        // 4 m jump

            // Small hops that introduce jumping before the first gap.
            Obstacle(new Vector3(0f, 4.4f, 1f), new Vector3(16f, 0.8f, 0.8f), steel);
            Obstacle(new Vector3(-3f, 5.2f, 19f), new Vector3(3f, 1.4f, 2.4f), concrete);
            Obstacle(new Vector3(3.5f, 4.1f, 37f), new Vector3(2.4f, 1.2f, 3f), concrete);

            // Cover on the fighting roofs, kept off the through line.
            Obstacle(new Vector3(-7f, 16.3f, 95f), new Vector3(3f, 1.6f, 3f), concrete);
            Obstacle(new Vector3(7f, 16f, 102f), new Vector3(2f, 1f, 4f), steel);
            Obstacle(new Vector3(-11f, 11.7f, 168f), new Vector3(3f, 1.4f, 3f), concrete);
            Obstacle(new Vector3(4f, 11.6f, 176f), new Vector3(2f, 1.2f, 3f), steel);
            Obstacle(new Vector3(-6f, 12.8f, 199f), new Vector3(3f, 1.6f, 2f), concrete);
            Obstacle(new Vector3(7f, 12.6f, 204f), new Vector3(2.5f, 1.2f, 2.5f), steel);

            // A water tank on the Sail Works: climbable and a tether anchor.
            Solid("Water Tank", new Vector3(-11f, 17f, 127f), new Vector3(4f, 4f, 4f), steel, steel, RoofTile);
            foreach (float x in new[] { -12.5f, -9.5f })
                foreach (float z in new[] { 125.5f, 128.5f })
                    Solid("Tank Leg", new Vector3(x, 13.5f, z), new Vector3(0.4f, 3f, 0.4f), steel, steel, RoofTile);

            // Climbing cues on the Cold Store wall.
            for (float y = 5f; y < 15f; y += 2f)
            {
                Trim(cyan, new Vector3(-2.2f, y, 84.42f), new Vector3(0.9f, 0.18f, 0.1f));
                Trim(cyan, new Vector3(2.2f, y, 84.42f), new Vector3(0.9f, 0.18f, 0.1f));
            }
            Trim(cyan, new Vector3(0f, 15.42f, 84.42f), new Vector3(8f, 0.16f, 0.12f));

            PointLight(new Vector3(-4f, 8.5f, -2f), new Color(1f, 0.7f, 0.4f), 14f, 30f);
            PointLight(new Vector3(0f, 11f, 77f), new Color(0.35f, 0.85f, 1f), 18f, 40f);
            PointLight(new Vector3(0f, 21f, 99f), new Color(1f, 0.72f, 0.42f), 18f, 50f);
            PointLight(new Vector3(-4f, 17f, 170f), new Color(1f, 0.62f, 0.35f), 18f, 50f);
            PointLight(new Vector3(0f, 18f, 199f), new Color(0.55f, 0.75f, 1f), 16f, 45f);
            PointLight(new Vector3(-9f, 17f, 224f), new Color(1f, 0.72f, 0.42f), 16f, 40f);
        }

        void Anchors()
        {
            // First swing: a dock gantry whose beam hangs 12 m above the middle of the gap.
            foreach (float x in new[] { -13f, 13f })
                Solid("Gantry Leg", new Vector3(x, (Ground + 17f) * 0.5f, 54.5f), new Vector3(1.4f, 17f - Ground, 1.4f), craneRed, craneRed, RoofTile);
            Solid("Gantry Beam", new Vector3(0f, 16f, 54.5f), new Vector3(27.4f, 1f, 1.4f), craneRed, craneRed, RoofTile);
            Trim(amber, new Vector3(0f, 15.45f, 54.5f), new Vector3(6f, 0.12f, 0.5f));
            PointLight(new Vector3(0f, 13f, 54.5f), new Color(1f, 0.6f, 0.2f), 14f, 30f);

            // Second swing: a radio mast with a yard arm over the gap.
            Solid("Mast", new Vector3(11f, (Ground + 31f) * 0.5f, 146f), new Vector3(1.2f, 31f - Ground, 1.2f), steel, steel, RoofTile);
            Solid("Yard Arm", new Vector3(1f, 25f, 146f), new Vector3(20f, 0.8f, 1f), steel, steel, RoofTile);
            Trim(amber, new Vector3(-4f, 24.55f, 146f), new Vector3(5f, 0.12f, 0.4f));
            Trim(redLamp, new Vector3(11f, 31.3f, 146f), new Vector3(0.6f, 0.6f, 0.6f));
            PointLight(new Vector3(-4f, 22f, 146f), new Color(1f, 0.6f, 0.2f), 14f, 30f);
        }

        void Tower()
        {
            float height = TowerTop - TowerBase.y;
            var mid = new Vector3(TowerBase.x, TowerBase.y + height * 0.5f, TowerBase.z);
            // The shaft top is the goal deck: no overhang, so a crawl goes straight over the edge.
            Solid("Tower Shaft", mid, new Vector3(8f, height, 8f), concrete, roof, RoofTile);

            // Antenna at the back of the deck, with cross arms to tether from.
            float z = TowerBase.z + 3.2f;
            Solid("Antenna", new Vector3(0f, TowerTop + 11f, z), new Vector3(0.8f, 22f, 0.8f), craneRed, craneRed, RoofTile);
            for (int i = 0; i < 3; i++)
            {
                float y = TowerTop + 8f + i * 5f;
                Solid("Antenna Arm", new Vector3(0f, y, z), new Vector3(7f - i * 1.8f, 0.4f, 0.4f), steel, steel, RoofTile);
                Trim(redLamp, new Vector3(0f, y + 0.5f, z - 0.5f), new Vector3(0.3f, 0.3f, 0.3f));
            }
            Trim(redLamp, new Vector3(0f, TowerTop + 22.4f, z), new Vector3(0.9f, 0.9f, 0.9f));

            // Deck marker and lattice dressing (no colliders).
            for (int s = -1; s <= 1; s += 2)
            {
                Trim(goalGlow, new Vector3(0f, TowerTop + 0.03f, TowerBase.z + s * 2f), new Vector3(4.3f, 0.06f, 0.3f));
                Trim(goalGlow, new Vector3(s * 2f, TowerTop + 0.03f, TowerBase.z), new Vector3(0.3f, 0.06f, 3.7f));
                for (int t = -1; t <= 1; t += 2)
                    Visual("Lattice Leg", new Vector3(s * 4.3f, mid.y, TowerBase.z + t * 4.3f), new Vector3(0.3f, height, 0.3f), craneRed, craneRed, RoofTile, decor);
            }
            for (float y = TowerBase.y + 4f; y < TowerTop; y += 4f)
                foreach (int s in new[] { -1, 1 })
                {
                    Trim(paleTrim, new Vector3(0f, y, TowerBase.z + s * 4.3f), new Vector3(8.6f, 0.15f, 0.15f));
                    Trim(paleTrim, new Vector3(s * 4.3f, y, TowerBase.z), new Vector3(0.15f, 0.15f, 8.6f));
                }
            beacon = PointLight(new Vector3(0f, TowerTop + 4f, TowerBase.z), new Color(1f, 0.2f, 0.15f), 18f, 60f);
        }

        void Neighbourhood()
        {
            // Flanking blocks: solid, so they can be crawled and tethered, but clear of the route.
            var random = new System.Random(58);
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            foreach (int side in new[] { -1, 1 })
                for (float z = -20f; z < 260f; )
                {
                    float depth = Range(12f, 22f), width = Range(10f, 18f);
                    float top = Range(-12f, z < 80f ? 9f : 17f);
                    float x = side * (Range(24f, 34f) + width * 0.5f);
                    Roof("Block", x, z, z + depth, width, top, random.Next(facades.Length));
                    if (random.NextDouble() < 0.4)
                        Obstacle(new Vector3(x, top + 1f, z + depth * 0.5f), new Vector3(3f, 2f, 3f), concrete);
                    z += depth + Range(5f, 12f);
                }
        }

        void Harbour()
        {
            // Water and streets carry no colliders: falling past the roofs is fatal.
            Visual("Water", new Vector3(0f, Ground - 0.5f, 120f), new Vector3(700f, 1f, 700f), water, water, 14f, decor);

            foreach (float x in new[] { -34f, -78f })
            {
                Visual("Quay", new Vector3(x, Ground + 0.1f, 120f), new Vector3(30f, 0.4f, 340f), street, street, 6f, decor);
                for (float z = -40f; z < 290f; z += 14f)
                {
                    Trim(streetLamp, new Vector3(x - 8f, Ground + 0.45f, z), new Vector3(0.9f, 0.3f, 0.9f));
                    Trim(streetLamp, new Vector3(x + 8f, Ground + 0.45f, z + 7f), new Vector3(0.9f, 0.3f, 0.9f));
                    Trim(amber, new Vector3(x, Ground + 0.32f, z), new Vector3(0.25f, 0.05f, 5f));
                }
            }

            // Dock cranes out over the water.
            foreach (var p in new[] { new Vector3(62f, 24f, 30f), new Vector3(70f, 34f, 118f), new Vector3(58f, 28f, 205f) })
            {
                foreach (float dz in new[] { -5f, 5f })
                    Solid("Crane Leg", new Vector3(p.x, (p.y + Ground) * 0.5f, p.z + dz), new Vector3(1.6f, p.y - Ground, 1.6f), craneRed, craneRed, RoofTile);
                Solid("Crane Jib", new Vector3(p.x - 8f, p.y, p.z), new Vector3(30f, 1.4f, 11.6f), craneRed, craneRed, RoofTile);
                Trim(redLamp, new Vector3(p.x - 23f, p.y + 1f, p.z), Vector3.one * 0.8f);
                Visual("Hook Cable", new Vector3(p.x - 18f, p.y - 8f, p.z), new Vector3(0.15f, 15f, 0.15f), steel, steel, RoofTile, decor);
                Visual("Container", new Vector3(p.x - 18f, p.y - 17f, p.z), new Vector3(6f, 2.6f, 2.6f), craneRed, craneRed, RoofTile, decor);
            }

            // A moored freighter fills the view from the first swing.
            Visual("Freighter Hull", new Vector3(95f, Ground + 2f, 70f), new Vector3(18f, 8f, 70f), steel, steel, RoofTile, decor);
            Visual("Freighter Bridge", new Vector3(95f, Ground + 12f, 46f), new Vector3(14f, 12f, 12f), facades[1], roof, FacadeTile, decor);
        }

        void Skyline()
        {
            var random = new System.Random(311);
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var boxes = new[] { new BoxMesh(), new BoxMesh() };
            var centre = new Vector3(0f, 0f, 120f);
            for (int i = 0; i < 150; i++)
            {
                float angle = i / 150f * Mathf.PI * 2f;
                float radius = Range(0f, 80f);
                var p = centre + new Vector3(Mathf.Sin(angle) * (130f + radius), 0f, Mathf.Cos(angle) * (210f + radius));
                float top = Range(-8f, 42f);
                boxes[i % 2].Add(new Vector3(p.x, (top + Ground) * 0.5f, p.z), new Vector3(Range(9f, 22f), top - Ground, Range(9f, 22f)), FacadeTile);
            }
            var wall = new Color(0.04f, 0.055f, 0.09f);
            var glows = new[] { new Color(0.8f, 0.6f, 0.33f), new Color(0.42f, 0.58f, 0.8f) };
            var cap = art.Unlit(Night * 1.4f);
            for (int i = 0; i < boxes.Length; i++)
            {
                // Unlit, so the backdrop costs no lighting.
                var front = art.Unlit(Color.white, art.Backdrop(wall, glows[i], 0.2f));
                Renderer("Skyline", art.Own(boxes[i].ToMesh("Skyline " + i)), front, cap, decor, Vector3.zero, false);
            }
        }

        // ---------------------------------------------------------------- look

        void Atmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0055f;
            RenderSettings.fogColor = Night;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.25f, 0.38f);
            RenderSettings.skybox = null;

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.68f, 1f);
            moon.intensity = 0.8f;
            moon.shadows = LightShadows.Soft;
            RenderSettings.sun = moon;
        }

        void Materials()
        {
            facades = new Material[3];
            var walls = new[] { new Color(0.24f, 0.17f, 0.16f), new Color(0.17f, 0.20f, 0.26f), new Color(0.22f, 0.22f, 0.20f) };
            var lights = new[] { new Color(1f, 0.72f, 0.38f), new Color(0.6f, 0.8f, 1f), new Color(1f, 0.85f, 0.55f) };
            for (int i = 0; i < facades.Length; i++)
            {
                art.Windows(walls[i], lights[i], 0.24f, out var map, out var emission);
                facades[i] = art.Glow(Color.white, 1.1f, emission, map);
            }

            var gravel = art.Noise(64, 0.65f, 1f);
            roof = art.Lit(new Color(0.20f, 0.21f, 0.25f), 0.1f, gravel);
            concrete = art.Lit(new Color(0.36f, 0.37f, 0.40f), 0.1f, gravel);
            steel = art.Lit(new Color(0.22f, 0.26f, 0.32f), 0.45f);
            craneRed = art.Lit(new Color(0.48f, 0.15f, 0.10f), 0.3f);
            water = art.Lit(new Color(0.03f, 0.09f, 0.13f), 0.88f, art.Noise(32, 0.6f, 1f));
            street = art.Lit(new Color(0.09f, 0.09f, 0.10f), 0.35f, gravel);
            amber = art.Glow(new Color(1f, 0.62f, 0.15f), 2f);
            cyan = art.Glow(new Color(0.25f, 0.85f, 1f), 1.8f);
            redLamp = art.Glow(new Color(1f, 0.12f, 0.08f), 2.5f);
            streetLamp = art.Glow(new Color(1f, 0.75f, 0.45f), 2.5f);
            goalGlow = art.Glow(new Color(0.3f, 1f, 0.6f), 1.8f);
            paleTrim = art.Lit(new Color(0.55f, 0.58f, 0.66f), 0.2f);
        }

        // ---------------------------------------------------------------- building blocks

        Transform Group(string name, bool noClimb)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            if (noClimb) t.gameObject.AddComponent<NoClimb>();
            return t;
        }

        void Roof(string name, float x, float z0, float z1, float width, float top, int facade)
        {
            var centre = new Vector3(x, (top + Ground) * 0.5f, (z0 + z1) * 0.5f);
            var size = new Vector3(width, top - Ground, z1 - z0);
            Solid(name, centre, size, facades[facade], roof, FacadeTile);

            // Flush edge lines make ledges readable without adding lips that would snag movement.
            float y = top + 0.015f;
            Trim(paleTrim, new Vector3(x, y, z0 + 0.15f), new Vector3(width, 0.03f, 0.3f));
            Trim(paleTrim, new Vector3(x, y, z1 - 0.15f), new Vector3(width, 0.03f, 0.3f));
            Trim(paleTrim, new Vector3(x - width * 0.5f + 0.15f, y, centre.z), new Vector3(0.3f, 0.03f, size.z - 0.6f));
            Trim(paleTrim, new Vector3(x + width * 0.5f - 0.15f, y, centre.z), new Vector3(0.3f, 0.03f, size.z - 0.6f));
        }

        /// <summary>Collidable, crawlable and tetherable.</summary>
        void Solid(string name, Vector3 centre, Vector3 size, Material side, Material cap, float tile)
        {
            Visual(name, centre, size, side, cap, tile, solids).AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Collidable rooftop clutter that cannot be crawled or tethered.</summary>
        void Obstacle(Vector3 centre, Vector3 size, Material material)
        {
            Visual("Obstacle", centre, size, material, material, RoofTile, obstacles).AddComponent<BoxCollider>().size = size;
        }

        GameObject Visual(string name, Vector3 centre, Vector3 size, Material side, Material cap, float tile, Transform parent)
        {
            if (!meshes.TryGetValue((size, tile), out var mesh))
            {
                var box = new BoxMesh();
                box.Add(Vector3.zero, size, tile);
                meshes[(size, tile)] = mesh = art.Own(box.ToMesh("Box"));
            }
            return Renderer(name, mesh, side, cap, parent, centre, true);
        }

        static GameObject Renderer(string name, Mesh mesh, Material side, Material cap, Transform parent, Vector3 position, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { side, cap };
            if (!shadows) renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Small collider-free detail, merged per material to limit draw calls.</summary>
        void Trim(Material material, Vector3 centre, Vector3 size)
        {
            var key = (material, Mathf.FloorToInt(centre.z / TrimChunk));
            if (!trimBatches.TryGetValue(key, out var batch)) trimBatches[key] = batch = new BoxMesh();
            batch.Add(centre, size, RoofTile);
        }

        void FlushTrim()
        {
            foreach (var pair in trimBatches)
                Renderer("Trim", art.Own(pair.Value.ToMesh("Trim")), pair.Key.Item1, pair.Key.Item1, decor, Vector3.zero, false);
            trimBatches.Clear();
        }

        Light PointLight(Vector3 position, Color color, float range, float intensity)
        {
            var light = new GameObject("Lamp").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            return light;
        }

        // ---------------------------------------------------------------- actors

        void Spawn()
        {
            var back = Quaternion.Euler(0f, 180f, 0f);

            var hero = Factory.Player?.Invoke(SpawnPoint, Quaternion.identity);
            if (hero) player = hero.transform;
            else Debug.LogWarning("Level: no Player factory; showing the level without a hero.");

            var thugs = new[]
            {
                // Cold Store
                new Vector3(-4f, 15.5f, 97f), new Vector3(5f, 15.5f, 98f), new Vector3(1f, 15.5f, 105f),
                // Customs Annex
                new Vector3(-9f, 11f, 171f), new Vector3(1f, 11f, 170f), new Vector3(-4f, 11f, 178f),
                // Pilot Station
                new Vector3(-7f, 12f, 195f), new Vector3(5f, 12f, 196f), new Vector3(-2f, 12f, 203f), new Vector3(4f, 12f, 207f),
                // Relay Yard
                new Vector3(8f, 12f, 225f),
            };
            foreach (var p in thugs) Factory.Thug?.Invoke(p, back);

            var engineers = new[] { new Vector3(-6f, 15.5f, 106f), new Vector3(5f, 11f, 180f), new Vector3(-8f, 12f, 207f) };
            foreach (var p in engineers)
            {
                var captive = Factory.Captive?.Invoke(p, back);
                if (captive) captives.Add(captive);
                Trim(amber, p + new Vector3(0f, 0.02f, 1.4f), new Vector3(1.6f, 0.04f, 0.2f));
            }
            FlushTrim();
        }

        void SetUpCameras()
        {
            if (Camera.allCamerasCount == 0)
            {
                var camera = new GameObject("Overview Camera").AddComponent<Camera>();
                camera.gameObject.tag = "MainCamera";
                camera.gameObject.AddComponent<AudioListener>();
                camera.transform.position = new Vector3(-55f, 55f, -40f);
                camera.transform.LookAt(new Vector3(0f, 5f, 100f));
            }
            foreach (var camera in Camera.allCameras)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Night;
                camera.farClipPlane = Mathf.Max(camera.farClipPlane, 600f);
            }
        }

        // ---------------------------------------------------------------- flow

        void Update()
        {
            if (water) water.SetTextureOffset("_BaseMap", new Vector2(Time.time * 0.02f, Time.time * 0.035f));
            if (beacon) beacon.intensity = Mathf.PingPong(Time.time * 60f, 60f) + 8f;
            if (!ready || completed) return;

            int count = 0;
            foreach (var c in captives)
                if (!c || !c.activeInHierarchy) count++;
            if (count != rescued)
            {
                rescued = count;
                GameEvents.Rescues(rescued, captives.Count);
            }

            if (player)
            {
                var p = player.position;
                if (p.y < KillHeight && !killSent)
                {
                    killSent = true;
                    var body = player.GetComponent<IDamageable>();
                    if (body != null && body.IsAlive) body.TakeDamage(100000f, Vector3.zero);
                }

                bool onDeck = p.y >= TowerTop - 0.3f && p.y < TowerTop + 6f
                    && Mathf.Abs(p.x - TowerBase.x) < 4.2f && Mathf.Abs(p.z - TowerBase.z) < 4.2f;
                if (onDeck && rescued >= captives.Count)
                {
                    completed = true;
                    GameEvents.Objective("Port Vesper is back on the air.");
                    GameEvents.Completed();
                    return;
                }
            }
            UpdateObjective();
        }

        void UpdateObjective()
        {
            bool allFree = rescued >= captives.Count;
            string goal = allFree
                ? "Reach the top of the broadcast tower"
                : $"Free the radio engineers ({rescued}/{captives.Count})";
            string hint = Hint(player ? player.position : SpawnPoint, allFree);
            string text = hint.Length > 0 ? goal + "\n" + hint : goal;
            if (text == objective) return;
            objective = text;
            GameEvents.Objective(text);
        }

        static string Hint(Vector3 p, bool allFree)
        {
            if (p.z < 8f) return "Run, and jump the vent pipe.";
            if (p.z < 36f) return "Sprint to the edge and jump across.";
            if (p.z < 64f) return "Too far to jump: tether to the crane beam and swing over.";
            if (p.z < 84.6f && p.y < 14f) return "Leap at the lit wall and crawl to the top.";
            if (p.z < 112f) return allFree ? "" : "Blackout Crew ahead: beat the guards and free the engineer.";
            if (p.z < 135f) return "Jump down to the Sail Works and head for the radio mast.";
            if (p.z < 157f) return "Tether to the mast's yard arm and swing across.";
            if (p.z < 214f) return allFree ? "" : "Clear the guards and free the engineers.";
            if (!allFree) return "Engineers are still held back along the rooftops.";
            return "Crawl up the tower shaft, or tether to the antenna.";
        }
    }
}
