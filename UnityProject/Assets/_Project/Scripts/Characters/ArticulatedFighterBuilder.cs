using System.Collections.Generic;
using UnityEngine;
using Fighter.Animation;

namespace Fighter.Characters
{
    public struct FighterPalettePreset
    {
        public int Id;
        public string DisplayName;
        public string Archetype;
        public string Tagline;
        public SignaturePropKind Prop;
        public ArchetypeStats Stats;
        public Color Primary;
        public Color Secondary;
        public Color Accent;
        public Color Rim;
        public Color Skin;
        public Color Hair;
        public float Scale;
        public float Bulk;
        public string[] Assists;
        public string[] Quotes;
    }

    /// <summary>
    /// Builds expressive multi-part articulated 3D comic-book character rigs (pelvis, torso, chest,
    /// head, arms, forearms, fists, legs, boots + signature props & ribbon trails) with URP Toon/Rim shading.
    /// </summary>
    public static class ArticulatedFighterBuilder
    {
        public static readonly FighterPalettePreset[] Presets =
        {
            new FighterPalettePreset
            {
                Id = 0, DisplayName = "THE MOGUL", Archetype = "HEAVY ZONER / BRUISER",
                Tagline = "Gold-plated Executive Order shockwaves, Yuge Wall barrier & Golden Tower Slam.",
                Prop = SignaturePropKind.ExecutiveTieAndHair,
                Stats = new ArchetypeStats { Power = 9, Speed = 5, Range = 9, Defense = 9, Chaos = 10 },
                Primary = new Color(0.11f, 0.19f, 0.40f), Secondary = new Color(0.88f, 0.12f, 0.16f),
                Accent = new Color(1.00f, 0.80f, 0.16f), Rim = new Color(1.00f, 0.84f, 0.24f),
                Skin = new Color(0.96f, 0.68f, 0.46f), Hair = new Color(0.98f, 0.84f, 0.28f),
                Scale = 1.07f, Bulk = 1.16f,
                Assists = new[] { "Executive Order (Projectile)", "Yuge Wall (Anti-Air Barrier)", "You're Fired! (Wall Bounce)" },
                Quotes = new[] { "\"Tremendous 3v3 combo! The biggest, most golden combo in arcade history!\"", "\"You're FIRED from the Global Summit! Build that Guard Gauge higher!\"" }
            },
            new FighterPalettePreset
            {
                Id = 1, DisplayName = "THE BEAR TACTICIAN", Archetype = "GRAPPLER / COUNTER-STRIKER",
                Tagline = "Armored Siberian Rush, Judo Ippon Throws & Ice-Breaker Ground Pound.",
                Prop = SignaturePropKind.JudoBeltAndWraps,
                Stats = new ArchetypeStats { Power = 9, Speed = 7, Range = 6, Defense = 9, Chaos = 7 },
                Primary = new Color(0.93f, 0.94f, 0.97f), Secondary = new Color(0.82f, 0.14f, 0.18f),
                Accent = new Color(0.12f, 0.14f, 0.18f), Rim = new Color(0.24f, 0.88f, 1.00f),
                Skin = new Color(0.94f, 0.74f, 0.60f), Hair = new Color(0.68f, 0.58f, 0.44f),
                Scale = 1.03f, Bulk = 1.10f,
                Assists = new[] { "Kodiak Wave (Lockdown)", "Frost Counter DP (Anti-Air)", "Ippon Judo Rush (Ground Bounce)" },
                Quotes = new[] { "\"Tactical discipline. Three enter the arena, only one strategy remains.\"", "\"Your defense cracked faster than Siberian ice.\"" }
            },
            new FighterPalettePreset
            {
                Id = 2, DisplayName = "THE IRON HAWK", Archetype = "TACTICAL ZONER / COUNTER",
                Tagline = "Cyan holographic intercept waves, Sky Shield anti-air & Iron Dome Overdrive.",
                Prop = SignaturePropKind.ExecutiveTieAndHair,
                Stats = new ArchetypeStats { Power = 8, Speed = 7, Range = 9, Defense = 9, Chaos = 7 },
                Primary = new Color(0.10f, 0.16f, 0.30f), Secondary = new Color(0.24f, 0.78f, 1.00f),
                Accent = new Color(0.88f, 0.92f, 0.98f), Rim = new Color(0.26f, 0.86f, 1.00f),
                Skin = new Color(0.93f, 0.75f, 0.62f), Hair = new Color(0.84f, 0.86f, 0.90f),
                Scale = 1.02f, Bulk = 1.02f,
                Assists = new[] { "Holo Intercept (Fast Beam)", "Sky Shield DP (Anti-Air)", "Hawk Blitz (Counter)" },
                Quotes = new[] { "\"Every approach intercepted with zero wasted frames.\"", "\"Tactical defense wins the 3v3 long game.\"" }
            },
            new FighterPalettePreset
            {
                Id = 3, DisplayName = "LA DOCTORA", Archetype = "TECHNICAL MID-RANGE / ENERGY",
                Tagline = "Solar spinning kicks, crimson-emerald scientific waves & Supernova Equation.",
                Prop = SignaturePropKind.StarMicAndCrown,
                Stats = new ArchetypeStats { Power = 7, Speed = 9, Range = 8, Defense = 7, Chaos = 8 },
                Primary = new Color(0.56f, 0.12f, 0.22f), Secondary = new Color(0.14f, 0.86f, 0.56f),
                Accent = new Color(0.96f, 0.78f, 0.24f), Rim = new Color(0.94f, 0.26f, 0.44f),
                Skin = new Color(0.88f, 0.68f, 0.54f), Hair = new Color(0.12f, 0.10f, 0.10f),
                Scale = 0.96f, Bulk = 0.88f,
                Assists = new[] { "Photon Wave (Projectile)", "Lab Spark DP (Anti-Air)", "Metro Dash (Extension)" },
                Quotes = new[] { "\"Calculated spacing, clean frame advantage, flawless result!\"", "\"Science and timing beat raw button mashing.\"" }
            },
            new FighterPalettePreset
            {
                Id = 4, DisplayName = "EL COMANDANTE", Archetype = "HEAVY GRAPPLER / POWERHOUSE",
                Tagline = "Armored double-fist lariats, crimson seismic shockwaves & Earthquake Slam.",
                Prop = SignaturePropKind.JudoBeltAndWraps,
                Stats = new ArchetypeStats { Power = 10, Speed = 5, Range = 7, Defense = 10, Chaos = 9 },
                Primary = new Color(0.82f, 0.14f, 0.18f), Secondary = new Color(0.98f, 0.82f, 0.16f),
                Accent = new Color(0.14f, 0.36f, 0.84f), Rim = new Color(1.00f, 0.56f, 0.18f),
                Skin = new Color(0.86f, 0.65f, 0.50f), Hair = new Color(0.12f, 0.10f, 0.10f),
                Scale = 1.09f, Bulk = 1.22f,
                Assists = new[] { "Crimson Shock (Lockdown)", "Iron Guard AA (Armored)", "Bolivar Rush (Wall Bounce)" },
                Quotes = new[] { "\"Feel the seismic power of a true heavyweight anchor!\"", "\"No defense survives that double lariat!\"" }
            },
            new FighterPalettePreset
            {
                Id = 5, DisplayName = "THE CHAINSAW", Archetype = "HYPER RUSHDOWN / BERSERKER",
                Tagline = "Blazing speed, electric flying kicks & AFUERA!! Maximum Cut.",
                Prop = SignaturePropKind.PlasmaKatanaAndVisor,
                Stats = new ArchetypeStats { Power = 9, Speed = 10, Range = 7, Defense = 5, Chaos = 10 },
                Primary = new Color(0.12f, 0.12f, 0.16f), Secondary = new Color(1.00f, 0.86f, 0.16f),
                Accent = new Color(0.68f, 0.28f, 0.96f), Rim = new Color(1.00f, 0.88f, 0.22f),
                Skin = new Color(0.93f, 0.74f, 0.60f), Hair = new Color(0.24f, 0.16f, 0.10f),
                Scale = 0.99f, Bulk = 0.94f,
                Assists = new[] { "Afuera Wave (Fast Proj)", "Liberty Spark DP (Anti-Air)", "Chainsaw Rush (Blitz)" },
                Quotes = new[] { "\"AFUERA!! That entire health bar just got cut in half!\"", "\"Maximum speed, zero brakes, pure combo chaos!\"" }
            },
            new FighterPalettePreset
            {
                Id = 6, DisplayName = "THE ETERNAL QUEEN", Archetype = "ROYAL HANDBAG / SPEED TRICKSTER",
                Tagline = "Lightning royal handbag swings, Crown Decree beams & God Save The Combo!!",
                Prop = SignaturePropKind.RoyalCrownAndScepter,
                Stats = new ArchetypeStats { Power = 8, Speed = 9, Range = 8, Defense = 9, Chaos = 9 },
                Primary = new Color(0.16f, 0.42f, 0.88f), Secondary = new Color(1.00f, 0.84f, 0.20f),
                Accent = new Color(0.96f, 0.96f, 0.98f), Rim = new Color(0.32f, 0.74f, 1.00f),
                Skin = new Color(0.95f, 0.78f, 0.68f), Hair = new Color(0.90f, 0.92f, 0.95f),
                Scale = 0.95f, Bulk = 0.90f,
                Assists = new[] { "Crown Decree Beam (Proj)", "Buckingham Guard DP (Anti-Air)", "Corgi Blitz Rush (Mixup)" },
                Quotes = new[] { "\"One is most amused by your attempt to block that handbag!\"", "\"Seventy years of reign, zero frames dropped!\"" }
            },
            new FighterPalettePreset
            {
                Id = 7, DisplayName = "KING CHARLES", Archetype = "ROYAL SCEPTER / FOOTSIES MASTER",
                Tagline = "Sweeping crimson-gold scepter slashes, Coronation Upper & Imperial Coronation.",
                Prop = SignaturePropKind.RoyalCrownAndScepter,
                Stats = new ArchetypeStats { Power = 8, Speed = 7, Range = 10, Defense = 8, Chaos = 7 },
                Primary = new Color(0.76f, 0.12f, 0.18f), Secondary = new Color(1.00f, 0.80f, 0.18f),
                Accent = new Color(0.16f, 0.36f, 0.78f), Rim = new Color(1.00f, 0.74f, 0.22f),
                Skin = new Color(0.94f, 0.76f, 0.66f), Hair = new Color(0.86f, 0.86f, 0.90f),
                Scale = 1.03f, Bulk = 0.98f,
                Assists = new[] { "Royal Crest Wave (Mid Proj)", "Crown Guard DP (Anti-Air)", "Cavalry Lunge (Extension)" },
                Quotes = new[] { "\"By Royal Decree, superior neutral spacing always triumphs!\"", "\"Mind the golden scepter — magnificent reach, wouldn't you say?\"" }
            },
            new FighterPalettePreset
            {
                Id = 8, DisplayName = "THE DEFENDER", Archetype = "RESILIENT BRAWLER / COUNTER",
                Tagline = "Unbreakable stamina, radiant blue-gold shield counters & Aegis Counterstorm.",
                Prop = SignaturePropKind.JudoBeltAndWraps,
                Stats = new ArchetypeStats { Power = 8, Speed = 8, Range = 7, Defense = 10, Chaos = 7 },
                Primary = new Color(0.30f, 0.36f, 0.20f), Secondary = new Color(0.18f, 0.56f, 0.98f),
                Accent = new Color(1.00f, 0.84f, 0.18f), Rim = new Color(0.28f, 0.72f, 1.00f),
                Skin = new Color(0.92f, 0.74f, 0.60f), Hair = new Color(0.18f, 0.14f, 0.10f),
                Scale = 1.00f, Bulk = 1.04f,
                Assists = new[] { "Trident Wave (Projectile)", "Bastion Counter DP (Invuln)", "Resolve Charge (Bounce)" },
                Quotes = new[] { "\"Standing strong on every single frame — never back down!\"", "\"Solid defense turns every clash into a comeback!\"" }
            },
            new FighterPalettePreset
            {
                Id = 9, DisplayName = "THE CHANCELLOR", Archetype = "LONG-RANGE PRECISION STRIKER",
                Tagline = "Commanding tall reach, amber-gold vector waves & Federal Overdrive.",
                Prop = SignaturePropKind.RoyalCrownAndScepter,
                Stats = new ArchetypeStats { Power = 8, Speed = 7, Range = 10, Defense = 8, Chaos = 6 },
                Primary = new Color(0.22f, 0.23f, 0.26f), Secondary = new Color(0.94f, 0.68f, 0.14f),
                Accent = new Color(0.82f, 0.16f, 0.18f), Rim = new Color(1.00f, 0.76f, 0.20f),
                Skin = new Color(0.94f, 0.78f, 0.66f), Hair = new Color(0.76f, 0.78f, 0.82f),
                Scale = 1.07f, Bulk = 0.95f,
                Assists = new[] { "Amber Vector (Long Beam)", "Order Counter DP (Anti-Air)", "Autobahn Lunge (Poker)" },
                Quotes = new[] { "\"Precision footwork and superior reach always prevail.\"", "\"Order restored across all three rounds.\"" }
            },
            new FighterPalettePreset
            {
                Id = 10, DisplayName = "LE STRATEGE", Archetype = "AGILE SAVATE / SPEED MIXUP",
                Tagline = "Acrobatic French Savate kicks, swift blink mixups & Grande Finale Savate.",
                Prop = SignaturePropKind.ExecutiveTieAndHair,
                Stats = new ArchetypeStats { Power = 7, Speed = 10, Range = 8, Defense = 6, Chaos = 9 },
                Primary = new Color(0.10f, 0.20f, 0.46f), Secondary = new Color(0.96f, 0.96f, 0.98f),
                Accent = new Color(0.90f, 0.16f, 0.24f), Rim = new Color(0.32f, 0.62f, 1.00f),
                Skin = new Color(0.94f, 0.76f, 0.64f), Hair = new Color(0.32f, 0.22f, 0.14f),
                Scale = 1.00f, Bulk = 0.90f,
                Assists = new[] { "Foil Thrust (Fast Poke)", "Parry Salute DP (Anti-Air)", "Champs Blitz (Crossup)" },
                Quotes = new[] { "\"Elegance, speed, and flawless Savate mixups!\"", "\"En garde — you never read the left-right crossup!\"" }
            },
            new FighterPalettePreset
            {
                Id = 11, DisplayName = "THE SUPREME MARSHAL", Archetype = "HEAVY ARTILLERY / ZONER",
                Tagline = "Armored Red Button rushes, Ballistic shockwaves & Orbital Missile Salvo.",
                Prop = SignaturePropKind.RoyalCrownAndScepter,
                Stats = new ArchetypeStats { Power = 10, Speed = 5, Range = 10, Defense = 9, Chaos = 10 },
                Primary = new Color(0.14f, 0.14f, 0.16f), Secondary = new Color(0.92f, 0.14f, 0.18f),
                Accent = new Color(1.00f, 0.80f, 0.18f), Rim = new Color(1.00f, 0.24f, 0.26f),
                Skin = new Color(0.94f, 0.78f, 0.64f), Hair = new Color(0.08f, 0.08f, 0.10f),
                Scale = 1.04f, Bulk = 1.20f,
                Assists = new[] { "Ballistic Wave (Full-Screen)", "Silo Shield DP (Anti-Air)", "Red Button Rush (Armored)" },
                Quotes = new[] { "\"Maximum launch trajectory — whole screen covered in fireworks!\"", "\"Nobody out-zones the Orbital Missile Salvo!\"" }
            },
            new FighterPalettePreset
            {
                Id = 12, DisplayName = "THE JADE DRAGON", Archetype = "CONTROL MASTER / COUNTER",
                Tagline = "Disciplined Jade Palm pokes, Great Wall counters & Golden Dragon Ascension.",
                Prop = SignaturePropKind.ExecutiveTieAndHair,
                Stats = new ArchetypeStats { Power = 9, Speed = 7, Range = 9, Defense = 10, Chaos = 7 },
                Primary = new Color(0.14f, 0.16f, 0.20f), Secondary = new Color(0.14f, 0.84f, 0.58f),
                Accent = new Color(1.00f, 0.82f, 0.20f), Rim = new Color(0.18f, 0.94f, 0.66f),
                Skin = new Color(0.93f, 0.77f, 0.62f), Hair = new Color(0.10f, 0.10f, 0.12f),
                Scale = 1.04f, Bulk = 1.06f,
                Assists = new[] { "Dragon Pulse (Jade Wave)", "Great Wall DP (Invuln Counter)", "Imperial Rush (Lockdown)" },
                Quotes = new[] { "\"Patience, balance, and an impenetrable Great Wall defense.\"", "\"A five-year combo plan executed to perfection.\"" }
            }
        };

        public static FighterPalettePreset GetPreset(int charId) =>
            Presets[Mathf.Clamp(charId, 0, Presets.Length - 1)];

        public static Material CreateToonMaterial(Color baseCol, Color rimCol, float rimIntensity = 1.35f, Color emission = default)
        {
            Shader sh = Shader.Find("ClashOfPowers/ArcadeToonRim");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");

            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", baseCol * 0.42f);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", rimCol);
            if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", rimIntensity);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            return mat;
        }

        public static FighterAnimationController BuildArticulatedRig(int charId, Transform parent, int paletteVariant = 0)
        {
            var p = GetPreset(charId);
            Color hueShift = paletteVariant == 0 ? Color.white : Color.HSVToRGB((paletteVariant * 0.17f) % 1f, 0.35f, 1f);
            Color primary = Color.Lerp(p.Primary, p.Primary * hueShift, paletteVariant == 0 ? 0f : 0.65f);
            Color secondary = p.Secondary;
            Color accent = p.Accent;

            var matPrimary = CreateToonMaterial(primary, p.Rim, 1.35f);
            var matSecondary = CreateToonMaterial(secondary, p.Rim, 1.55f);
            var matAccent = CreateToonMaterial(accent, p.Rim, 1.75f, accent * 0.18f);
            var matSkin = CreateToonMaterial(p.Skin, p.Rim, 1.15f);
            var matHair = CreateToonMaterial(p.Hair, p.Rim, 1.4f);
            var matDark = CreateToonMaterial(new Color(0.08f, 0.09f, 0.13f), p.Rim, 1.0f);

            var root = new GameObject($"Fighter3D_{p.DisplayName.Replace(" ", "")}");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * p.Scale;

            var anim = root.AddComponent<FighterAnimationController>();
            anim.CharacterId = charId;
            anim.AccentColor = p.Rim;

            var allRenderers = new List<Renderer>();

            // Articulated skeleton hierarchy (feet at Y=0, head around Y=2.25)
            Transform pelvis = CreatePivot(root.transform, "Pelvis", new Vector3(0f, 1.02f, 0f));
            AddPart(pelvis, "PelvisMesh", PrimitiveType.Cube, Vector3.zero, new Vector3(0.46f * p.Bulk, 0.24f, 0.30f), matPrimary, allRenderers);

            Transform torso = CreatePivot(pelvis, "Torso", new Vector3(0f, 0.12f, 0f));
            AddPart(torso, "ChestMesh", PrimitiveType.Cube, new Vector3(0f, 0.34f, 0f), new Vector3(0.62f * p.Bulk, 0.64f, 0.36f), matPrimary, allRenderers);
            AddPart(torso, "CollarAccent", PrimitiveType.Cube, new Vector3(0f, 0.60f, 0.16f), new Vector3(0.28f * p.Bulk, 0.18f, 0.10f), matSecondary, allRenderers);

            Transform head = CreatePivot(torso, "Head", new Vector3(0f, 0.72f, 0f));
            AddPart(head, "Cranium", PrimitiveType.Sphere, new Vector3(0f, 0.22f, 0f), new Vector3(0.42f, 0.46f, 0.42f), matSkin, allRenderers);
            AddPart(head, "EyeL", PrimitiveType.Cube, new Vector3(-0.08f, 0.25f, 0.19f), new Vector3(0.08f, 0.05f, 0.05f), matDark, allRenderers);
            AddPart(head, "EyeR", PrimitiveType.Cube, new Vector3(0.08f, 0.25f, 0.19f), new Vector3(0.08f, 0.05f, 0.05f), matDark, allRenderers);

            // Arms (Left = Front/Lead, Right = Rear/Power)
            float shX = 0.42f * p.Bulk;
            Transform shL = CreatePivot(torso, "ShoulderL", new Vector3(-shX, 0.56f, 0f));
            AddPart(shL, "UpperArmL", PrimitiveType.Capsule, new Vector3(0f, -0.18f, 0f), new Vector3(0.20f, 0.22f, 0.20f), p.Prop == SignaturePropKind.JudoBeltAndWraps ? matSkin : matPrimary, allRenderers);
            Transform armL = CreatePivot(shL, "ForearmL", new Vector3(0f, -0.36f, 0f));
            AddPart(armL, "LowerArmL", PrimitiveType.Capsule, new Vector3(0f, -0.16f, 0f), new Vector3(0.18f, 0.20f, 0.18f), p.Prop == SignaturePropKind.JudoBeltAndWraps ? matSkin : matPrimary, allRenderers);
            Transform fistL = CreatePivot(armL, "FistL", new Vector3(0f, -0.34f, 0f));
            AddPart(fistL, "HandMeshL", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), p.Prop == SignaturePropKind.JudoBeltAndWraps ? matAccent : matSkin, allRenderers);

            Transform shR = CreatePivot(torso, "ShoulderR", new Vector3(shX, 0.56f, 0f));
            AddPart(shR, "UpperArmR", PrimitiveType.Capsule, new Vector3(0f, -0.18f, 0f), new Vector3(0.20f, 0.22f, 0.20f), p.Prop == SignaturePropKind.JudoBeltAndWraps ? matSkin : matPrimary, allRenderers);
            Transform armR = CreatePivot(shR, "ForearmR", new Vector3(0f, -0.36f, 0f));
            AddPart(armR, "LowerArmR", PrimitiveType.Capsule, new Vector3(0f, -0.16f, 0f), new Vector3(0.18f, 0.20f, 0.18f), p.Prop == SignaturePropKind.JudoBeltAndWraps ? matSkin : matPrimary, allRenderers);
            Transform fistR = CreatePivot(armR, "FistR", new Vector3(0f, -0.34f, 0f));
            AddPart(fistR, "HandMeshR", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.23f, 0.23f, 0.23f), p.Prop == SignaturePropKind.JudoBeltAndWraps ? matAccent : matSkin, allRenderers);

            // Legs & Boots
            Transform legL = CreatePivot(pelvis, "LegL", new Vector3(-0.18f * p.Bulk, -0.08f, 0f));
            AddPart(legL, "ThighL", PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f), new Vector3(0.24f, 0.28f, 0.24f), matPrimary, allRenderers);
            Transform shinL = CreatePivot(legL, "ShinL", new Vector3(0f, -0.48f, 0f));
            AddPart(shinL, "CalfL", PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.21f, 0.26f, 0.21f), matPrimary, allRenderers);
            AddPart(shinL, "BootL", PrimitiveType.Cube, new Vector3(0f, -0.44f, 0.08f), new Vector3(0.22f, 0.14f, 0.36f), matDark, allRenderers);

            Transform legR = CreatePivot(pelvis, "LegR", new Vector3(0.18f * p.Bulk, -0.08f, 0f));
            AddPart(legR, "ThighR", PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f), new Vector3(0.24f, 0.28f, 0.24f), matPrimary, allRenderers);
            Transform shinR = CreatePivot(legR, "ShinR", new Vector3(0f, -0.48f, 0f));
            AddPart(shinR, "CalfR", PrimitiveType.Capsule, new Vector3(0f, -0.22f, 0f), new Vector3(0.21f, 0.26f, 0.21f), matPrimary, allRenderers);
            AddPart(shinR, "BootR", PrimitiveType.Cube, new Vector3(0f, -0.44f, 0.08f), new Vector3(0.22f, 0.14f, 0.36f), matDark, allRenderers);

            // Signature Character Props / Accessories (instant silhouette readability!)
            Transform propPivot = BuildSignatureProp(p.Prop, torso, head, fistR, matPrimary, matSecondary, matAccent, matHair, matDark, allRenderers);

            // Ribbon Motion Trails on Lead & Power Fists
            TrailRenderer trailL = AttachTrail(fistL.gameObject, p.Rim);
            TrailRenderer trailR = AttachTrail(fistR.gameObject, p.Secondary);

            anim.BindRig(pelvis, torso, head, shL, armL, shR, armR, legL, shinL, legR, shinR, propPivot, trailL, trailR, allRenderers.ToArray());
            return anim;
        }

        private static Transform BuildSignatureProp(
            SignaturePropKind kind, Transform torso, Transform head, Transform fistR,
            Material matPri, Material matSec, Material matAcc, Material matHair, Material matDark, List<Renderer> list)
        {
            Transform prop = CreatePivot(torso, "SignatureProp", Vector3.zero);
            switch (kind)
            {
                case SignaturePropKind.ExecutiveTieAndHair:
                    // Swept golden pomp hair + iconic oversized red tie + gold belt buckle
                    AddPart(head, "SweptGoldHair", PrimitiveType.Cube, new Vector3(0f, 0.44f, 0.08f), new Vector3(0.48f, 0.18f, 0.56f), matHair, list);
                    AddPart(head, "GoldWaveFront", PrimitiveType.Cube, new Vector3(0f, 0.48f, 0.34f), new Vector3(0.36f, 0.12f, 0.24f), matHair, list);
                    prop.localPosition = new Vector3(0f, 0.50f, 0.22f);
                    AddPart(prop, "RedPowerTie", PrimitiveType.Cube, new Vector3(0f, -0.32f, 0f), new Vector3(0.14f, 0.66f, 0.05f), matSec, list);
                    AddPart(torso, "GoldCuff", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.20f), new Vector3(0.16f, 0.10f, 0.06f), matAcc, list);
                    break;

                case SignaturePropKind.JudoBeltAndWraps:
                    // Black belt + hanging knot tails + crimson gi lapel trim
                    AddPart(head, "ShortHair", PrimitiveType.Sphere, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.40f, 0.22f, 0.40f), matHair, list);
                    AddPart(torso, "BlackBelt", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(0.68f, 0.12f, 0.42f), matDark, list);
                    prop.localPosition = new Vector3(0f, 0.02f, 0.22f);
                    AddPart(prop, "BeltTailL", PrimitiveType.Cube, new Vector3(-0.08f, -0.22f, 0f), new Vector3(0.08f, 0.40f, 0.05f), matDark, list);
                    AddPart(prop, "BeltTailR", PrimitiveType.Cube, new Vector3(0.08f, -0.20f, 0f), new Vector3(0.08f, 0.36f, 0.05f), matDark, list);
                    break;

                case SignaturePropKind.OrbitalDroneAndVisor:
                    // Sleek cyber-visor + hovering orbital drone companion!
                    AddPart(head, "CyberVisor", PrimitiveType.Cube, new Vector3(0f, 0.26f, 0.20f), new Vector3(0.40f, 0.10f, 0.12f), matSec, list);
                    AddPart(head, "TechHair", PrimitiveType.Cube, new Vector3(0f, 0.42f, -0.02f), new Vector3(0.42f, 0.14f, 0.44f), matHair, list);
                    AddPart(torso, "ChestReactor", PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0.20f), new Vector3(0.20f, 0.04f, 0.20f), matSec, list);
                    prop.localPosition = new Vector3(-0.68f, 0.92f, -0.10f);
                    AddPart(prop, "OrbitalDroneCore", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.26f, 0.26f, 0.26f), matAcc, list);
                    AddPart(prop, "OrbitalDroneRing", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.44f, 0.04f, 0.44f), matSec, list);
                    break;

                case SignaturePropKind.StarMicAndCrown:
                    // Sparkling star hairpiece + glowing pop microphone in right hand + neon cape sash
                    AddPart(head, "PopHair", PrimitiveType.Sphere, new Vector3(0f, 0.32f, -0.08f), new Vector3(0.50f, 0.44f, 0.50f), matHair, list);
                    AddPart(head, "StarTiara", PrimitiveType.Cube, new Vector3(0f, 0.52f, 0.14f), new Vector3(0.24f, 0.16f, 0.08f), matSec, list);
                    AddPart(fistR, "StarMicHandle", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.18f), new Vector3(0.07f, 0.20f, 0.07f), matDark, list);
                    AddPart(fistR, "StarMicHead", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.36f), new Vector3(0.16f, 0.16f, 0.16f), matAcc, list);
                    prop.localPosition = new Vector3(0f, 0.48f, -0.24f);
                    AddPart(prop, "StageRibbon", PrimitiveType.Cube, new Vector3(0f, -0.35f, -0.05f), new Vector3(0.42f, 0.72f, 0.05f), matSec, list);
                    break;

                case SignaturePropKind.RoyalCrownAndScepter:
                    // Golden royal crown + velvet flowing cape + golden scepter weapon!
                    AddPart(head, "RoyalCrown", PrimitiveType.Cylinder, new Vector3(0f, 0.48f, 0f), new Vector3(0.42f, 0.14f, 0.42f), matSec, list);
                    AddPart(fistR, "RoyalScepterShaft", PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0.16f), new Vector3(0.08f, 0.65f, 0.08f), matSec, list);
                    AddPart(fistR, "RoyalScepterOrb", PrimitiveType.Sphere, new Vector3(0f, 0.88f, 0.16f), new Vector3(0.22f, 0.22f, 0.22f), matPri, list);
                    prop.localPosition = new Vector3(0f, 0.58f, -0.22f);
                    AddPart(prop, "RoyalCape", PrimitiveType.Cube, new Vector3(0f, -0.52f, -0.06f), new Vector3(0.76f, 1.05f, 0.06f), matPri, list);
                    break;

                case SignaturePropKind.PlasmaKatanaAndVisor:
                    // Cyber samurai helmet/visor + glowing neon plasma katana blade!
                    AddPart(head, "RoninHelmet", PrimitiveType.Cube, new Vector3(0f, 0.40f, 0f), new Vector3(0.48f, 0.22f, 0.48f), matDark, list);
                    AddPart(head, "NeonVisor", PrimitiveType.Cube, new Vector3(0f, 0.26f, 0.22f), new Vector3(0.42f, 0.09f, 0.08f), matSec, list);
                    AddPart(fistR, "KatanaHilt", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0.14f), new Vector3(0.07f, 0.22f, 0.07f), matDark, list);
                    AddPart(fistR, "KatanaPlasmaBlade", PrimitiveType.Cube, new Vector3(0f, 0.65f, 0.22f), new Vector3(0.05f, 1.15f, 0.11f), matSec, list);
                    prop.localPosition = new Vector3(0f, 0.52f, -0.22f);
                    AddPart(prop, "CyberScarf", PrimitiveType.Cube, new Vector3(0f, -0.22f, -0.18f), new Vector3(0.24f, 0.62f, 0.06f), matAcc, list);
                    break;
            }
            return prop;
        }

        private static Transform CreatePivot(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject AddPart(Transform parent, string name, PrimitiveType prim, Vector3 localPos, Vector3 scale, Material mat, List<Renderer> collector)
        {
            var go = GameObject.CreatePrimitive(prim);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            collector.Add(r);
            return go;
        }

        private static TrailRenderer AttachTrail(GameObject target, Color col)
        {
            var tr = target.AddComponent<TrailRenderer>();
            tr.time = 0.16f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.01f;
            tr.emitting = false;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            tr.sharedMaterial = m;
            tr.startColor = col;
            tr.endColor = new Color(col.r, col.g, col.b, 0f);
            return tr;
        }
    }
}
