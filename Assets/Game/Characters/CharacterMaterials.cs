using UnityEngine;

namespace Nightline.Characters
{
    /// <summary>One lit and one unlit (glow) material shared by every character.</summary>
    internal static class CharacterMaterials
    {
        // Same order as Swatch.
        static readonly uint[] Colours =
        {
            0xC99372, 0x8A5A41, 0x2B1D16, 0x17191D, 0x34302F, 0x3A3F4A, 0x56606E, 0x6B7248, 0x474D33, 0xD39A32,
            0x1FA79A, 0x136B66, 0x7A5233, 0x9AA3AB, 0x5B3F73, 0x4E6049, 0x8C4B2F, 0x3F5568, 0x80807C, 0xC9A227,
            0xD8D0BC, 0x3D5478, 0xB89B6A, 0xE0C21C, 0xFFB52E, 0x4DF5E0, 0xF2F6FF,
        };

        static Material[] shared;

        public static Material[] Shared
        {
            get
            {
                if (shared != null && shared[0] != null && shared[1] != null) return shared;

                var palette = new Texture2D((int)Swatch.Count, 1, TextureFormat.RGBA32, false)
                {
                    name = "CharacterPalette",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontUnloadUnusedAsset,
                };
                for (int i = 0; i < (int)Swatch.Count; i++)
                {
                    uint c = Colours[i];
                    palette.SetPixel(i, 0, new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255));
                }
                palette.Apply();

                shared = new[]
                {
                    Create("CharacterLit", palette, "Universal Render Pipeline/Lit"),
                    Create("CharacterGlow", palette, "Universal Render Pipeline/Unlit"),
                };
                return shared;
            }
        }

        static Material Create(string name, Texture2D palette, string preferred)
        {
            Shader shader = Shader.Find(preferred);
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var material = new Material(shader) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", palette);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", palette);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.08f);
            return material;
        }
    }
}
