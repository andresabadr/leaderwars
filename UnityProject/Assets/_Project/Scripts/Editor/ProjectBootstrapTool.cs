using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fighter.Simulation.Core;
using Fighter.Data;
using Fighter.Presentation;

namespace Fighter.Editor
{
    public static class ProjectBootstrapTool
    {
        private const string ScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string DataFolder = "Assets/_Project/Data";

        [MenuItem("ClashOfPowers/1. Setup Full Vertical Slice (Sprites, Data & MainGame Scene)")]
        public static void SetupFullVerticalSlice()
        {
            ConfigureAllSprites();
            GenerateFighterScriptableObjects();
            BuildAndSaveMainScene();
            ConfigureProjectAndBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ClashOfPowers] Full Vertical Slice setup complete! Open MainGame.unity and press Play.");
        }

        [MenuItem("ClashOfPowers/2. Build Windows (Steam Standalone)")]
        public static void BuildWindowsSteam()
        {
            ConfigureProjectAndBuildSettings();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Windows_Steam"));
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "ClashOfPowers3v3.exe");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[ClashOfPowers] Windows Steam Build result: {report.summary.result} -> {exePath}");
        }

        [MenuItem("ClashOfPowers/3. Build WebGL (Online Browser)")]
        public static void BuildWebGLBrowser()
        {
            ConfigureProjectAndBuildSettings();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "WebGL_Browser"));
            Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[ClashOfPowers] WebGL Browser Build result: {report.summary.result} -> {outDir}");
        }

        private static void ConfigureAllSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                bool isCharSprite = path.Contains("/Sprites/");
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 100f;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = FilterMode.Bilinear;
                imp.maxTextureSize = isCharSprite ? 1024 : 2048;

                if (isCharSprite)
                {
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f, 0.08f);
                    imp.SetTextureSettings(settings);
                }

                imp.SaveAndReimport();
            }
        }

        private static void GenerateFighterScriptableObjects()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "_Project", "Data", "Moves"));

            CreateFighterAsset(
                FighterRosterCatalog.IdTheDon,
                "Fighter_TheDon",
                "THE DON",
                "Zoner / Powerhouse Bruiser",
                "Assets/_Project/Art/Portraits/TheDon_Portrait.png",
                "Assets/_Project/Art/Sprites/TheDon/TheDon");

            CreateFighterAsset(
                FighterRosterCatalog.IdTheTsar,
                "Fighter_TheTsar",
                "THE TSAR",
                "Rushdown / Judo & Sambo Grappler",
                "Assets/_Project/Art/Portraits/TheTsar_Portrait.png",
                "Assets/_Project/Art/Sprites/TheTsar/TheTsar");
        }

        private static void CreateFighterAsset(int charId, string assetName, string displayName, string subtitle, string portraitPath, string spritePrefix)
        {
            SimFighterSpec simSpec = FighterRosterCatalog.Get(charId);
            string fighterPath = $"{DataFolder}/{assetName}.asset";
            var fighter = AssetDatabase.LoadAssetAtPath<FighterDefinitionSO>(fighterPath);
            if (fighter == null)
            {
                fighter = ScriptableObject.CreateInstance<FighterDefinitionSO>();
                AssetDatabase.CreateAsset(fighter, fighterPath);
            }

            Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);
            Sprite[] poses = LoadPoseSprites(spritePrefix);

            fighter.CharacterId = charId;
            fighter.DisplayName = displayName;
            fighter.Subtitle = subtitle;
            fighter.MaxHealth = simSpec.MaxHealth;
            fighter.HasAirDash = simSpec.HasAirDash;
            fighter.SelectPortraitHD = portrait;
            fighter.HudPortraitNormal = portrait;
            fighter.HudPortraitHit = portrait;
            fighter.VsSplashArt = portrait;
            fighter.PaletteAccents = GameSessionConfig.PaletteTints;

            var moveAssets = new List<MoveDataSO>();
            for (int i = 0; i < simSpec.Moves.Length; i++)
            {
                var m = simSpec.Moves[i];
                string movePath = $"{DataFolder}/Moves/{assetName}_{m.Kind}.asset";
                var moveSo = AssetDatabase.LoadAssetAtPath<MoveDataSO>(movePath);
                if (moveSo == null)
                {
                    moveSo = ScriptableObject.CreateInstance<MoveDataSO>();
                    AssetDatabase.CreateAsset(moveSo, movePath);
                }

                moveSo.MoveId = (int)m.Kind;
                moveSo.DisplayName = m.Name;
                moveSo.Damage = m.Damage;
                moveSo.ChipDamage = m.ChipDamage;
                moveSo.GuardDamage = m.GuardDamage;
                moveSo.MeterGain = m.MeterGain;
                moveSo.MeterCost = m.MeterCost;
                moveSo.HitstunFrames = m.HitstunFrames;
                moveSo.BlockstunFrames = m.BlockstunFrames;
                moveSo.HitstopFrames = m.HitstopFrames;
                moveSo.CausesWallBounce = m.CausesWallBounce;
                moveSo.CausesGroundBounce = m.CausesGroundBounce;
                moveSo.HasSuperArmor = m.HasSuperArmor;
                moveSo.Frames = new[]
                {
                    new MoveFrameData
                    {
                        Sprite = poses[(int)m.Pose],
                        HoldFrames = m.TotalFrames,
                        Hitboxes = new[]
                        {
                            new FrameBoxData
                            {
                                Center = new Vector2((m.LocalHitbox.MinX.ToFloat() + m.LocalHitbox.MaxX.ToFloat()) * 0.5f, (m.LocalHitbox.MinY.ToFloat() + m.LocalHitbox.MaxY.ToFloat()) * 0.5f),
                                Size = new Vector2(m.LocalHitbox.MaxX.ToFloat() - m.LocalHitbox.MinX.ToFloat(), m.LocalHitbox.MaxY.ToFloat() - m.LocalHitbox.MinY.ToFloat())
                            }
                        }
                    }
                };
                EditorUtility.SetDirty(moveSo);
                moveAssets.Add(moveSo);
            }

            fighter.Moves = moveAssets.ToArray();
            fighter.Assists = new[]
            {
                new AssistDefinition { SlotType = AssistSlotType.Alpha, AssistName = "Alpha Assist", Move = moveAssets.Find(x => x.MoveId == (int)simSpec.AssistAlphaMove) },
                new AssistDefinition { SlotType = AssistSlotType.Beta, AssistName = "Beta Assist", Move = moveAssets.Find(x => x.MoveId == (int)simSpec.AssistBetaMove) },
                new AssistDefinition { SlotType = AssistSlotType.Gamma, AssistName = "Gamma Assist", Move = moveAssets.Find(x => x.MoveId == (int)simSpec.AssistGammaMove) }
            };
            EditorUtility.SetDirty(fighter);
        }

        private static Sprite[] LoadPoseSprites(string prefix)
        {
            string[] suffixes = { "0_Idle", "1_AttackLight", "2_AttackHeavy", "3_Launcher", "4_Special", "5_Guard", "6_Hitstun", "7_Victory" };
            var arr = new Sprite[suffixes.Length];
            for (int i = 0; i < suffixes.Length; i++)
                arr[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{prefix}_{suffixes[i]}.png");
            return arr;
        }

        private static void BuildAndSaveMainScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "_Project", "Scenes"));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Orthographic 2D Fighting Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 1.6f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.1f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.12f, 1f);
            camGo.AddComponent<AudioListener>();

            // 2. Platform & Audio Manager
            var sysGo = new GameObject("GameSystems");
            sysGo.AddComponent<SteamAndWebBridge>();
            var audio = sysGo.AddComponent<FighterAudioManager>();
            audio.BgmTitle = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Music/BGM_Title.wav");
            audio.BgmCharSelect = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Music/BGM_CharSelect.wav");
            audio.BgmStageGlobalSummit = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Music/BGM_Stage_GlobalSummit.wav");
            audio.BgmVictory = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Music/BGM_Victory.wav");
            audio.SfxHitLight = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_HitLight.wav");
            audio.SfxHitHeavy = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_HitHeavy.wav");
            audio.SfxBlock = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_Block.wav");
            audio.SfxGuardCrush = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_GuardCrush.wav");
            audio.SfxLauncher = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_Launcher.wav");
            audio.SfxSuperFlash = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_SuperFlash.wav");
            audio.SfxTag = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_Tag.wav");
            audio.SfxKO = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_KO.wav");
            audio.SfxUiMove = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_UIMove.wav");
            audio.SfxUiConfirm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_UIConfirm.wav");

            var vfx = sysGo.AddComponent<FighterVfxPool>();

            // 3. Battle Controller & Arcade Flow UI
            var battleGo = new GameObject("BattleController");
            var battle = battleGo.AddComponent<BattleController>();
            battle.MainCamera = cam;
            battle.VfxPool = vfx;
            battle.AudioManager = audio;
            battle.TheDonPoses = LoadPoseSprites("Assets/_Project/Art/Sprites/TheDon/TheDon");
            battle.TheTsarPoses = LoadPoseSprites("Assets/_Project/Art/Sprites/TheTsar/TheTsar");
            battle.StageGlobalSummitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Stages/Stage_GlobalSummit_BG.png");
            battle.ProjGoldBlastSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/VFX/VFX_Proj_GoldBlast.png");
            battle.ProjIceWaveSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/VFX/VFX_Proj_IceWave.png");

            var uiGo = new GameObject("ArcadeFlowUI");
            var ui = uiGo.AddComponent<ArcadeFlowUI>();
            ui.Battle = battle;
            ui.Audio = audio;
            ui.TitleKeyArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Title_KeyArt.png");
            ui.ModernTitleScreenSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_ModernTitle_BG.png");
            ui.TheDonPortrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Portraits/TheDon_Portrait.png");
            ui.TheTsarPortrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Portraits/TheTsar_Portrait.png");
            ui.TheDonHeroSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Sprites/TheDon/TheDon_0_Idle.png");
            ui.TheTsarHeroSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Sprites/TheTsar/TheTsar_0_Idle.png");
            ui.CardDarkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Card_Dark.png");
            ui.CardGoldSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Card_Gold.png");
            ui.TabActiveSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Tab_Active.png");
            ui.TabIdleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Tab_Idle.png");
            ui.PanelEsportsSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Panel_Esports.png");
            ui.FightstickMapSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/UI_Fightstick_Map.png");
            battle.FlowUI = ui;

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void ConfigureProjectAndBuildSettings()
        {
            PlayerSettings.companyName = "GlobalClashStudios";
            PlayerSettings.productName = "ClashOfPowers3v3";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }
    }
}
