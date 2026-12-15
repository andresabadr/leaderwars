using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Fighter.Core;
using Fighter.Characters;
using Fighter.CameraSystem;
using Fighter.Combat;
using Fighter.UI;
using Fighter.Presentation;
using Fighter.Simulation.Core;

namespace Fighter.Editor
{
    public static class Build25DFighterProjectTool
    {
        private const string ScenesDir = "Assets/_Project/Scenes";
        private const string FightersDir = "Assets/_Project/ScriptableObjects/Fighters";
        private const string MovesDir = "Assets/_Project/ScriptableObjects/Moves";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string MaterialsDir = "Assets/_Project/Materials";

        [MenuItem("ClashOfPowers/2.5D Upgrade/Build Complete 2.5D 3v3 Project (URP, 6 Fighters, 4 Scenes)")]
        public static void BuildComplete25DProject()
        {
            EnsureFolders();
            ConfigureUpgradedHD2DSprites();
            ConfigureFlowMusicAudioImporters();
            ConfigureUrp3DRendererAndPostProcess(out VolumeProfile postProfile);
            var catalog = CreateHD2DAssetCatalog();
            CreateSixFightersAndAssistsSO();
            CreateSixArticulatedPrefabs();
            BuildAllFourScenes(postProfile, catalog);
            RegisterBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ClashOfPowers HD-2D] Complete HD-2D ArtSource 2.5D project built: Ink Outlines + Smear Frames + URP Bloom + 4 Scenes!");
        }

        private static void ConfigureUpgradedHD2DSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art/HD2D_Upgraded" });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (imp == null) continue;
                    bool isFighter = path.Contains("/Sprites/");
                    bool isPortrait = path.Contains("/Portraits/");
                    bool isStage = path.Contains("/Stages/");
                    float targetPpu = isFighter ? 102f : 100f;
                    int targetMax = isFighter ? 512 : 2048;

                    int webMax = isFighter ? 256 : (isPortrait ? 512 : (isStage ? 1024 : 1024));
                    int webQual = isFighter ? 65 : (isPortrait ? 75 : 70);
                    var curWeb = imp.GetPlatformTextureSettings("WebGL");
                    bool webDirty = !curWeb.overridden
                                    || curWeb.maxTextureSize != webMax
                                    || curWeb.textureCompression != TextureImporterCompression.Compressed
                                    || !curWeb.crunchedCompression
                                    || curWeb.compressionQuality != webQual;

                    bool dirty = webDirty
                                 || imp.textureType != TextureImporterType.Sprite
                                 || imp.spriteImportMode != SpriteImportMode.Single
                                 || !Mathf.Approximately(imp.spritePixelsPerUnit, targetPpu)
                                 || imp.mipmapEnabled
                                 || !imp.alphaIsTransparency
                                 || imp.maxTextureSize != targetMax;

                    if (isFighter)
                    {
                        var ts = new TextureImporterSettings();
                        imp.ReadTextureSettings(ts);
                        if (ts.spriteAlignment != (int)SpriteAlignment.Custom || Vector2.Distance(ts.spritePivot, new Vector2(0.5f, 0.0625f)) > 0.001f)
                            dirty = true;
                    }

                    if (!dirty) continue;

                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.spritePixelsPerUnit = targetPpu;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = true;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.maxTextureSize = targetMax;
                    if (isFighter)
                    {
                        var ts = new TextureImporterSettings();
                        imp.ReadTextureSettings(ts);
                        ts.spriteAlignment = (int)SpriteAlignment.Custom;
                        ts.spritePivot = new Vector2(0.5f, 0.0625f); // Exact foot baseline (y=480 of 512px)
                        imp.SetTextureSettings(ts);
                    }

                    // WebGL-only compressed platform override: cuts browser WASM heap & download size ~8x while keeping Desktop HD!
                    imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    {
                        name = "WebGL",
                        overridden = true,
                        maxTextureSize = webMax,
                        textureCompression = TextureImporterCompression.Compressed,
                        crunchedCompression = true,
                        compressionQuality = webQual
                    });
                    imp.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        private static void ConfigureFlowMusicAudioImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio" });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                    if (imp == null) continue;
                    bool isMusic = path.Contains("/Music/");

                    var webSample = new AudioImporterSampleSettings
                    {
                        loadType = isMusic ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
                        compressionFormat = AudioCompressionFormat.Vorbis,
                        quality = isMusic ? 0.45f : 0.55f,
                        sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate,
                        sampleRateOverride = 22050,
                        preloadAudioData = !isMusic
                    };
                    var curWeb = imp.GetOverrideSampleSettings("WebGL");
                    bool dirty = !imp.ContainsSampleSettingsOverride("WebGL")
                                 || curWeb.loadType != webSample.loadType
                                 || curWeb.sampleRateOverride != webSample.sampleRateOverride
                                 || curWeb.preloadAudioData != webSample.preloadAudioData
                                 || Mathf.Abs(curWeb.quality - webSample.quality) > 0.02f;
                    if (!dirty) continue;

                    imp.forceToMono = !isMusic;
                    imp.SetOverrideSampleSettings("WebGL", webSample);
                    imp.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        private static HD2DAssetCatalogSO CreateHD2DAssetCatalog()
        {
            string cPath = $"{FightersDir}/HD2DAssetCatalog.asset";
            var cat = AssetDatabase.LoadAssetAtPath<HD2DAssetCatalogSO>(cPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<HD2DAssetCatalogSO>();
                AssetDatabase.CreateAsset(cat, cPath);
            }

            // Load ALL 13 100%-Unique World-Leader 85-Frame Sprite Banks (ZERO Clones!)
            cat.MogulBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/TheMogul/TheMogul");
            cat.BearBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/TheBear/TheBear");
            cat.IronHawkBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/IronHawk/IronHawk");
            cat.LaDoctoraBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/LaDoctora/LaDoctora");
            cat.ElComandanteBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/ElComandante/ElComandante");
            cat.TheChainsawBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/TheChainsaw/TheChainsaw");
            cat.QueenElizabethBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/QueenElizabeth/QueenElizabeth");
            cat.KingCharlesBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/KingCharles/KingCharles");
            cat.TheDefenderBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/TheDefender/TheDefender");
            cat.TheChancellorBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/TheChancellor/TheChancellor");
            cat.LeStrategeBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/LeStratege/LeStratege");
            cat.SupremeMarshalBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/SupremeMarshal/SupremeMarshal");
            cat.JadeDragonBank = LoadBank("Assets/_Project/Art/HD2D_Upgraded/Sprites/JadeDragon/JadeDragon");

            // Export reusable standalone FighterAnimationBankSO template assets for all 13 unique fighters!
            ExportAnimBankAsset(0, "TheMogul", cat.MogulBank);
            ExportAnimBankAsset(1, "TheBear", cat.BearBank);
            ExportAnimBankAsset(2, "IronHawk", cat.IronHawkBank);
            ExportAnimBankAsset(3, "LaDoctora", cat.LaDoctoraBank);
            ExportAnimBankAsset(4, "ElComandante", cat.ElComandanteBank);
            ExportAnimBankAsset(5, "TheChainsaw", cat.TheChainsawBank);
            ExportAnimBankAsset(6, "QueenElizabeth", cat.QueenElizabethBank);
            ExportAnimBankAsset(7, "KingCharles", cat.KingCharlesBank);
            ExportAnimBankAsset(8, "TheDefender", cat.TheDefenderBank);
            ExportAnimBankAsset(9, "TheChancellor", cat.TheChancellorBank);
            ExportAnimBankAsset(10, "LeStratege", cat.LeStrategeBank);
            ExportAnimBankAsset(11, "SupremeMarshal", cat.SupremeMarshalBank);
            ExportAnimBankAsset(12, "JadeDragon", cat.JadeDragonBank);

            // Load ALL 13 Bespoke AI Comic Portraits (ZERO generic clones!)
            cat.RosterPortraits = new[]
            {
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_00_TheMogul.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_01_TheBear.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_06_IronHawk.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_07_LaDoctora.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_08_ElComandante.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_09_TheChainsaw.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_11_QueenElizabeth.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_12_KingCharles.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_10_TheDefender.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_11_TheChancellor.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_12_LeStratege.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_13_SupremeMarshal.png"),
                LoadSpr("Assets/_Project/Art/HD2D_Upgraded/Portraits/Portrait_14_JadeDragon.png")
            };

            // Load ALL 5 TRUE Non-Duplicate Multi-Layer Parallax Stages (OEA, Washington, Kremlin, Buckingham, ONU)!
            cat.Stages = new[]
            {
                LoadParallaxStage("Assets/_Project/Art/HD2D_Upgraded/Stages/Parallax/OEA", "OEA — HALL OF THE AMERICAS", true, false, false),
                LoadParallaxStage("Assets/_Project/Art/HD2D_Upgraded/Stages/Parallax/Washington", "WASHINGTON D.C. — CAPITOL MALL", true, false, true),
                LoadParallaxStage("Assets/_Project/Art/HD2D_Upgraded/Stages/Parallax/Kremlin", "KREMLIN — RED SQUARE TWILIGHT", true, true, false),
                LoadParallaxStage("Assets/_Project/Art/HD2D_Upgraded/Stages/Parallax/Buckingham", "BUCKINGHAM PALACE — ROYAL GATES", true, false, false),
                LoadParallaxStage("Assets/_Project/Art/HD2D_Upgraded/Stages/Parallax/ONU", "ONU — GENERAL ASSEMBLY HALL", false, false, false)
            };

            cat.TitleScreenHD = LoadSpr("Assets/_Project/Art/HD2D_Upgraded/UI/UI_Title_HD.png");
            cat.TitleKeyArtHD = LoadSpr("Assets/_Project/Art/UI/Title_KeyArt.png");
            cat.ProjGoldBlast = LoadSpr("Assets/_Project/Art/VFX/VFX_Proj_GoldBlast.png");
            cat.ProjIceWave = LoadSpr("Assets/_Project/Art/VFX/VFX_Proj_IceWave.png");
            EditorUtility.SetDirty(cat);
            return cat;
        }

        private static void ExportAnimBankAsset(int charId, string codeName, Fighter.Animation.FighterSpriteBank bank)
        {
            string dir = "Assets/_Project/ScriptableObjects/AnimationBanks";
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", dir));
            string path = $"{dir}/AnimBank_{charId:00}_{codeName}.asset";
            var so = AssetDatabase.LoadAssetAtPath<Fighter.Animation.FighterAnimationBankSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<Fighter.Animation.FighterAnimationBankSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.CharacterId = charId;
            so.CharacterCodeName = codeName;
            so.Bank = bank;
            EditorUtility.SetDirty(so);
        }

        private static ParallaxStageLayerSet LoadParallaxStage(string dir, string displayName, bool outdoor, bool snow, bool petals) => new ParallaxStageLayerSet
        {
            StageDisplayName = displayName,
            PreviewThumb = LoadSpr($"{dir}/Preview.png"),
            Layer0Sky = LoadSpr($"{dir}/Layer0_Sky.png"),
            Layer1SkyAnim = LoadSpr($"{dir}/Layer1_SkyAnim.png"),
            Layer2Landmark = LoadSpr($"{dir}/Layer2_Landmark.png"),
            Layer3MidProps = LoadSpr($"{dir}/Layer3_MidProps.png"),
            Layer4GroundFloor = LoadSpr($"{dir}/Layer4_GroundFloor.png"),
            Layer5ForeFrame = LoadSpr($"{dir}/Layer5_ForeFrame.png"),
            IsOutdoor = outdoor,
            HasFallingSnow = snow,
            HasCherryPetals = petals
        };

        private static Sprite LoadSpr(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Sprite[] LoadSeq(string prefix, string tag, int count)
        {
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++)
                arr[i] = LoadSpr($"{prefix}_{tag}_{i}.png");
            return arr;
        }

        private static Fighter.Animation.FighterSpriteBank LoadBank(string p) => new Fighter.Animation.FighterSpriteBank
        {
            Idle = LoadSpr($"{p}_0_Idle.png"),
            IdleB1 = LoadSpr($"{p}_Idle_2.png"),
            IdleB2 = LoadSpr($"{p}_Idle_6.png"),
            Anticipation = LoadSpr($"{p}_Anticipation.png"),
            Crouch = LoadSpr($"{p}_Crouch.png"),
            AttackLight = LoadSpr($"{p}_1_AttackLight.png"),
            SmearLight = LoadSpr($"{p}_Smear_Light.png"),
            AttackHeavy = LoadSpr($"{p}_2_AttackHeavy.png"),
            SmearHeavy = LoadSpr($"{p}_Smear_Heavy.png"),
            Launcher = LoadSpr($"{p}_3_Launcher.png"),
            SmearLauncher = LoadSpr($"{p}_Smear_Launcher.png"),
            Special = LoadSpr($"{p}_4_Special.png"),
            SmearSpecial = LoadSpr($"{p}_Smear_Special.png"),
            Guard = LoadSpr($"{p}_5_Guard.png"),
            Hitstun = LoadSpr($"{p}_6_Hitstun.png"),
            Victory = LoadSpr($"{p}_7_Victory.png"),

            IdleCycle = LoadSeq(p, "Idle", 8),
            WalkForwardCycle = LoadSeq(p, "WalkF", 6),
            WalkBackCycle = LoadSeq(p, "WalkB", 6),
            CrouchFrames = LoadSeq(p, "Crouch", 3),
            DashFrames = LoadSeq(p, "Dash", 3),
            AirFrames = LoadSeq(p, "JumpN", 4),
            JumpForwardFrames = LoadSeq(p, "JumpF", 6),
            JumpBackFrames = LoadSeq(p, "JumpB", 6),
            RollFrames = LoadSeq(p, "Roll", 6),

            LightStart = LoadSpr($"{p}_Light_Start.png"),
            LightRec1 = LoadSpr($"{p}_Light_Rec1.png"),
            LightRec2 = LoadSpr($"{p}_Light_Rec2.png"),
            HeavyStart = LoadSpr($"{p}_Heavy_Start.png"),
            HeavyRec1 = LoadSpr($"{p}_Heavy_Rec1.png"),
            HeavyRec2 = LoadSpr($"{p}_Heavy_Rec2.png"),
            LaunchStart = LoadSpr($"{p}_Launch_Start.png"),
            LaunchRec1 = LoadSpr($"{p}_Launch_Rec1.png"),
            LaunchRec2 = LoadSpr($"{p}_Launch_Rec2.png"),
            SpecStart = LoadSpr($"{p}_Spec_Start.png"),
            SpecRec1 = LoadSpr($"{p}_Spec_Rec1.png"),
            SpecRec2 = LoadSpr($"{p}_Spec_Rec2.png"),

            GuardIn = LoadSpr($"{p}_Guard_In.png"),
            GuardPush = LoadSpr($"{p}_Guard_Push.png"),
            Hit0 = LoadSpr($"{p}_Hit_0.png"),
            Hit2 = LoadSpr($"{p}_Hit_2.png"),
            Hit3 = LoadSpr($"{p}_Hit_3.png"),
            KdFall = LoadSpr($"{p}_KD_Fall.png"),
            KdGround = LoadSpr($"{p}_KD_Ground.png"),
            Wakeup0 = LoadSpr($"{p}_Wakeup_0.png"),
            Wakeup1 = LoadSpr($"{p}_Wakeup_1.png"),
            Vic0 = LoadSpr($"{p}_Vic_0.png"),
            Vic1 = LoadSpr($"{p}_Vic_1.png")
        };

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/_Project/Scripts/Core", "Assets/_Project/Scripts/Combat", "Assets/_Project/Scripts/TagSystem",
                "Assets/_Project/Scripts/Characters", "Assets/_Project/Scripts/Animation", "Assets/_Project/Scripts/UI",
                "Assets/_Project/Scripts/Camera", "Assets/_Project/Scripts/Audio", "Assets/_Project/Scripts/Stages",
                FightersDir, MovesDir, ScenesDir, PrefabsDir, MaterialsDir, "Assets/_Project/VFX"
            };
            foreach (string d in dirs)
                Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", d));
        }

        private static void ConfigureUrp3DRendererAndPostProcess(out VolumeProfile profile)
        {
            // 1. Ensure URP 3D Forward RendererData is active on UniversalRP.asset so 3D articulated rigs & stages render with full lighting & shadows!
            string rendererPath = $"{MaterialsDir}/ArcadeURP3DRenderer.asset";
            var renderer3D = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer3D == null)
            {
                renderer3D = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer3D, rendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            if (urpAsset != null)
            {
                var so = new SerializedObject(urpAsset);
                var listProp = so.FindProperty("m_RendererDataList");
                if (listProp != null && listProp.isArray && listProp.arraySize > 0)
                {
                    listProp.GetArrayElementAtIndex(0).objectReferenceValue = renderer3D;
                    var defIdx = so.FindProperty("m_DefaultRendererIndex");
                    if (defIdx != null) defIdx.intValue = 0;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(urpAsset);
                }
            }

            // 2. Create tuned Arcade Post-Processing Volume Profile (Bloom, ACES Tonemapping, Color Grading, Vignette, Chromatic Aberration)
            string profilePath = $"{MaterialsDir}/ArcadePostProcessProfile.asset";
            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            profile.components.Clear();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.88f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.65f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.68f;

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true; tone.mode.value = TonemappingMode.ACES;

            var color = profile.Add<ColorAdjustments>(true);
            color.contrast.overrideState = true; color.contrast.value = 14f;
            color.saturation.overrideState = true; color.saturation.value = 18f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.24f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.42f;

            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.overrideState = true; ca.intensity.value = 0.0f; // Driven dynamically on Heavy/Super hits!

            EditorUtility.SetDirty(profile);
        }

        private static void CreateSixFightersAndAssistsSO()
        {
            for (int i = 0; i < ArticulatedFighterBuilder.Presets.Length; i++)
            {
                var p = ArticulatedFighterBuilder.Presets[i];
                string safeName = p.DisplayName.Replace(" ", "");
                string fPath = $"{FightersDir}/Fighter_{i:00}_{safeName}.asset";
                var fSo = AssetDatabase.LoadAssetAtPath<FighterDataSO>(fPath);
                if (fSo == null)
                {
                    fSo = ScriptableObject.CreateInstance<FighterDataSO>();
                    AssetDatabase.CreateAsset(fSo, fPath);
                }

                fSo.CharacterId = p.Id;
                fSo.DisplayName = p.DisplayName;
                fSo.ArchetypeTitle = p.Archetype;
                fSo.SatiricalTagline = p.Tagline;
                fSo.PropKind = p.Prop;
                fSo.Stats = p.Stats;
                fSo.PrimaryOutfitColor = p.Primary;
                fSo.SecondaryOutfitColor = p.Secondary;
                fSo.AccentMetalColor = p.Accent;
                fSo.RimGlowColor = p.Rim;
                fSo.SkinColor = p.Skin;
                fSo.HairColor = p.Hair;
                fSo.BodyScale = p.Scale;
                fSo.ShoulderWidth = p.Bulk;
                fSo.WinQuotes = p.Quotes;

                if (i == 0) fSo.PortraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Portraits/TheDon_Portrait.png");
                else if (i == 1) fSo.PortraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Portraits/TheTsar_Portrait.png");

                var assists = new AssistDataSO[3];
                MoveKind[] assistMoves = { MoveKind.SpecialProjectile, MoveKind.SpecialAntiAir, MoveKind.SpecialRush };
                string[] tags = { "PROJECTILE", "ANTI-AIR", "LOCKDOWN" };
                for (int a = 0; a < 3; a++)
                {
                    string aPath = $"{MovesDir}/Assist_{safeName}_{(AssistSlotType)a}.asset";
                    var aSo = AssetDatabase.LoadAssetAtPath<AssistDataSO>(aPath);
                    if (aSo == null)
                    {
                        aSo = ScriptableObject.CreateInstance<AssistDataSO>();
                        AssetDatabase.CreateAsset(aSo, aPath);
                    }
                    aSo.SlotType = (AssistSlotType)a;
                    aSo.AssistName = p.Assists[a];
                    aSo.CategoryTag = tags[a];
                    aSo.SimMove = assistMoves[a];
                    aSo.CooldownSeconds = 3.5f;
                    EditorUtility.SetDirty(aSo);
                    assists[a] = aSo;
                }
                fSo.Assists = assists;
                EditorUtility.SetDirty(fSo);
            }
        }

        private static void CreateSixArticulatedPrefabs()
        {
            for (int i = 0; i < ArticulatedFighterBuilder.Presets.Length; i++)
            {
                var p = ArticulatedFighterBuilder.Presets[i];
                string safeName = p.DisplayName.Replace(" ", "");
                var rig = ArticulatedFighterBuilder.BuildArticulatedRig(i, null, 0);
                PrefabUtility.SaveAsPrefabAsset(rig.gameObject, $"{PrefabsDir}/Prefab_{i:00}_{safeName}.prefab");
                Object.DestroyImmediate(rig.gameObject);
            }
        }

        private static void BuildAllFourScenes(VolumeProfile postProfile, HD2DAssetCatalogSO catalog)
        {
            var cardDark = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Card_Dark.png");
            var cardGold = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Card_Gold.png");
            var panelEsp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Panel_Esports.png");
            var stickMap = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Fightstick_Map.png");

            // 1. 01_SplashIntro
            BuildBaseScene($"{ScenesDir}/01_SplashIntro.unity", postProfile, new Vector3(0f, 1.9f, -7.8f), out _, out _);
            CreateSceneAudioManager();
            var splashGo = new GameObject("SplashIntroController");
            var splash = splashGo.AddComponent<SplashIntroController>();
            splash.ArtCatalog = catalog;
            splash.CardGoldSprite = cardGold;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), $"{ScenesDir}/01_SplashIntro.unity");

            // 2. 02_MainMenu
            BuildBaseScene($"{ScenesDir}/02_MainMenu.unity", postProfile, new Vector3(0.4f, 1.85f, -7.2f), out _, out _);
            CreateSceneAudioManager();
            var menuGo = new GameObject("MainMenu25DController");
            var menu = menuGo.AddComponent<MainMenu25DController>();
            menu.ArtCatalog = catalog;
            menu.CardDarkSprite = cardDark;
            menu.CardGoldSprite = cardGold;
            menu.PanelEsportsSprite = panelEsp;
            menu.FightstickMapSprite = stickMap;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), $"{ScenesDir}/02_MainMenu.unity");

            // 3. 03_CharacterSelect
            BuildBaseScene($"{ScenesDir}/03_CharacterSelect.unity", postProfile, new Vector3(0f, 2.0f, -8.8f), out _, out _);
            CreateSceneAudioManager();
            var selGo = new GameObject("CharacterSelect3v3Controller");
            var sel = selGo.AddComponent<CharacterSelect3v3Controller>();
            sel.ArtCatalog = catalog;
            sel.CardDarkSprite = cardDark;
            sel.CardGoldSprite = cardGold;
            sel.PanelEsportsSprite = panelEsp;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), $"{ScenesDir}/03_CharacterSelect.unity");

            // 4. 04_BattleArena
            BuildBaseScene($"{ScenesDir}/04_BattleArena.unity", postProfile, new Vector3(0f, 2.15f, -9.6f), out Camera cam, out Volume vol);
            var smartCam = cam.gameObject.AddComponent<DynamicFightingCamera25D>();
            smartCam.TargetCamera = cam;
            smartCam.PostProcessVolume = vol;
            smartCam.BaseY = 2.15f;

            var audio = CreateSceneAudioManager();
            var sysGo = new GameObject("BattleSystems");
            var vfx = sysGo.AddComponent<FighterVfxPool>();

            var arenaGo = new GameObject("BattleArena25DController");
            var arena = arenaGo.AddComponent<BattleArena25DController>();
            arena.ArtCatalog = catalog;
            arena.SmartCamera = smartCam;
            arena.Audio = audio;
            arena.Vfx = vfx;
            arena.CardDarkSprite = cardDark;
            arena.CardGoldSprite = cardGold;
            arena.PanelEsportsSprite = panelEsp;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), $"{ScenesDir}/04_BattleArena.unity");
        }

        private static void BuildBaseScene(string path, VolumeProfile postProfile, Vector3 camPos, out Camera cam, out Volume vol)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Perspective 2.5D Camera with URP Post-Processing enabled
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = camPos;
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.045f, 0.10f, 1f);
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            // Main Key Directional Light + Dramatic Rim Fill Light
            var keyLightGo = new GameObject("Key Directional Light");
            keyLightGo.transform.rotation = Quaternion.Euler(34f, -32f, 0f);
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.00f, 0.96f, 0.90f);
            keyLight.intensity = 1.45f;
            keyLight.shadows = LightShadows.Soft;

            var rimLightGo = new GameObject("Rim Accent Light");
            rimLightGo.transform.rotation = Quaternion.Euler(18f, 145f, 0f);
            var rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.45f, 0.78f, 1.00f);
            rimLight.intensity = 0.75f;

            // Global URP Post-Processing Volume
            var volGo = new GameObject("Global PostProcess Volume");
            vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.profile = postProfile;
        }

        private static FighterAudioManager CreateSceneAudioManager()
        {
            var audioGo = new GameObject("FlowMusicAudioManager");
            var audio = audioGo.AddComponent<FighterAudioManager>();
            WireAudio(audio);
            return audio;
        }

        private static AudioClip LoadAudioPreferFlow(string subFolder, string baseName)
        {
            string[] candidates =
            {
                $"Assets/_Project/Audio/FlowMusic/{subFolder}/{baseName}.mp3",
                $"Assets/_Project/Audio/FlowMusic/{subFolder}/{baseName}.wav",
                $"Assets/_Project/Audio/FlowMusic/{subFolder}/{baseName}.ogg",
                $"Assets/_Project/Audio/{subFolder}/{baseName}.mp3",
                $"Assets/_Project/Audio/{subFolder}/{baseName}.wav",
                $"Assets/_Project/Audio/{subFolder}/{baseName}.ogg"
            };
            foreach (string path in candidates)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) return clip;
            }
            return null;
        }

        private static void WireAudio(FighterAudioManager audio)
        {
            // Flow Music (DeepMind Lyria) Non-MIDI BGM Routing — Every Screen & All 5 Stages!
            audio.BgmIntro = LoadAudioPreferFlow("Music", "BGM_Intro");
            audio.BgmTitle = LoadAudioPreferFlow("Music", "BGM_Title");
            audio.BgmMainMenu = LoadAudioPreferFlow("Music", "BGM_MainMenu");
            audio.BgmCharSelect = LoadAudioPreferFlow("Music", "BGM_CharSelect");
            audio.BgmStageOEA = LoadAudioPreferFlow("Music", "BGM_Stage_OEA");
            audio.BgmStageWashington = LoadAudioPreferFlow("Music", "BGM_Stage_Washington");
            audio.BgmStageKremlin = LoadAudioPreferFlow("Music", "BGM_Stage_Kremlin");
            audio.BgmStageBuckingham = LoadAudioPreferFlow("Music", "BGM_Stage_Buckingham");
            audio.BgmStageONU = LoadAudioPreferFlow("Music", "BGM_Stage_ONU");
            audio.BgmStageGlobalSummit = LoadAudioPreferFlow("Music", "BGM_Stage_GlobalSummit");
            audio.BgmVictory = LoadAudioPreferFlow("Music", "BGM_Victory");

            // High-Impact Combat & UI SFX (Non-MIDI)
            audio.SfxHitLight = LoadAudioPreferFlow("SFX", "SFX_HitLight");
            audio.SfxHitHeavy = LoadAudioPreferFlow("SFX", "SFX_HitHeavy");
            audio.SfxBlock = LoadAudioPreferFlow("SFX", "SFX_Block");
            audio.SfxGuardCrush = LoadAudioPreferFlow("SFX", "SFX_GuardCrush");
            audio.SfxLauncher = LoadAudioPreferFlow("SFX", "SFX_Launcher");
            audio.SfxSuperFlash = LoadAudioPreferFlow("SFX", "SFX_SuperFlash");
            audio.SfxTag = LoadAudioPreferFlow("SFX", "SFX_Tag");
            audio.SfxRoll = LoadAudioPreferFlow("SFX", "SFX_Roll");
            audio.SfxProjectile = LoadAudioPreferFlow("SFX", "SFX_Projectile");
            audio.SfxKO = LoadAudioPreferFlow("SFX", "SFX_KO");
            audio.SfxUiMove = LoadAudioPreferFlow("SFX", "SFX_UIMove");
            audio.SfxUiConfirm = LoadAudioPreferFlow("SFX", "SFX_UIConfirm");
        }

        [MenuItem("ClashOfPowers/Audio/Re-Wire Flow Music & Lyria Tracks Across All 4 Scenes")]
        public static void RewireFlowMusicAcrossAllScenes()
        {
            AssetDatabase.Refresh();
            foreach (string scenePath in GetFourScenePaths())
            {
                if (!File.Exists(Path.Combine(Application.dataPath, "..", scenePath))) continue;
                var sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var mgr = Object.FindAnyObjectByType<FighterAudioManager>();
                if (mgr == null) mgr = CreateSceneAudioManager();
                else WireAudio(mgr);
                EditorUtility.SetDirty(mgr);
                EditorSceneManager.SaveScene(sc, scenePath);
            }
            Debug.Log("[ClashOfPowers Flow Music] Re-wired Flow Music / Lyria BGM & SFX across all 4 scenes!");
        }

        private static void RegisterBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesDir}/01_SplashIntro.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/02_MainMenu.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/03_CharacterSelect.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/04_BattleArena.unity", true)
            };
        }

        private static string[] GetFourScenePaths() => new[]
        {
            $"{ScenesDir}/01_SplashIntro.unity",
            $"{ScenesDir}/02_MainMenu.unity",
            $"{ScenesDir}/03_CharacterSelect.unity",
            $"{ScenesDir}/04_BattleArena.unity"
        };

        [MenuItem("ClashOfPowers/2.5D Upgrade/Build Windows (Steam) - 4 Scenes HD-2D")]
        public static void BuildWindowsSteam4Scenes()
        {
            RegisterBuildSettings();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Windows_Steam"));
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "ClashOfPowers3v3.exe");
            var opts = new BuildPlayerOptions
            {
                scenes = GetFourScenePaths(),
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport rep = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[Build Windows 4-Scene HD-2D] Result={rep.summary.result} Size={rep.summary.totalSize / (1024f * 1024f):0.00}MB Path={exePath}");
        }

        [MenuItem("ClashOfPowers/2.5D Upgrade/Build WebGL (Browser) - 4 Scenes HD-2D")]
        public static void BuildWebGLBrowser4Scenes()
        {
            ConfigureUpgradedHD2DSprites();
            ConfigureFlowMusicAudioImporters();
            RegisterBuildSettings();

            // Native Brotli streaming (no JS fallback RAM spike) + generous initial WASM heap + minimal stripping
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.initialMemorySize = 128;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "WebGL_Browser"));
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = GetFourScenePaths(),
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport rep = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[Build WebGL 4-Scene HD-2D] Result={rep.summary.result} Size={rep.summary.totalSize / (1024f * 1024f):0.00}MB Path={outDir}");
        }
    }
}
