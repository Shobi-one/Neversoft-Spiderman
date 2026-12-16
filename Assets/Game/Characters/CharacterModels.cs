using System.Collections.Generic;
using UnityEngine;
using S = Nightline.Characters.Swatch;

namespace Nightline.Characters
{
    internal sealed class CharacterModel
    {
        public readonly Mesh[] Parts = new Mesh[(int)Joint.Count];   // null where a joint has no geometry
        public readonly Mesh[] Ropes = new Mesh[(int)Joint.Count];   // shown only while tied
    }

    /// <summary>Procedural meshes for each look, built once and shared between instances.</summary>
    internal static class CharacterModels
    {
        public const int ThugVariants = 4;

        static readonly Dictionary<int, CharacterModel> cache = new Dictionary<int, CharacterModel>();

        public static CharacterModel Get(CharacterKind kind, int variant)
        {
            int key = (int)kind * 16 + variant;
            if (cache.TryGetValue(key, out var model) && model.Parts[0] != null) return model;

            var parts = NewParts();
            var ropes = NewParts();
            switch (kind)
            {
                case CharacterKind.Hero: Kestrel(parts); break;
                case CharacterKind.Thug: Thug(parts, variant); break;
                default: Engineer(parts); Ropes(ropes); break;
            }

            model = new CharacterModel();
            for (int i = 0; i < parts.Length; i++)
            {
                if (!parts[i].IsEmpty) model.Parts[i] = parts[i].Build(kind + "_" + (Joint)i);
                if (!ropes[i].IsEmpty) model.Ropes[i] = ropes[i].Build("Rope_" + (Joint)i);
            }
            cache[key] = model;
            return model;
        }

        static LowPoly[] NewParts()
        {
            var parts = new LowPoly[(int)Joint.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = new LowPoly();
            return parts;
        }

        static Ring R(float y, float w, float d, float z = 0f, float x = 0f) => new Ring(y, w, d, z, x);

        // ---------------------------------------------------------------- shared anatomy

        static void Body(LowPoly[] p, S torso, S sleeve, S forearm, S hands, S legs, S boots, float bulk)
        {
            p[(int)Joint.Hips].Loft(legs, 8, R(-0.09f, 0.14f * bulk, 0.095f * bulk), R(0.09f, 0.155f * bulk, 0.11f * bulk));
            p[(int)Joint.Spine].Loft(torso, 8, R(-0.02f, 0.16f * bulk, 0.115f * bulk), R(0.2f, 0.17f * bulk, 0.12f * bulk));
            p[(int)Joint.Chest].Loft(torso, 8, R(0f, 0.17f * bulk, 0.12f * bulk), R(0.17f, 0.215f * bulk, 0.14f * bulk),
                R(0.29f, 0.19f * bulk, 0.105f * bulk), R(0.33f, 0.08f, 0.07f));

            foreach (var j in new[] { Joint.ShoulderL, Joint.ShoulderR })
                p[(int)j].Loft(sleeve, 6, R(0.06f, 0.05f * bulk, 0.055f * bulk), R(0f, 0.078f * bulk, 0.078f * bulk),
                    R(-0.3f, 0.053f * bulk, 0.055f * bulk));
            foreach (var j in new[] { Joint.ElbowL, Joint.ElbowR })
            {
                p[(int)j].Loft(forearm, 6, R(0.02f, 0.056f * bulk, 0.058f * bulk), R(-0.25f, 0.044f, 0.044f));
                p[(int)j].Loft(hands, 4, R(-0.25f, 0.03f, 0.038f), R(-0.31f, 0.042f, 0.05f, 0.005f), R(-0.37f, 0.03f, 0.04f, 0.01f));
            }
            foreach (var j in new[] { Joint.HipL, Joint.HipR })
                p[(int)j].Loft(legs, 6, R(0.03f, 0.082f * bulk, 0.09f * bulk), R(-0.44f, 0.062f * bulk, 0.066f * bulk));
            foreach (var j in new[] { Joint.KneeL, Joint.KneeR })
            {
                p[(int)j].Loft(legs, 6, R(0.02f, 0.064f * bulk, 0.068f * bulk), R(-0.22f, 0.062f * bulk, 0.068f * bulk, -0.01f));
                p[(int)j].Loft(boots, 6, R(-0.2f, 0.07f, 0.076f, -0.008f), R(-0.43f, 0.056f, 0.062f));
            }
            foreach (var j in new[] { Joint.AnkleL, Joint.AnkleR })
            {
                p[(int)j].Loft(boots, 4, R(-0.09f, 0.065f, 0.12f, 0.05f), R(-0.04f, 0.06f, 0.11f, 0.045f), R(0.02f, 0.052f, 0.062f));
                p[(int)j].Box(S.Black, 0f, -0.08f, 0.05f, 0.138f, 0.022f, 0.25f);
            }
        }

        static void Head(LowPoly head, S skin)
        {
            head.Loft(skin, 6, R(-0.02f, 0.052f, 0.052f), R(0.07f, 0.048f, 0.048f));
            head.Loft(skin, 6, R(0.045f, 0.055f, 0.065f, 0.025f), R(0.1f, 0.092f, 0.098f, 0.008f),
                R(0.21f, 0.1f, 0.11f), R(0.275f, 0.06f, 0.07f, -0.005f));
            head.Box(skin, 0f, 0.13f, 0.112f, 0.03f, 0.055f, 0.035f, -15f);
        }

        static void Eyes(LowPoly head)
        {
            foreach (float x in new[] { -0.038f, 0.038f })
                head.Box(S.Black, x, 0.165f, 0.109f, 0.03f, 0.016f, 0.012f);
        }

        // ---------------------------------------------------------------- Kestrel

        static void Kestrel(LowPoly[] p)
        {
            Body(p, S.Olive, S.Olive, S.OliveDark, S.Leather, S.Charcoal, S.Leather, 1f);

            var head = p[(int)Joint.Head];
            Head(head, S.Skin);
            // Open hood with a peaked brim; mouth and chin stay bare.
            head.Loft(S.Olive, 6, R(0.19f, 0.118f, 0.085f, -0.05f), R(0.28f, 0.11f, 0.118f, -0.012f), R(0.325f, 0.05f, 0.07f, -0.03f));
            head.Loft(S.Olive, 4, R(0.03f, 0.09f, 0.035f, -0.085f), R(0.2f, 0.118f, 0.06f, -0.072f));
            foreach (float side in new[] { -1f, 1f })
                head.Box(S.Olive, side * 0.11f, 0.15f, -0.005f, 0.025f, 0.2f, 0.15f, 0f, 0f, side * 6f);
            head.Box(S.OliveDark, 0f, 0.263f, 0.11f, 0.17f, 0.028f, 0.07f, 16f);
            // Amber visor: one narrow wraparound band.
            head.Box(S.Amber, 0f, 0.17f, 0.116f, 0.15f, 0.045f, 0.022f);
            foreach (float side in new[] { -1f, 1f })
                head.Box(S.Amber, side * 0.089f, 0.17f, 0.085f, 0.018f, 0.04f, 0.07f, 0f, side * 35f);

            var chest = p[(int)Joint.Chest];
            chest.Loft(S.Teal, 6, R(0.27f, 0.125f, 0.12f), R(0.34f, 0.1f, 0.1f), R(0.365f, 0.072f, 0.075f));   // scarf wrap
            chest.Box(S.Teal, 0.045f, 0.25f, 0.13f, 0.08f, 0.1f, 0.03f, -10f, 0f, 12f);
            chest.Box(S.Ochre, 0f, 0.085f, 0.138f, 0.028f, 0.19f, 0.016f, -8f);                            // zip
            chest.Box(S.Leather, -0.02f, 0.12f, 0.142f, 0.055f, 0.38f, 0.018f, -6f, 0f, -40f);             // satchel strap
            chest.Box(S.Leather, -0.02f, 0.12f, -0.142f, 0.055f, 0.38f, 0.018f, 6f, 0f, 40f);
            chest.Box(S.Metal, -0.055f, 0.16f, 0.152f, 0.05f, 0.04f, 0.014f, -6f, 0f, -40f);

            var spine = p[(int)Joint.Spine];
            spine.Box(S.Ochre, 0f, 0.015f, 0f, 0.345f, 0.04f, 0.255f);                                      // jacket hem band
            spine.Box(S.Leather, -0.12f, 0.02f, -0.16f, 0.2f, 0.17f, 0.11f, 0f, 12f, -10f);                 // courier satchel
            spine.Box(S.Ochre, -0.12f, 0.05f, -0.22f, 0.17f, 0.05f, 0.015f, 0f, 12f, -10f);

            var hips = p[(int)Joint.Hips];
            hips.Box(S.Black, 0f, 0.055f, 0f, 0.33f, 0.05f, 0.235f);
            hips.Box(S.Metal, 0f, 0.055f, 0.12f, 0.06f, 0.045f, 0.015f);
            p[(int)Joint.HipL].Box(S.OliveDark, -0.085f, -0.2f, 0f, 0.035f, 0.13f, 0.1f);                   // cargo pocket
            foreach (var j in new[] { Joint.KneeL, Joint.KneeR })
                p[(int)j].Box(S.Black, 0f, -0.02f, 0.068f, 0.1f, 0.11f, 0.03f);                             // knee pads
            foreach (var j in new[] { Joint.ShoulderL, Joint.ShoulderR })
                p[(int)j].Loft(S.Ochre, 6, R(-0.16f, 0.072f, 0.073f), R(-0.19f, 0.069f, 0.07f));

            // Tether gauntlet on the right forearm: housing, spool, glowing cell and launcher nozzle.
            var gauntlet = p[(int)Joint.ElbowR];
            gauntlet.Loft(S.Steel, 6, R(-0.06f, 0.066f, 0.068f), R(-0.25f, 0.058f, 0.058f));
            gauntlet.Loft(S.Metal, 8, R(-0.09f, 0.03f, 0.045f, 0f, 0.07f), R(-0.17f, 0.03f, 0.045f, 0f, 0.07f));
            gauntlet.Box(S.GlowTeal, 0.104f, -0.13f, 0f, 0.012f, 0.05f, 0.035f);
            gauntlet.Box(S.Metal, 0f, -0.23f, 0.072f, 0.04f, 0.11f, 0.035f);
            gauntlet.Box(S.GlowTeal, 0f, -0.29f, 0.074f, 0.022f, 0.016f, 0.022f);
            p[(int)Joint.ElbowL].Loft(S.Black, 6, R(-0.18f, 0.054f, 0.055f), R(-0.25f, 0.048f, 0.048f));

            p[(int)Joint.Scarf1].Loft(S.Teal, 4, R(0.02f, 0.055f, 0.014f), R(-0.25f, 0.07f, 0.01f));
            p[(int)Joint.Scarf2].Loft(S.TealDark, 4, R(0.01f, 0.07f, 0.01f), R(-0.22f, 0.05f, 0.008f));
        }

        // ---------------------------------------------------------------- Blackout Crew

        static void Thug(LowPoly[] p, int variant)
        {
            S[] jackets = { S.Slate, S.Purple, S.Moss, S.Rust };
            S[] trousers = { S.Charcoal, S.Black, S.Charcoal, S.Steel };
            S jacket = jackets[variant], legs = trousers[variant];
            S skin = (variant & 1) == 0 ? S.Skin : S.SkinDeep;

            Body(p, jacket, variant == 2 ? skin : jacket, skin, S.Black, legs, S.Boot, 1.12f);

            var head = p[(int)Joint.Head];
            Head(head, skin);
            Eyes(head);
            head.Box(S.Black, 0f, 0.195f, 0.108f, 0.13f, 0.02f, 0.018f);                                     // heavy brow
            head.Loft(S.Black, 6, R(0.04f, 0.066f, 0.075f, 0.03f), R(0.13f, 0.096f, 0.106f, 0.012f));         // dust mask
            head.Box(S.Grey, 0f, 0.09f, 0.125f, 0.05f, 0.045f, 0.03f);
            switch (variant)
            {
                case 0: // knit cap
                    head.Loft(S.Black, 6, R(0.2f, 0.11f, 0.12f), R(0.27f, 0.095f, 0.105f, -0.005f), R(0.31f, 0.045f, 0.05f, -0.015f));
                    break;
                case 1: // backwards cap
                    head.Loft(S.Charcoal, 6, R(0.215f, 0.108f, 0.118f), R(0.29f, 0.07f, 0.08f, -0.01f));
                    head.Box(S.Charcoal, 0f, 0.22f, -0.14f, 0.1f, 0.02f, 0.08f, -8f);
                    break;
                case 2: // mohawk and goggles
                    head.Box(S.Hazard, 0f, 0.3f, -0.01f, 0.035f, 0.07f, 0.17f);
                    head.Box(S.Black, 0f, 0.225f, 0f, 0.215f, 0.028f, 0.235f);
                    foreach (float x in new[] { -0.043f, 0.043f }) head.Box(S.Metal, x, 0.228f, 0.122f, 0.06f, 0.038f, 0.02f);
                    break;
                default: // work helmet with a lamp
                    head.Loft(S.Grey, 8, R(0.215f, 0.13f, 0.14f), R(0.235f, 0.112f, 0.122f), R(0.31f, 0.07f, 0.08f));
                    head.Box(S.GlowWhite, 0f, 0.245f, 0.128f, 0.04f, 0.028f, 0.014f);
                    break;
            }

            var chest = p[(int)Joint.Chest];
            chest.Box(S.Black, 0f, 0.14f, 0.15f, 0.26f, 0.17f, 0.04f, -6f);                                  // padded vest
            chest.Box(S.Black, 0f, 0.14f, -0.15f, 0.28f, 0.2f, 0.035f, 6f);
            chest.Box(S.Hazard, -0.03f, 0.16f, -0.172f, 0.12f, 0.03f, 0.012f, 6f);                            // crew mark: a broken bar
            chest.Box(S.Hazard, 0.08f, 0.16f, -0.172f, 0.04f, 0.03f, 0.012f, 6f);
            foreach (float x in new[] { -0.075f, 0.075f }) chest.Box(S.Charcoal, x, 0.1f, 0.18f, 0.07f, 0.08f, 0.035f, -6f);

            p[(int)Joint.Hips].Box(S.Leather, 0f, 0.055f, 0f, 0.37f, 0.055f, 0.27f);
            p[(int)Joint.ShoulderL].Loft(S.Hazard, 6, R(-0.11f, 0.084f, 0.084f), R(-0.16f, 0.078f, 0.079f)); // armband
        }

        // ---------------------------------------------------------------- radio engineer

        static void Engineer(LowPoly[] p)
        {
            Body(p, S.Mustard, S.Mustard, S.Cream, S.SkinDeep, S.Denim, S.Boot, 0.96f);

            var head = p[(int)Joint.Head];
            Head(head, S.SkinDeep);
            Eyes(head);
            head.Loft(S.Hair, 6, R(0.21f, 0.108f, 0.108f, -0.014f), R(0.285f, 0.085f, 0.095f, -0.008f), R(0.31f, 0.04f, 0.05f, -0.01f));
            head.Loft(S.Hair, 4, R(0.09f, 0.075f, 0.03f, -0.085f), R(0.22f, 0.103f, 0.045f, -0.08f));
            foreach (float x in new[] { -0.042f, 0.042f })                                                    // glasses
            {
                head.Box(S.Black, x, 0.183f, 0.118f, 0.058f, 0.007f, 0.008f);
                head.Box(S.Black, x, 0.147f, 0.118f, 0.058f, 0.007f, 0.008f);
                head.Box(S.Black, x * 1.66f, 0.165f, 0.117f, 0.007f, 0.04f, 0.008f);
            }
            head.Box(S.Black, 0f, 0.172f, 0.118f, 0.028f, 0.007f, 0.008f);
            foreach (float side in new[] { -1f, 1f })                                                         // headset
            {
                head.Box(S.Black, side * 0.118f, 0.165f, -0.005f, 0.035f, 0.085f, 0.075f);
                head.Box(S.Metal, side * 0.117f, 0.25f, -0.005f, 0.016f, 0.1f, 0.022f, 0f, 0f, side * 18f);
            }
            head.Box(S.Metal, 0f, 0.305f, -0.005f, 0.21f, 0.018f, 0.022f);
            head.Box(S.Black, -0.112f, 0.11f, 0.055f, 0.012f, 0.012f, 0.13f, 24f);                             // boom mic
            head.Box(S.GlowTeal, -0.09f, 0.082f, 0.122f, 0.028f, 0.018f, 0.018f);

            var chest = p[(int)Joint.Chest];
            chest.Box(S.Cream, 0f, 0.2f, 0.135f, 0.09f, 0.2f, 0.012f, -10f);                                  // shirt
            chest.Box(S.Black, -0.1f, 0.14f, 0.145f, 0.07f, 0.12f, 0.04f, -6f);                               // handheld radio
            chest.Box(S.Metal, -0.12f, 0.24f, 0.14f, 0.012f, 0.09f, 0.012f);
            chest.Box(S.GlowTeal, -0.1f, 0.17f, 0.168f, 0.03f, 0.02f, 0.008f, -6f);
            chest.Box(S.Hazard, 0f, 0.08f, -0.133f, 0.3f, 0.04f, 0.012f, -6f);                                // reflective stripe

            var hips = p[(int)Joint.Hips];
            hips.Box(S.Leather, 0f, 0.055f, 0f, 0.32f, 0.05f, 0.235f);                                        // tool belt
            hips.Box(S.Leather, 0.165f, -0.01f, 0.02f, 0.05f, 0.11f, 0.09f);
            hips.Box(S.Metal, 0.17f, 0.075f, 0.02f, 0.02f, 0.08f, 0.02f);
        }

        static void Ropes(LowPoly[] p)
        {
            p[(int)Joint.Chest].Loft(S.Rope, 8, R(0.02f, 0.19f, 0.135f), R(0.06f, 0.2f, 0.14f));
            p[(int)Joint.Spine].Loft(S.Rope, 8, R(0.12f, 0.175f, 0.125f), R(0.16f, 0.177f, 0.127f));
            foreach (var j in new[] { Joint.ElbowL, Joint.ElbowR })
                p[(int)j].Loft(S.Rope, 6, R(-0.2f, 0.056f, 0.056f), R(-0.25f, 0.054f, 0.054f));
            foreach (var j in new[] { Joint.KneeL, Joint.KneeR })
                p[(int)j].Loft(S.Rope, 6, R(-0.33f, 0.073f, 0.079f), R(-0.38f, 0.071f, 0.077f));
        }
    }
}
