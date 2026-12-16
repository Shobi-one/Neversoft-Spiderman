using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nightline.Level
{
    public static class SceneSetup
    {
        const string ScenePath = "Assets/Game/Scenes/Level01.unity";

        [MenuItem("Nightline/Create Level 1")]
        public static void CreateLevel01()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Fog must be on in the saved scene, or builds strip the fog shader variants.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0055f;
            RenderSettings.fogColor = new Color(0.035f, 0.055f, 0.10f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.25f, 0.38f);
            RenderSettings.skybox = null;

            // These materials are saved inside the scene, which keeps their shaders in player builds.
            var lit = Template("Universal Render Pipeline/Lit", "Level Lit");
            var glow = Template("Universal Render Pipeline/Lit", "Level Glow");
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            glow.SetColor("_EmissionColor", Color.white);
            // A placeholder map keeps the emission-map variant too.
            glow.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            var unlit = Template("Universal Render Pipeline/Unlit", "Level Unlit");

            new GameObject("LevelBuilder").AddComponent<LevelBuilder>().SetTemplates(lit, glow, unlit);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save " + ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Nightline: created " + ScenePath);
        }

        static Material Template(string shaderName, string name)
        {
            var shader = Shader.Find(shaderName);
            if (!shader) throw new System.InvalidOperationException("Missing shader " + shaderName);
            return new Material(shader) { name = name };
        }
    }
}
