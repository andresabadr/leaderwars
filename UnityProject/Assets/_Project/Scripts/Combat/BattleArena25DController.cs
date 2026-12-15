using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Fighter.Core;
using Fighter.Characters;
using Fighter.Animation;
using Fighter.CameraSystem;
using Fighter.Stages;
using Fighter.UI;
using Fighter.Simulation.Core;
using Fighter.Presentation;

namespace Fighter.Combat
{
    /// <summary>
    /// Scene 04_BattleArena (Upgraded HD-2D Illustrated ArtSource Edition):
    /// Combines our crisp ink-outlined HD-2D fighter sprites (Dan Root Smear Frames + Stepped 2D Rhythm)
    /// with 2.5D URP Perspective Camera, Bloom/Chromatic Aberration Post-FX, Parallax HD Stages,
    /// Animated Camera Flashes, Real HD Portraits on HUD & Super Cut-ins, DHC, and 3-Fighter Team Hypers!
    /// </summary>
    public class BattleArena25DController : MonoBehaviour
    {
        public HD2DAssetCatalogSO ArtCatalog;
        public Sprite CardDarkSprite;
        public Sprite CardGoldSprite;
        public Sprite PanelEsportsSprite;

        public DynamicFightingCamera25D SmartCamera;
        public FighterAudioManager Audio;
        public FighterVfxPool Vfx;

        public SimulationRunner Sim { get; private set; }
        public bool IsBattleActive { get; private set; }
        public bool IsPaused { get; private set; }

        private HD2DStageController _stageCtrl;
        private readonly SpriteFighterAnimator25D[] _team1Rigs = new SpriteFighterAnimator25D[3];
        private readonly SpriteFighterAnimator25D[] _team2Rigs = new SpriteFighterAnimator25D[3];
        private readonly SpriteRenderer[] _projRenderers = new SpriteRenderer[4];

        private SimCpuController _cpuP2;
        private float _accum;
        private const float StepDt = 1f / 60f;
        private float _roundIntroLock = 1.25f;
        private KoSlowMoFinale _koFinale;

        // Kinetic Announcer Banner + Super Cut-in
        private RectTransform _bannerRoot;
        private Text _bannerTitle;
        private Text _bannerSub;
        private float _bannerTimer;
        private float _bannerDuration = 1.2f;
        private GameObject _superCutInRoot;
        private Image _superCutInPortrait;
        private Text _superCutInText;

        // Tri-layered Tag-Team HUD with Real HD Portraits!
        private Text _p1NameTxt, _p2NameTxt, _timerTxt;
        private Image _p1HpBar, _p1RedBar, _p2HpBar, _p2RedBar;
        private Image _p1GuardBar, _p2GuardBar;
        private Image _p1PortraitImg, _p2PortraitImg;
        private readonly Image[] _p1BenchHp = new Image[2];
        private readonly Image[] _p1BenchRed = new Image[2];
        private readonly Text[] _p1BenchTxt = new Text[2];
        private readonly Image[] _p2BenchHp = new Image[2];
        private readonly Image[] _p2BenchRed = new Image[2];
        private readonly Text[] _p2BenchTxt = new Text[2];
        private Image _p1SuperBar, _p2SuperBar;
        private readonly Image[] _p1Pips = new Image[5];
        private readonly Image[] _p2Pips = new Image[5];
        private Text _p1SuperLv, _p2SuperLv;
        private Text _p1ComboTxt, _p2ComboTxt;

        // Training, Pause (Tabbed Options + Character Specials & Combos) & Victory Overlays
        private GameObject _trainingBar;
        private Text _dummyGuardBtnTxt;
        private GameObject _pauseOverlay;
        private GameObject _pauseTabOptionsPanel;
        private GameObject _pauseTabMovesPanel;
        private Image _tabOptionsBtnImg;
        private Image _tabMovesBtnImg;
        private int _activePauseTab = 1; // 0 = Opciones/Controles, 1 = Especiales y Combos
        private int _inspectedFighterCharId = 0;
        private byte _inspectedFighterPalette = 0;
        private readonly Image[] _squadPickBtnImgs = new Image[6];
        private readonly Text[] _squadPickBtnTxts = new Text[6];
        private Image _movesPortraitImg;
        private Text _movesHeaderTxt;
        private Text _movesSpecialsTxt;
        private Text _movesComboTxt;
        private Text _optMasterTxt;
        private Text _optBgmTxt;
        private Text _optSfxTxt;
        private Text _optHitboxTxt;
        private GameObject _victoryOverlay;
        private Image _victoryPortraitImg;
        private Text _victoryTitleTxt, _victoryQuoteTxt;

        private void Start()
        {
            if (SmartCamera == null) SmartCamera = FindAnyObjectByType<DynamicFightingCamera25D>();
            if (Audio == null) Audio = FindAnyObjectByType<FighterAudioManager>();
            if (Vfx == null) Vfx = FindAnyObjectByType<FighterVfxPool>();

            var session = GameSession25D.Instance;
            // Enforce automatic Mirror-Match Anti-Clash so identical fighters on P1 & P2 NEVER wear the same color!
            FighterPaletteCatalog.ResolveMirrorPalettes(session.Team1Ids, session.Team1Palettes, session.Team2Ids, session.Team2Palettes);

            ParallaxStageLayerSet stageLayers = ArtCatalog != null ? ArtCatalog.GetStage(session.SelectedStage) : null;
            _stageCtrl = HD2DStageController.Build(stageLayers);

            // Build all 6 upgraded HD-2D sprite fighter rigs upfront with their selected/resolved color palettes!
            for (int i = 0; i < 3; i++)
            {
                int id1 = session.Team1Ids[i];
                var p1 = ArticulatedFighterBuilder.GetPreset(id1);
                _team1Rigs[i] = SpriteFighterAnimator25D.Create(id1, ArtCatalog.GetBankForFighter(id1), ArtCatalog.GetTintForFighter(id1), p1.Rim, null, 18 - i, session.Team1Palettes[i]);
                _team1Rigs[i].gameObject.SetActive(i == 0);

                int id2 = session.Team2Ids[i];
                var p2 = ArticulatedFighterBuilder.GetPreset(id2);
                _team2Rigs[i] = SpriteFighterAnimator25D.Create(id2, ArtCatalog.GetBankForFighter(id2), ArtCatalog.GetTintForFighter(id2), p2.Rim, null, 15 - i, session.Team2Palettes[i]);
                _team2Rigs[i].gameObject.SetActive(i == 0);
            }

            // Build 4 HD-2D energy projectile renderers
            for (int i = 0; i < 4; i++)
            {
                var pGo = new GameObject($"ProjHD2D_{i}");
                var sr = pGo.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 26;
                pGo.SetActive(false);
                _projRenderers[i] = sr;
            }

            BuildBattleHUD();
            StartNewMatch();
        }

        public void StartNewMatch()
        {
            var s = GameSession25D.Instance;
            Sim = new SimulationRunner();
            var init = SimulationRunner.CreateDefault3v3Match(
                s.Team1Ids, s.Team1Assists, s.Team1Palettes,
                s.Team2Ids, s.Team2Assists, s.Team2Palettes);
            Sim.InitializeMatch(init);

            _cpuP2 = new SimCpuController((uint)(2026 + s.ArcadeTowerStageIndex * 77));
            _accum = 0f;
            _roundIntroLock = 1.25f;
            _koFinale = default;
            IsPaused = false;
            IsBattleActive = true;
            _pauseOverlay.SetActive(false);
            _victoryOverlay.SetActive(false);

            var stg = ArtCatalog != null ? ArtCatalog.GetStage(s.SelectedStage) : null;
            string stgName = stg != null && !string.IsNullOrEmpty(stg.StageDisplayName) ? stg.StageDisplayName : s.SelectedStage.ToString().ToUpper();
            TriggerKineticBanner("ROUND 1 — FIGHT!", stgName, ArcadeUiKit.ColGold, 1.45f);
            Audio?.UnlockWebAudio();
            Audio?.PlayMusic(FighterAudioManager.StageToMusicTrack((int)s.SelectedStage));
        }

        private void BuildBattleHUD()
        {
            var canvas = ArcadeUiKit.CreateArcadeCanvas(transform, "BattleHud25DCanvas");

            // Real HD-2D Character Portraits framed cleanly!
            var p1Frame = ArcadeUiKit.MakeBox(canvas.transform, "P1PortFrame", new Vector2(0.012f, 0.845f), new Vector2(0.082f, 0.975f), ArcadeUiKit.ColGold);
            _p1PortraitImg = ArcadeUiKit.MakeBox(p1Frame.transform, "P1Port", new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Color.white);
            _p1PortraitImg.preserveAspect = true;

            var p2Frame = ArcadeUiKit.MakeBox(canvas.transform, "P2PortFrame", new Vector2(0.918f, 0.845f), new Vector2(0.988f, 0.975f), ArcadeUiKit.ColCyan);
            _p2PortraitImg = ArcadeUiKit.MakeBox(p2Frame.transform, "P2Port", new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Color.white);
            _p2PortraitImg.preserveAspect = true;

            // Tri-Layered Health Bars
            ArcadeUiKit.MakeBox(canvas.transform, "P1HpBg", new Vector2(0.086f, 0.905f), new Vector2(0.45f, 0.958f), new Color(0.06f, 0.08f, 0.14f, 0.94f));
            _p1RedBar = ArcadeUiKit.MakeBar(canvas.transform, "P1Red", new Vector2(0.088f, 0.909f), new Vector2(0.448f, 0.954f), ArcadeUiKit.ColCrimson, Image.OriginHorizontal.Right);
            _p1HpBar = ArcadeUiKit.MakeBar(canvas.transform, "P1Hp", new Vector2(0.088f, 0.909f), new Vector2(0.448f, 0.954f), new Color(0.20f, 0.94f, 0.36f), Image.OriginHorizontal.Right);

            ArcadeUiKit.MakeBox(canvas.transform, "P2HpBg", new Vector2(0.55f, 0.905f), new Vector2(0.914f, 0.958f), new Color(0.06f, 0.08f, 0.14f, 0.94f));
            _p2RedBar = ArcadeUiKit.MakeBar(canvas.transform, "P2Red", new Vector2(0.552f, 0.909f), new Vector2(0.912f, 0.954f), ArcadeUiKit.ColCrimson, Image.OriginHorizontal.Left);
            _p2HpBar = ArcadeUiKit.MakeBar(canvas.transform, "P2Hp", new Vector2(0.552f, 0.909f), new Vector2(0.912f, 0.954f), new Color(0.20f, 0.94f, 0.36f), Image.OriginHorizontal.Left);

            // SFA3 Guard Power Gauges
            ArcadeUiKit.MakeBox(canvas.transform, "P1GBg", new Vector2(0.25f, 0.878f), new Vector2(0.45f, 0.897f), new Color(0.05f, 0.07f, 0.12f, 0.90f));
            _p1GuardBar = ArcadeUiKit.MakeBar(canvas.transform, "P1Guard", new Vector2(0.252f, 0.880f), new Vector2(0.448f, 0.895f), ArcadeUiKit.ColCyan, Image.OriginHorizontal.Right);
            ArcadeUiKit.MakeBox(canvas.transform, "P2GBg", new Vector2(0.55f, 0.878f), new Vector2(0.75f, 0.897f), new Color(0.05f, 0.07f, 0.12f, 0.90f));
            _p2GuardBar = ArcadeUiKit.MakeBar(canvas.transform, "P2Guard", new Vector2(0.552f, 0.880f), new Vector2(0.748f, 0.895f), ArcadeUiKit.ColCyan, Image.OriginHorizontal.Left);

            _p1NameTxt = ArcadeUiKit.MakeText(canvas.transform, "P1Name", "THE MOGUL", 22, TextAnchor.MiddleLeft, Color.white, new Vector2(0.086f, 0.86f), new Vector2(0.25f, 0.902f));
            _p2NameTxt = ArcadeUiKit.MakeText(canvas.transform, "P2Name", "THE BEAR TACTICIAN", 22, TextAnchor.MiddleRight, Color.white, new Vector2(0.75f, 0.86f), new Vector2(0.914f, 0.902f));

            BuildBenchBars(canvas.transform, true, _p1BenchHp, _p1BenchRed, _p1BenchTxt);
            BuildBenchBars(canvas.transform, false, _p2BenchHp, _p2BenchRed, _p2BenchTxt);

            ArcadeUiKit.MakeBox(canvas.transform, "TimerBox", new Vector2(0.46f, 0.868f), new Vector2(0.54f, 0.975f), new Color(0.06f, 0.08f, 0.18f, 0.95f));
            _timerTxt = ArcadeUiKit.MakeText(canvas.transform, "Timer", "99", 54, TextAnchor.MiddleCenter, ArcadeUiKit.ColGold, new Vector2(0.46f, 0.868f), new Vector2(0.54f, 0.975f));

            BuildSuperMeter(canvas.transform, true, out _p1SuperBar, _p1Pips, out _p1SuperLv);
            BuildSuperMeter(canvas.transform, false, out _p2SuperBar, _p2Pips, out _p2SuperLv);

            // Subtle bottom-center button (in empty gap between super bars) to open Options & Specials/Combos tab with mouse or ESC
            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnHudOptions", "OPCIONES\nCOMBOS (ESC)", 11, new Color(0.10f, 0.16f, 0.28f, 0.92f),
                new Vector2(0.448f, 0.018f), new Vector2(0.552f, 0.084f), () => OpenPauseMenu(1), null, false);

            _p1ComboTxt = ArcadeUiKit.MakeText(canvas.transform, "P1Combo", "", 36, TextAnchor.MiddleLeft, ArcadeUiKit.ColGold, new Vector2(0.02f, 0.56f), new Vector2(0.26f, 0.72f));
            _p1ComboTxt.raycastTarget = false;
            _p2ComboTxt = ArcadeUiKit.MakeText(canvas.transform, "P2Combo", "", 36, TextAnchor.MiddleRight, ArcadeUiKit.ColCyan, new Vector2(0.74f, 0.56f), new Vector2(0.98f, 0.72f));
            _p2ComboTxt.raycastTarget = false;

            // Dramatic Super Freeze HD Portrait Cut-in Banner (only during SuperFreeze pause)
            _superCutInRoot = ArcadeUiKit.MakeBox(canvas.transform, "SuperCutIn", new Vector2(0f, 0.34f), new Vector2(1f, 0.58f), new Color(0.04f, 0.06f, 0.15f, 0.85f)).gameObject;
            ArcadeUiKit.MakeBox(_superCutInRoot.transform, "CTop", new Vector2(0f, 0.94f), new Vector2(1f, 1f), ArcadeUiKit.ColGold);
            ArcadeUiKit.MakeBox(_superCutInRoot.transform, "CBot", new Vector2(0f, 0f), new Vector2(1f, 0.06f), ArcadeUiKit.ColCyan);
            _superCutInPortrait = ArcadeUiKit.MakeBox(_superCutInRoot.transform, "CPort", new Vector2(0.06f, 0.06f), new Vector2(0.28f, 0.94f), Color.white);
            _superCutInPortrait.preserveAspect = true;
            _superCutInText = ArcadeUiKit.MakeText(_superCutInRoot.transform, "CTxt", "HYPER COMBO!!", 62, TextAnchor.MiddleLeft, ArcadeUiKit.ColGold, new Vector2(0.30f, 0.10f), new Vector2(0.95f, 0.90f));
            _superCutInRoot.SetActive(false);

            // Clean Floating Announcer Text (ONLY for Round Start / K.O. — transparent, high-positioned, never blocks fighters or combos!)
            var banBg = ArcadeUiKit.MakeBox(canvas.transform, "KineticBanner", new Vector2(0.14f, 0.62f), new Vector2(0.86f, 0.78f), new Color(0f, 0f, 0f, 0f));
            banBg.raycastTarget = false;
            _bannerRoot = banBg.rectTransform;
            _bannerTitle = ArcadeUiKit.MakeText(banBg.transform, "BanMain", "ROUND 1 — FIGHT!", 64, TextAnchor.MiddleCenter, ArcadeUiKit.ColGold, new Vector2(0.02f, 0.28f), new Vector2(0.98f, 0.96f));
            _bannerTitle.raycastTarget = false;
            _bannerSub = ArcadeUiKit.MakeText(banBg.transform, "BanSub", "", 22, TextAnchor.MiddleCenter, Color.white, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.30f));
            _bannerSub.raycastTarget = false;
            banBg.gameObject.SetActive(false);

            // Top-Center Training Bar
            _trainingBar = new GameObject("TrainingLabBar");
            _trainingBar.transform.SetParent(canvas.transform, false);
            ArcadeUiKit.SetRect(_trainingBar.AddComponent<RectTransform>(), new Vector2(0.28f, 0.785f), new Vector2(0.72f, 0.840f));
            ArcadeUiKit.MakeArcadeButton(_trainingBar.transform, "TrHitbox", "HITBOXES", 15, new Color(0.12f, 0.52f, 0.32f, 0.92f), new Vector2(0f, 0f), new Vector2(0.24f, 1f), () => { GameSession25D.Instance.ShowHitboxVisualizer = !GameSession25D.Instance.ShowHitboxVisualizer; }, null, false);
            var dgBtn = ArcadeUiKit.MakeArcadeButton(_trainingBar.transform, "TrGuard", "DUMMY: NO GUARD", 14, new Color(0.54f, 0.24f, 0.58f, 0.92f), new Vector2(0.25f, 0f), new Vector2(0.55f, 1f), CycleDummyGuard, null, false);
            _dummyGuardBtnTxt = dgBtn.GetComponentInChildren<Text>();
            ArcadeUiKit.MakeArcadeButton(_trainingBar.transform, "TrMeter", "MAX METER", 15, new Color(0.16f, 0.44f, 0.74f, 0.92f), new Vector2(0.56f, 0f), new Vector2(0.77f, 1f), RefillAll, null, false);
            ArcadeUiKit.MakeArcadeButton(_trainingBar.transform, "TrReset", "RESET", 15, new Color(0.68f, 0.22f, 0.22f, 0.92f), new Vector2(0.78f, 0f), new Vector2(1f, 1f), StartNewMatch, null, false);
            _trainingBar.SetActive(GameSession25D.Instance.Mode == ArcadeMode25D.TrainingLab);

            BuildPauseAndVictoryOverlays(canvas.transform);
        }

        private void BuildBenchBars(Transform parent, bool isLeft, Image[] hpBars, Image[] redBars, Text[] labels)
        {
            for (int i = 0; i < 2; i++)
            {
                float yTop = 0.848f - i * 0.044f;
                float xMin = isLeft ? 0.086f : 0.734f;
                float xMax = isLeft ? 0.266f : 0.914f;
                var bg = ArcadeUiKit.MakeBox(parent, (isLeft ? "P1" : "P2") + $"Bench_{i}", new Vector2(xMin, yTop - 0.036f), new Vector2(xMax, yTop), new Color(0.04f, 0.06f, 0.12f, 0.86f));
                var orig = isLeft ? Image.OriginHorizontal.Left : Image.OriginHorizontal.Right;
                redBars[i] = ArcadeUiKit.MakeBar(bg.transform, "Red", new Vector2(0.02f, 0.08f), new Vector2(0.98f, 0.36f), ArcadeUiKit.ColCrimson, orig);
                hpBars[i] = ArcadeUiKit.MakeBar(bg.transform, "Hp", new Vector2(0.02f, 0.08f), new Vector2(0.98f, 0.36f), isLeft ? ArcadeUiKit.ColGold : ArcadeUiKit.ColCyan, orig);
                labels[i] = ArcadeUiKit.MakeText(bg.transform, "Lbl", "TEAM", 13, isLeft ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, Color.white, new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.98f));
            }
        }

        private void BuildSuperMeter(Transform parent, bool isLeft, out Image fill, Image[] pips, out Text lvTxt)
        {
            Color col = isLeft ? ArcadeUiKit.ColGold : ArcadeUiKit.ColCyan;
            float x0 = isLeft ? 0.08f : 0.56f;
            float x1 = isLeft ? 0.44f : 0.92f;
            float pipW = (x1 - x0 - 0.02f) / 5f;
            for (int i = 0; i < 5; i++)
            {
                int vi = isLeft ? i : (4 - i);
                float px = x0 + vi * (pipW + 0.005f);
                pips[i] = ArcadeUiKit.MakeBox(parent, (isLeft ? "P1" : "P2") + $"Pip{i}", new Vector2(px, 0.068f), new Vector2(px + pipW, 0.088f), new Color(0.14f, 0.18f, 0.26f, 0.92f));
            }
            ArcadeUiKit.MakeBox(parent, (isLeft ? "P1" : "P2") + "SBg", new Vector2(x0, 0.026f), new Vector2(x1, 0.060f), new Color(0.05f, 0.08f, 0.16f, 0.94f));
            fill = ArcadeUiKit.MakeBar(parent, (isLeft ? "P1" : "P2") + "SFill", new Vector2(x0 + 0.003f, 0.029f), new Vector2(x1 - 0.003f, 0.057f), col, isLeft ? Image.OriginHorizontal.Left : Image.OriginHorizontal.Right);
            lvTxt = ArcadeUiKit.MakeText(parent, (isLeft ? "P1" : "P2") + "Lv", "LV 1", 32, TextAnchor.MiddleCenter, col,
                isLeft ? new Vector2(0.01f, 0.02f) : new Vector2(0.925f, 0.02f), isLeft ? new Vector2(0.076f, 0.09f) : new Vector2(0.992f, 0.09f));
        }

        private void BuildPauseAndVictoryOverlays(Transform root)
        {
            _pauseOverlay = ArcadeUiKit.MakeBox(root, "PauseOverlay", Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.10f, 0.93f)).gameObject;
            var pBox = ArcadeUiKit.MakeBox(_pauseOverlay.transform, "PBox", new Vector2(0.06f, 0.07f), new Vector2(0.94f, 0.93f), Color.white, PanelEsportsSprite);
            ArcadeUiKit.MakeText(pBox.transform, "PTit", "MENÚ DE PAUSA Y OPCIONES  //  CLASH OF POWERS 3v3", 30, TextAnchor.MiddleCenter, ArcadeUiKit.ColGold, new Vector2(0.04f, 0.90f), new Vector2(0.96f, 0.985f));

            // Top Tab Selector Strip: [OPCIONES Y CONTROLES]  |  [ESPECIALES Y COMBOS POR PERSONAJE]
            var tabOptBtn = ArcadeUiKit.MakeArcadeButton(pBox.transform, "TabBtnOptions", "OPCIONES Y CONTROLES", 18, new Color(0.14f, 0.22f, 0.36f),
                new Vector2(0.04f, 0.825f), new Vector2(0.49f, 0.895f), () => SelectPauseTab(0), null, false);
            _tabOptionsBtnImg = tabOptBtn.GetComponent<Image>();

            var tabMovesBtn = ArcadeUiKit.MakeArcadeButton(pBox.transform, "TabBtnSpecialsCombos", "★ ESPECIALES Y COMBOS (POR PERSONAJE)", 18, new Color(0.78f, 0.54f, 0.08f),
                new Vector2(0.51f, 0.825f), new Vector2(0.96f, 0.895f), () => SelectPauseTab(1), null, false);
            _tabMovesBtnImg = tabMovesBtn.GetComponent<Image>();

            // === TAB 0: OPCIONES DE AUDIO, HITBOXES Y CONTROLES GENERALES ===
            _pauseTabOptionsPanel = ArcadeUiKit.MakeBox(pBox.transform, "TabOptionsPanel", new Vector2(0.04f, 0.155f), new Vector2(0.96f, 0.815f), new Color(0.04f, 0.06f, 0.13f, 0.92f)).gameObject;
            var s = GameSession25D.Instance;

            _optMasterTxt = ArcadeUiKit.MakeText(_pauseTabOptionsPanel.transform, "OptMaster", "", 20, TextAnchor.MiddleLeft, Color.white, new Vector2(0.04f, 0.80f), new Vector2(0.40f, 0.92f));
            ArcadeUiKit.MakeArcadeButton(_pauseTabOptionsPanel.transform, "OptMMinus", "-", 22, new Color(0.20f, 0.30f, 0.46f), new Vector2(0.42f, 0.81f), new Vector2(0.49f, 0.91f), () => AdjustAudioOption(0, -0.1f), null, false);
            ArcadeUiKit.MakeArcadeButton(_pauseTabOptionsPanel.transform, "OptMPlus", "+", 22, new Color(0.20f, 0.30f, 0.46f), new Vector2(0.50f, 0.81f), new Vector2(0.57f, 0.91f), () => AdjustAudioOption(0, 0.1f), null, false);

            _optBgmTxt = ArcadeUiKit.MakeText(_pauseTabOptionsPanel.transform, "OptBgm", "", 20, TextAnchor.MiddleLeft, ArcadeUiKit.ColGold, new Vector2(0.04f, 0.65f), new Vector2(0.40f, 0.77f));
            ArcadeUiKit.MakeArcadeButton(_pauseTabOptionsPanel.transform, "OptBMinus", "-", 22, new Color(0.20f, 0.30f, 0.46f), new Vector2(0.42f, 0.66f), new Vector2(0.49f, 0.76f), () => AdjustAudioOption(1, -0.1f), null, false);
            ArcadeUiKit.MakeArcadeButton(_pauseTabOptionsPanel.transform, "OptBPlus", "+", 22, new Color(0.20f, 0.30f, 0.46f), new Vector2(0.50f, 0.66f), new Vector2(0.57f, 0.76f), () => AdjustAudioOption(1, 0.1f), null, false);

            _optSfxTxt = ArcadeUiKit.MakeText(_pauseTabOptionsPanel.transform, "OptSfx", "", 20, TextAnchor.MiddleLeft, ArcadeUiKit.ColCyan, new Vector2(0.04f, 0.50f), new Vector2(0.40f, 0.62f));
            ArcadeUiKit.MakeArcadeButton(_pauseTabOptionsPanel.transform, "OptSMinus", "-", 22, new Color(0.20f, 0.30f, 0.46f), new Vector2(0.42f, 0.51f), new Vector2(0.49f, 0.61f), () => AdjustAudioOption(2, -0.1f), null, false);
            ArcadeUiKit.MakeArcadeButton(_pauseTabOptionsPanel.transform, "OptSPlus", "+", 22, new Color(0.20f, 0.30f, 0.46f), new Vector2(0.50f, 0.51f), new Vector2(0.57f, 0.61f), () => AdjustAudioOption(2, 0.1f), null, false);

            _optHitboxTxt = ArcadeUiKit.MakeText(_pauseTabOptionsPanel.transform, "OptHitbox", "", 19, TextAnchor.MiddleLeft, ArcadeUiKit.ColMint, new Vector2(0.61f, 0.74f), new Vector2(0.96f, 0.90f));
            ArcadeUiKit.MakeArcadeButton(_pauseTabOptionsPanel.transform, "OptHitboxTog", "ACTIVAR / OCULTAR HITBOXES", 15, new Color(0.14f, 0.48f, 0.36f),
                new Vector2(0.61f, 0.58f), new Vector2(0.95f, 0.72f), () =>
                {
                    GameSession25D.Instance.ShowHitboxVisualizer = !GameSession25D.Instance.ShowHitboxVisualizer;
                    RefreshPauseOptionsText();
                }, null, false);

            ArcadeUiKit.MakeText(_pauseTabOptionsPanel.transform, "OptControlsLegend",
                "MAPA DE CONTROLES (TECLADO Y MANDO)\n" +
                "• 1P TECLADO:  W/A/S/D Mover y Saltar  |  U/Z = Ligero (L)  |  I/X = Medio (M)  |  O/C = Fuerte (H)  |  J/V = Launcher (S)\n" +
                "               K/Q = Asistencia 1 (Mantener = Cambio)  |  L/E = Asistencia 2  |  Shift Izq / H = Roll Evasivo\n" +
                "• 2P TECLADO:  Flechas Mover  |  Num1/N = L  |  Num2/M = M  |  Num3/, = H  |  Num0/. = S  |  Num4/Num5 = A1/A2  |  Num6/CtrlDer = Roll\n" +
                "• MANDO (PAD): Stick/D-Pad Mover  |  X/□ = L  |  Y/△ = M  |  B/○ = H  |  A/✕ = S  |  LB/RB = A1/A2  |  LT = Roll  |  Start = Pausa\n" +
                "• MECÁNICAS 3v3:  L+M = Dash / Pushblock  |  L+M+H+S = Factor Viral  |  A1/A2 en Hyper = DHC  |  A1+A2 (3 Barras) = Team Hyper!",
                16, TextAnchor.UpperLeft, new Color(0.88f, 0.95f, 1f), new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.45f));

            // === TAB 1: GOLPES ESPECIALES Y COMBOS ÚNICOS POR PERSONAJE ===
            _pauseTabMovesPanel = ArcadeUiKit.MakeBox(pBox.transform, "TabMovesPanel", new Vector2(0.04f, 0.155f), new Vector2(0.96f, 0.815f), new Color(0.04f, 0.06f, 0.13f, 0.92f)).gameObject;

            // Squad Bar: 6 buttons for the 3v3 fighters in the current match + Prev/Next roster browser!
            float sqW = 0.132f;
            for (int i = 0; i < 6; i++)
            {
                int slotGlobal = i;
                float x0 = 0.015f + i * (sqW + 0.008f) + (i >= 3 ? 0.014f : 0f);
                var sqBtn = ArcadeUiKit.MakeArcadeButton(_pauseTabMovesPanel.transform, $"SquadTab_{i}", i < 3 ? $"1P·{i + 1}" : $"2P·{i - 2}", 12,
                    i < 3 ? new Color(0.32f, 0.24f, 0.08f) : new Color(0.08f, 0.24f, 0.36f),
                    new Vector2(x0, 0.875f), new Vector2(x0 + sqW, 0.980f), () => InspectMatchFighterSlot(slotGlobal), null, false);
                _squadPickBtnImgs[i] = sqBtn.GetComponent<Image>();
                _squadPickBtnTxts[i] = sqBtn.GetComponentInChildren<Text>();
            }
            ArcadeUiKit.MakeArcadeButton(_pauseTabMovesPanel.transform, "BtnPrevRoster", "<", 18, new Color(0.18f, 0.22f, 0.34f),
                new Vector2(0.875f, 0.875f), new Vector2(0.925f, 0.980f), () => InspectRosterOffset(-1), null, false);
            ArcadeUiKit.MakeArcadeButton(_pauseTabMovesPanel.transform, "BtnNextRoster", ">", 18, new Color(0.18f, 0.22f, 0.34f),
                new Vector2(0.930f, 0.875f), new Vector2(0.985f, 0.980f), () => InspectRosterOffset(1), null, false);

            // Left Fighter Card (Portrait + Name + Archetype + Unique Trait)
            var leftCard = ArcadeUiKit.MakeBox(_pauseTabMovesPanel.transform, "MovesLeftCard", new Vector2(0.015f, 0.03f), new Vector2(0.275f, 0.855f), new Color(0.06f, 0.09f, 0.18f, 0.95f));
            _movesPortraitImg = ArcadeUiKit.MakeBox(leftCard.transform, "MovesPort", new Vector2(0.06f, 0.38f), new Vector2(0.94f, 0.96f), Color.white);
            _movesPortraitImg.preserveAspect = true;
            _movesHeaderTxt = ArcadeUiKit.MakeText(leftCard.transform, "MovesHeroInfo", "", 15, TextAnchor.UpperCenter, ArcadeUiKit.ColGold, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.37f));

            // Right Column Top: Special Moves & Hypers Table with Exact Keys & Gamepad Buttons
            var specCard = ArcadeUiKit.MakeBox(_pauseTabMovesPanel.transform, "MovesSpecCard", new Vector2(0.288f, 0.315f), new Vector2(0.985f, 0.855f), new Color(0.05f, 0.08f, 0.16f, 0.95f));
            _movesSpecialsTxt = ArcadeUiKit.MakeText(specCard.transform, "MovesSpecTxt", "", 15, TextAnchor.UpperLeft, Color.white, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.97f));

            // Right Column Bottom: Highlighted Custom Combo Card with Exact Keyboard & Gamepad Sequences!
            var comboCard = ArcadeUiKit.MakeBox(_pauseTabMovesPanel.transform, "MovesComboCard", new Vector2(0.288f, 0.03f), new Vector2(0.985f, 0.300f), new Color(0.14f, 0.10f, 0.04f, 0.96f));
            ArcadeUiKit.MakeBox(comboCard.transform, "ComboAccent", new Vector2(0f, 0.94f), new Vector2(1f, 1f), ArcadeUiKit.ColGold);
            _movesComboTxt = ArcadeUiKit.MakeText(comboCard.transform, "MovesComboTxt", "", 15, TextAnchor.UpperLeft, new Color(1f, 0.95f, 0.78f), new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.91f));

            // Bottom Action Buttons
            ArcadeUiKit.MakeArcadeButton(pBox.transform, "BtnRes", "REANUDAR (ESC)", 20, ArcadeUiKit.ColMint, new Vector2(0.04f, 0.035f), new Vector2(0.34f, 0.135f), ClosePauseMenu, CardGoldSprite);
            ArcadeUiKit.MakeArcadeButton(pBox.transform, "BtnSel", "SELECCIÓN 3v3", 20, new Color(0.18f, 0.40f, 0.72f), new Vector2(0.36f, 0.035f), new Vector2(0.64f, 0.135f), () => GameSession25D.Instance.LoadScene(GameSession25D.SceneCharSelect), CardDarkSprite);
            ArcadeUiKit.MakeArcadeButton(pBox.transform, "BtnMenu", "MENÚ PRINCIPAL", 20, ArcadeUiKit.ColCrimson, new Vector2(0.66f, 0.035f), new Vector2(0.96f, 0.135f), () => GameSession25D.Instance.LoadScene(GameSession25D.SceneMainMenu), CardDarkSprite);

            RefreshPauseOptionsText();
            SelectPauseTab(1);
            _pauseOverlay.SetActive(false);

            _victoryOverlay = ArcadeUiKit.MakeBox(root, "VictoryOverlay", Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.10f, 0.90f)).gameObject;
            var vBox = ArcadeUiKit.MakeBox(_victoryOverlay.transform, "VBox", new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.86f), Color.white, PanelEsportsSprite);
            _victoryPortraitImg = ArcadeUiKit.MakeBox(vBox.transform, "VPort", new Vector2(0.05f, 0.12f), new Vector2(0.42f, 0.88f), Color.white);
            _victoryPortraitImg.preserveAspect = true;
            _victoryTitleTxt = ArcadeUiKit.MakeText(vBox.transform, "VTit", "TEAM 1 VICTORY!!", 56, TextAnchor.MiddleLeft, ArcadeUiKit.ColGold, new Vector2(0.46f, 0.68f), new Vector2(0.95f, 0.88f));
            _victoryQuoteTxt = ArcadeUiKit.MakeText(vBox.transform, "VQuote", "", 24, TextAnchor.UpperLeft, Color.white, new Vector2(0.46f, 0.30f), new Vector2(0.95f, 0.65f));
            ArcadeUiKit.MakeArcadeButton(vBox.transform, "BtnRem", "REMATCH", 22, ArcadeUiKit.ColCrimson, new Vector2(0.46f, 0.10f), new Vector2(0.61f, 0.22f), StartNewMatch, CardGoldSprite);
            ArcadeUiKit.MakeArcadeButton(vBox.transform, "BtnVSel", "SELECT", 22, new Color(0.18f, 0.42f, 0.74f), new Vector2(0.63f, 0.10f), new Vector2(0.78f, 0.22f), () => GameSession25D.Instance.LoadScene(GameSession25D.SceneCharSelect), CardDarkSprite);
            ArcadeUiKit.MakeArcadeButton(vBox.transform, "BtnVMenu", "MENU", 22, new Color(0.24f, 0.26f, 0.36f), new Vector2(0.80f, 0.10f), new Vector2(0.95f, 0.22f), () => GameSession25D.Instance.LoadScene(GameSession25D.SceneMainMenu), CardDarkSprite);
            _victoryOverlay.SetActive(false);
        }

        private void CycleDummyGuard()
        {
            var s = GameSession25D.Instance;
            s.DummyGuard = (TrainingDummyGuardMode)(((int)s.DummyGuard + 1) % 3);
            _dummyGuardBtnTxt.text = s.DummyGuard == TrainingDummyGuardMode.NoGuard ? "DUMMY: NO GUARD"
                : (s.DummyGuard == TrainingDummyGuardMode.GuardAll ? "DUMMY: GUARD ALL" : "DUMMY: AUTO-BLOCK");
        }

        private void RefillAll()
        {
            if (Sim == null) return;
            for (int i = 0; i < 3; i++)
            {
                ref var m1 = ref TeamState.GetSlot(ref Sim.State.Team1, i);
                m1.IsAlive = true; m1.CurrentHealth = m1.MaxHealth; m1.RedRecoverableHealth = m1.MaxHealth; m1.GuardGauge = SimulationRunner.GuardGaugeMax;
                ref var m2 = ref TeamState.GetSlot(ref Sim.State.Team2, i);
                m2.IsAlive = true; m2.CurrentHealth = m2.MaxHealth; m2.RedRecoverableHealth = m2.MaxHealth; m2.GuardGauge = SimulationRunner.GuardGaugeMax;
            }
            Sim.State.Team1.SuperMeter = SimulationRunner.MaxSuperMeter;
            Sim.State.Team2.SuperMeter = SimulationRunner.MaxSuperMeter;
            Sim.State.RoundTimerFrames = SimulationRunner.MaxRoundSeconds * 60;
        }

        public void TriggerKineticBanner(string title, string sub, Color col, float dur = 1.15f)
        {
            if (_bannerRoot == null) return;
            _bannerRoot.gameObject.SetActive(true);
            _bannerTitle.text = title;
            _bannerTitle.color = col;
            _bannerSub.text = sub;
            _bannerDuration = dur;
            _bannerTimer = dur;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool pauseToggle = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            if (IsBattleActive && pauseToggle)
            {
                if (IsPaused) ClosePauseMenu();
                else OpenPauseMenu(_activePauseTab);
            }

            if (IsPaused)
            {
                if ((kb != null && kb.tabKey.wasPressedThisFrame) || (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)))
                    SelectPauseTab(1 - _activePauseTab);
                else if (_activePauseTab == 1)
                {
                    if ((kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)) || (pad != null && pad.dpad.left.wasPressedThisFrame))
                        InspectRosterOffset(-1);
                    else if ((kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)) || (pad != null && pad.dpad.right.wasPressedThisFrame))
                        InspectRosterOffset(1);
                }
            }

            UpdateKineticBanner();
            if (!IsBattleActive || IsPaused || Sim == null) return;

            // Cinematic Slow-Motion K.O. Final Fall Sequence (loser arcs backward & lands flat on back!)
            if (_koFinale.Active)
            {
                bool finished = _koFinale.Step(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
                if (_koFinale.JustHitGroundThisStep)
                {
                    Vector3 gPos = new Vector3(_koFinale.PosX, 0.08f, -0.2f);
                    Vfx?.SpawnHitspark(gPos, !_koFinale.GroundedFinal);
                    SmartCamera?.TriggerImpactImpulse(_koFinale.GroundedFinal ? 0.14f : 0.28f, 0.16f, _koFinale.GroundedFinal ? 0.15f : 0.35f);
                    Audio?.PlaySimEvent(_koFinale.GroundedFinal ? SimEventKind.HitLight : SimEventKind.HitHeavy);
                }
                SyncKoSlowMoScene();
                if (finished) ShowVictoryScreen();
                return;
            }

            if (_roundIntroLock > 0f)
            {
                _roundIntroLock -= Time.deltaTime;
                SyncHD2DVisualsAndHUD();
                return;
            }

            _accum += Mathf.Min(Time.deltaTime, 0.05f);
            while (_accum >= StepDt)
            {
                _accum -= StepDt;
                Step60Hz();
            }

            SyncHD2DVisualsAndHUD();
        }

        private void Step60Hz()
        {
            var session = GameSession25D.Instance;
            var p1In = new PlayerFrameInput { Frame = Sim.State.Frame + 1, Buttons = ReadP1() };
            PlayerFrameInput p2In;

            if (session.Mode == ArcadeMode25D.Versus3v3Local2P)
            {
                p2In = new PlayerFrameInput { Frame = Sim.State.Frame + 1, Buttons = ReadP2() };
            }
            else if (session.Mode == ArcadeMode25D.TrainingLab)
            {
                var p2Pt = Sim.State.Team2.GetActivePointCopy();
                InputButtons backDir = p2Pt.FacingSign > 0 ? InputButtons.Left : InputButtons.Right;
                bool holdBlock = session.DummyGuard == TrainingDummyGuardMode.GuardAll ||
                                 (session.DummyGuard == TrainingDummyGuardMode.AutoBlockAfterFirstHit && Sim.State.Team1.ComboHitCount >= 1);
                p2In = new PlayerFrameInput { Frame = Sim.State.Frame + 1, Buttons = holdBlock ? backDir : InputButtons.None };
            }
            else
            {
                p2In = _cpuP2.ComputeInput(Sim.State, 1, session.Mode == ArcadeMode25D.ArcadeTower ? 3 : 2);
            }

            Sim.StepFrame(p1In, p2In);

            if (session.Mode == ArcadeMode25D.TrainingLab)
            {
                Sim.State.RoundTimerFrames = SimulationRunner.MaxRoundSeconds * 60;
                if (Sim.State.Team1.ComboHitCount == 0)
                {
                    ref var d = ref TeamState.GetActivePoint(ref Sim.State.Team2);
                    if (d.CurrentHealth < d.MaxHealth) d.CurrentHealth = Mathf.Min(d.MaxHealth, d.CurrentHealth + 14000);
                }
            }

            HandleSimEvents();
        }

        private void HandleSimEvents()
        {
            for (int i = 0; i < Sim.FrameEvents.Count; i++)
            {
                var ev = Sim.FrameEvents[i];
                Audio?.PlaySimEvent(ev.Kind);
                Vector3 wp = new Vector3(ev.WorldPos.X.ToFloat(), ev.WorldPos.Y.ToFloat(), -0.35f);

                switch (ev.Kind)
                {
                    case SimEventKind.FirstAttack:
                        break;
                    case SimEventKind.HitLight:
                        Vfx?.SpawnHitspark(wp, false);
                        SmartCamera?.TriggerImpactImpulse(0.09f, 0.07f, 0.12f);
                        break;
                    case SimEventKind.HitHeavy:
                    case SimEventKind.Launcher:
                    case SimEventKind.WallBounce:
                    case SimEventKind.GroundBounce:
                        Vfx?.SpawnHitspark(wp, true);
                        SmartCamera?.TriggerImpactImpulse(0.24f, 0.16f, 0.50f);
                        _stageCtrl?.TriggerImpactFlash(0.28f);
                        break;
                    case SimEventKind.Block:
                    case SimEventKind.Pushblock:
                        Vfx?.SpawnBlockspark(wp);
                        break;
                    case SimEventKind.GuardCrush:
                        SmartCamera?.TriggerImpactImpulse(0.32f, 0.24f, 0.65f);
                        _stageCtrl?.TriggerImpactFlash(0.45f);
                        break;
                    case SimEventKind.ProjectileClash:
                        Vfx?.SpawnSuperFlash(wp, Color.white);
                        break;
                    case SimEventKind.SuperFlash:
                        Vfx?.SpawnSuperFlash(wp, ev.TeamIndex == 0 ? ArcadeUiKit.ColGold : ArcadeUiKit.ColCyan);
                        SmartCamera?.TriggerImpactImpulse(0.34f, 0.28f, 0.75f);
                        _stageCtrl?.TriggerImpactFlash(0.55f);
                        break;
                    case SimEventKind.DelayedHyperCombo:
                        SmartCamera?.TriggerImpactImpulse(0.38f, 0.30f, 0.80f);
                        _stageCtrl?.TriggerImpactFlash(0.60f);
                        break;
                    case SimEventKind.TeamHyperCombo:
                        SmartCamera?.TriggerImpactImpulse(0.45f, 0.38f, 0.90f);
                        _stageCtrl?.TriggerImpactFlash(0.70f);
                        break;
                    case SimEventKind.CharacterKO:
                        SmartCamera?.TriggerImpactImpulse(0.40f, 0.32f, 0.70f);
                        break;
                    case SimEventKind.MatchEnd:
                        BeginKoSlowMoFinale();
                        break;
                }
            }
        }

        private void BeginKoSlowMoFinale()
        {
            var st = Sim.State;
            if (st.Outcome == MatchOutcome.Draw)
            {
                TriggerKineticBanner("DOUBLE K.O.!!", "DRAW MATCH!", ArcadeUiKit.ColGold, 1.8f);
                ShowVictoryScreen();
                return;
            }

            int losingTeamIdx = st.Outcome == MatchOutcome.Team1Wins ? 1 : 0;
            FighterMemberState loser = losingTeamIdx == 0 ? st.Team1.GetActivePointCopy() : st.Team2.GetActivePointCopy();
            FighterMemberState winner = losingTeamIdx == 0 ? st.Team2.GetActivePointCopy() : st.Team1.GetActivePointCopy();
            float knockDir = (loser.Position.X.ToFloat() >= winner.Position.X.ToFloat()) ? 1f : -1f;

            _koFinale.Begin(losingTeamIdx, loser.Position.X.ToFloat(), loser.Position.Y.ToFloat(), loser.FacingSign, knockDir);

            bool hyperFinish = winner.ActiveMoveKind == MoveKind.HyperLv1A || winner.ActiveMoveKind == MoveKind.HyperLv1B || winner.ActiveMoveKind == MoveKind.HyperLv3;
            TriggerKineticBanner(
                hyperFinish ? "HYPER COMBO FINISH!!" : "K.O.!!",
                "FINAL KNOCKOUT!",
                hyperFinish ? ArcadeUiKit.ColCrimson : ArcadeUiKit.ColGold,
                2.2f);
            SmartCamera?.TriggerImpactImpulse(0.46f, 0.34f, 0.85f);
            _stageCtrl?.TriggerImpactFlash(0.85f);
            Audio?.PlaySimEvent(SimEventKind.CharacterKO);
        }

        private void SyncKoSlowMoScene()
        {
            var s = Sim.State;
            int winIdx = _koFinale.LosingTeamIndex == 0 ? 1 : 0;
            FighterMemberState winner = winIdx == 0 ? s.Team1.GetActivePointCopy() : s.Team2.GetActivePointCopy();
            int p1Act = s.Team1.ActivePointIndex;
            int p2Act = s.Team2.ActivePointIndex;

            for (int i = 0; i < 3; i++)
            {
                if (i != p1Act) _team1Rigs[i].gameObject.SetActive(false);
                if (i != p2Act) _team2Rigs[i].gameObject.SetActive(false);
            }

            if (_koFinale.LosingTeamIndex == 0)
            {
                _team1Rigs[p1Act].SyncKoSlowMoVisual(_koFinale, Vfx);
                _team2Rigs[p2Act].SyncWinnerVictoryVisual(winner, _koFinale.Elapsed);
            }
            else
            {
                _team2Rigs[p2Act].SyncKoSlowMoVisual(_koFinale, Vfx);
                _team1Rigs[p1Act].SyncWinnerVictoryVisual(winner, _koFinale.Elapsed);
            }

            // Dramatic camera zoom focusing tightly on the slow-motion falling loser!
            Vector3 loserPos = new Vector3(_koFinale.PosX, _koFinale.PosY, 0f);
            Vector3 winnerPos = new Vector3(winner.Position.X.ToFloat(), 0f, 0f);
            Vector3 focusA = Vector3.Lerp(winnerPos, loserPos, 0.65f);
            bool dramaticDark = _koFinale.Phase == KoFallPhase.ImpactFreeze || _koFinale.Phase == KoFallPhase.SlowMoAscent;
            SmartCamera?.UpdateTracking(focusA, loserPos, dramaticDark, _koFinale.LoserFacingSign);
            if (_stageCtrl != null && SmartCamera != null)
                _stageCtrl.SyncStage(SmartCamera.transform.position.x, dramaticDark);

            // Keep HUD synced showing 0 HP on defeated team
            FighterMemberState p1 = s.Team1.GetActivePointCopy();
            FighterMemberState p2 = s.Team2.GetActivePointCopy();
            _p1HpBar.fillAmount = Mathf.Clamp01((float)p1.CurrentHealth / Mathf.Max(1, p1.MaxHealth));
            _p2HpBar.fillAmount = Mathf.Clamp01((float)p2.CurrentHealth / Mathf.Max(1, p2.MaxHealth));
        }

        private void ShowVictoryScreen()
        {
            IsBattleActive = false;
            var st = Sim.State;
            bool t1Won = st.Outcome != MatchOutcome.Team2Wins;
            int winId = t1Won ? st.Team1.GetActivePointCopy().CharacterId : st.Team2.GetActivePointCopy().CharacterId;
            var preset = ArticulatedFighterBuilder.GetPreset(winId);
            if (_victoryPortraitImg != null && ArtCatalog != null) _victoryPortraitImg.sprite = ArtCatalog.GetPortrait(winId);
            _victoryTitleTxt.text = t1Won ? "TEAM 1 VICTORY!!" : "TEAM 2 VICTORY!!";
            _victoryTitleTxt.color = t1Won ? ArcadeUiKit.ColGold : ArcadeUiKit.ColCyan;
            _victoryQuoteTxt.text = $"{preset.Quotes[st.Frame % preset.Quotes.Length]}\n\n" +
                $"MVP: {preset.DisplayName}  |  Max Combo: P1 {st.Team1.MaxComboAchieved} Hits vs P2 {st.Team2.MaxComboAchieved} Hits";
            _victoryOverlay.SetActive(true);
            Audio?.PlayMusic(MusicTrackKind.Victory);
        }

        private void SyncHD2DVisualsAndHUD()
        {
            var s = Sim.State;
            bool hitstop = s.GlobalHitstopFrames > 0 || s.SuperFreezeFrames > 0;
            bool showBoxes = GameSession25D.Instance.ShowHitboxVisualizer;

            for (int i = 0; i < 3; i++)
            {
                bool vis1 = i == s.Team1.ActivePointIndex || i == s.Team1.ActiveAssistIndex;
                _team1Rigs[i].SyncFromSim(s.Team1.GetSlotCopy(i), s.Team1.FactorViralFramesRemaining > 0, hitstop, showBoxes, Vfx, vis1);

                bool vis2 = i == s.Team2.ActivePointIndex || i == s.Team2.ActiveAssistIndex;
                _team2Rigs[i].SyncFromSim(s.Team2.GetSlotCopy(i), s.Team2.FactorViralFramesRemaining > 0, hitstop, showBoxes, Vfx, vis2);
            }

            // Sync HD-2D Energy Projectiles with each character's unique palette/rim tint!
            for (int i = 0; i < 4; i++)
            {
                var pr = s.GetProjectileCopy(i);
                var sr = _projRenderers[i];
                sr.gameObject.SetActive(pr.Active);
                if (pr.Active && ArtCatalog != null)
                {
                    sr.sprite = (pr.OwnerCharId % 2 == 0) ? ArtCatalog.ProjGoldBlast : ArtCatalog.ProjIceWave;
                    var ownerPt = pr.OwnerTeam == 0 ? s.Team1.GetActivePointCopy() : s.Team2.GetActivePointCopy();
                    Color projCol = FighterPaletteCatalog.GetVariant(pr.OwnerCharId, ownerPt.PaletteIndex).RimColor;
                    sr.color = Color.Lerp(Color.white, projCol, 0.45f);
                    float dir = pr.VelocityX.Raw >= 0 ? 1f : -1f;
                    float sc = pr.IsHyper ? 1.45f : 0.85f;
                    sr.transform.position = new Vector3(pr.Position.X.ToFloat(), pr.Position.Y.ToFloat(), -0.1f);
                    sr.transform.localScale = new Vector3(dir * sc, sc, 1f);
                }
            }

            var p1 = s.Team1.GetActivePointCopy();
            var p2 = s.Team2.GetActivePointCopy();
            SmartCamera?.UpdateTracking(
                new Vector3(p1.Position.X.ToFloat(), p1.Position.Y.ToFloat(), 0f),
                new Vector3(p2.Position.X.ToFloat(), p2.Position.Y.ToFloat(), 0f),
                s.SuperFreezeFrames > 0,
                s.SuperFreezeTeam == 0 ? 1 : -1);

            if (_stageCtrl != null && SmartCamera != null)
                _stageCtrl.SyncStage(SmartCamera.transform.position.x, s.SuperFreezeFrames > 0);

            // Real HD Portraits & HUD bars
            var pr1 = ArticulatedFighterBuilder.GetPreset(p1.CharacterId);
            var pr2 = ArticulatedFighterBuilder.GetPreset(p2.CharacterId);
            _p1NameTxt.text = pr1.DisplayName;
            _p2NameTxt.text = pr2.DisplayName;
            if (ArtCatalog != null)
            {
                _p1PortraitImg.sprite = ArtCatalog.GetPortrait(p1.CharacterId);
                _p2PortraitImg.sprite = ArtCatalog.GetPortrait(p2.CharacterId);
            }
            _p1PortraitImg.color = p1.FlashFrames > 0 ? new Color(1f, 0.35f, 0.35f) : Color.white;
            _p2PortraitImg.color = p2.FlashFrames > 0 ? new Color(1f, 0.35f, 0.35f) : Color.white;

            _p1HpBar.fillAmount = Mathf.Clamp01((float)p1.CurrentHealth / Mathf.Max(1, p1.MaxHealth));
            _p1RedBar.fillAmount = Mathf.Clamp01((float)p1.RedRecoverableHealth / Mathf.Max(1, p1.MaxHealth));
            _p2HpBar.fillAmount = Mathf.Clamp01((float)p2.CurrentHealth / Mathf.Max(1, p2.MaxHealth));
            _p2RedBar.fillAmount = Mathf.Clamp01((float)p2.RedRecoverableHealth / Mathf.Max(1, p2.MaxHealth));
            _p1GuardBar.fillAmount = Mathf.Clamp01((float)p1.GuardGauge / SimulationRunner.GuardGaugeMax);
            _p2GuardBar.fillAmount = Mathf.Clamp01((float)p2.GuardGauge / SimulationRunner.GuardGaugeMax);

            SyncBenchHUD(s.Team1, _p1BenchHp, _p1BenchRed, _p1BenchTxt);
            SyncBenchHUD(s.Team2, _p2BenchHp, _p2BenchRed, _p2BenchTxt);
            SyncSuperHUD(s.Team1.SuperMeter, _p1SuperBar, _p1Pips, _p1SuperLv, ArcadeUiKit.ColGold);
            SyncSuperHUD(s.Team2.SuperMeter, _p2SuperBar, _p2Pips, _p2SuperLv, ArcadeUiKit.ColCyan);

            _timerTxt.text = Mathf.Clamp(s.RoundTimerFrames / 60, 0, 99).ToString("00");
            _p1ComboTxt.text = s.Team1.ComboHitCount >= 2 ? $"{s.Team1.ComboHitCount} HITS!\n{GetHypeCallout(s.Team1.ComboHitCount)}" : "";
            _p2ComboTxt.text = s.Team2.ComboHitCount >= 2 ? $"{s.Team2.ComboHitCount} HITS!\n{GetHypeCallout(s.Team2.ComboHitCount)}" : "";

            // Super Cut-in Portrait Banner during SuperFreeze!
            bool showCut = s.SuperFreezeFrames > 0;
            if (_superCutInRoot != null)
            {
                _superCutInRoot.SetActive(showCut);
                if (showCut && ArtCatalog != null)
                {
                    var caster = s.SuperFreezeTeam == 0 ? p1 : p2;
                    ref readonly var cSpec = ref FighterRosterCatalog.Get(caster.CharacterId);
                    string moveTitle = cSpec.TryGetMove(caster.ActiveMoveKind, out SimMoveSpec hMove) ? hMove.Name.ToUpper() : "HYPER COMBO!!";
                    _superCutInPortrait.sprite = ArtCatalog.GetPortrait(caster.CharacterId);
                    _superCutInText.text = $"{cSpec.DisplayName} — {moveTitle}!!";
                    _superCutInText.color = s.SuperFreezeTeam == 0 ? ArcadeUiKit.ColGold : ArcadeUiKit.ColCyan;
                }
            }
        }

        public void OpenPauseMenu(int tabIndex = 1)
        {
            if (_pauseOverlay == null) return;
            IsPaused = true;
            var sess = GameSession25D.Instance;
            if (Sim != null)
            {
                var pt = Sim.State.Team1.GetActivePointCopy();
                _inspectedFighterCharId = pt.CharacterId;
                _inspectedFighterPalette = pt.PaletteIndex;
            }
            else
            {
                _inspectedFighterCharId = sess.Team1Ids[0];
                _inspectedFighterPalette = sess.Team1Palettes[0];
            }
            _pauseOverlay.SetActive(true);
            RefreshPauseOptionsText();
            SelectPauseTab(tabIndex);
        }

        public void ClosePauseMenu()
        {
            IsPaused = false;
            if (_pauseOverlay != null) _pauseOverlay.SetActive(false);
        }

        public void SelectPauseTab(int tabIndex)
        {
            _activePauseTab = tabIndex == 0 ? 0 : 1;
            if (_pauseTabOptionsPanel != null) _pauseTabOptionsPanel.SetActive(_activePauseTab == 0);
            if (_pauseTabMovesPanel != null) _pauseTabMovesPanel.SetActive(_activePauseTab == 1);
            if (_tabOptionsBtnImg != null) _tabOptionsBtnImg.color = _activePauseTab == 0 ? new Color(0.84f, 0.58f, 0.10f) : new Color(0.14f, 0.22f, 0.36f);
            if (_tabMovesBtnImg != null) _tabMovesBtnImg.color = _activePauseTab == 1 ? new Color(0.84f, 0.58f, 0.10f) : new Color(0.14f, 0.22f, 0.36f);
            if (_activePauseTab == 0) RefreshPauseOptionsText();
            else RefreshPauseMovelist();
            Audio?.PlayUiMove();
        }

        private void AdjustAudioOption(int channel, float delta)
        {
            var s = GameSession25D.Instance;
            if (channel == 0) s.MasterVolume = Mathf.Clamp01(s.MasterVolume + delta);
            else if (channel == 1) s.BgmVolume = Mathf.Clamp01(s.BgmVolume + delta);
            else s.SfxVolume = Mathf.Clamp01(s.SfxVolume + delta);
            s.ApplyAudioPrefs();
            Audio?.ApplyVolumeSettings(s.MasterVolume, s.BgmVolume, s.SfxVolume);
            RefreshPauseOptionsText();
            Audio?.PlayUiMove();
        }

        private void RefreshPauseOptionsText()
        {
            var s = GameSession25D.Instance;
            if (_optMasterTxt != null) _optMasterTxt.text = $"VOLUMEN MAESTRO: {Mathf.RoundToInt(s.MasterVolume * 100)}%";
            if (_optBgmTxt != null) _optBgmTxt.text = $"MÚSICA (FLOW/LYRIA): {Mathf.RoundToInt(s.BgmVolume * 100)}%";
            if (_optSfxTxt != null) _optSfxTxt.text = $"EFECTOS (SFX): {Mathf.RoundToInt(s.SfxVolume * 100)}%";
            if (_optHitboxTxt != null) _optHitboxTxt.text = $"VISOR DE HITBOXES / HURTBOXES: {(s.ShowHitboxVisualizer ? "ACTIVO" : "OCULTO")}";
        }

        public void InspectMatchFighterSlot(int globalSlot)
        {
            var sess = GameSession25D.Instance;
            int team = globalSlot < 3 ? 0 : 1;
            int idx = globalSlot % 3;
            if (Sim != null)
            {
                var m = team == 0 ? Sim.State.Team1.GetSlotCopy(idx) : Sim.State.Team2.GetSlotCopy(idx);
                _inspectedFighterCharId = m.CharacterId;
                _inspectedFighterPalette = m.PaletteIndex;
            }
            else
            {
                _inspectedFighterCharId = team == 0 ? sess.Team1Ids[idx] : sess.Team2Ids[idx];
                _inspectedFighterPalette = team == 0 ? sess.Team1Palettes[idx] : sess.Team2Palettes[idx];
            }
            RefreshPauseMovelist();
            Audio?.PlayUiMove();
        }

        public void InspectRosterOffset(int delta)
        {
            int count = FighterRosterCatalog.Count;
            _inspectedFighterCharId = (_inspectedFighterCharId + delta + count) % count;
            _inspectedFighterPalette = 0;
            RefreshPauseMovelist();
            Audio?.PlayUiMove();
        }

        public static string FormatCharacterSpecialsSheet(int charId)
        {
            ref readonly var sp = ref FighterRosterCatalog.Get(charId);
            string nL = sp.TryGetMove(MoveKind.Light, out var mL) ? mL.Name : "Light";
            string nM = sp.TryGetMove(MoveKind.Medium, out var mM) ? mM.Name : "Medium";
            string nH = sp.TryGetMove(MoveKind.Heavy, out var mH) ? mH.Name : "Heavy";
            string nS = sp.TryGetMove(MoveKind.Launcher, out var mS) ? mS.Name : "Launcher";
            string spProj = sp.TryGetMove(MoveKind.SpecialProjectile, out var mP) ? mP.Name : "Projectile";
            string spAa = sp.TryGetMove(MoveKind.SpecialAntiAir, out var mAa) ? mAa.Name : "Anti-Air";
            string spRush = sp.TryGetMove(MoveKind.SpecialRush, out var mR) ? mR.Name : "Rush";
            string h1A = sp.TryGetMove(MoveKind.HyperLv1A, out var mH1) ? mH1.Name : "Hyper Lv.1";
            string h3 = sp.TryGetMove(MoveKind.HyperLv3, out var mH3) ? mH3.Name : "Hyper Lv.3";
            string snap = sp.TryGetMove(MoveKind.Snapback, out var mSn) ? mSn.Name : "Snapback";

            return
                $"GOLPES BASE:  L: {nL} [U/Z | X/□]  •  M: {nM} [I/X | Y/△]  •  H: {nH} [O/C | B/○]  •  S: {nS} [J/V | A/✕]\n\n" +
                "GOLPES ESPECIALES ÚNICOS DEL PERSONAJE:\n" +
                $"  • {spProj} (Proyectil):   ↓↘→ + U/I/O  ó  → + J/V   |   Mando: ↓↘→ + X/Y/B  ó  → + A/✕\n" +
                $"  • {spAa} (Antiaéreo):    →↓↘ + U/I/O                |   Mando: →↓↘ + X/Y/B\n" +
                $"  • {spRush} (Embiste):    ↓↙← + U/I/O  ó  ← + J/V   |   Mando: ↓↙← + X/Y/B  ó  ← + A/✕\n" +
                $"  ★ {sp.SignatureMoveName} (ÚNICO):  ↓↓ + U/I/O  ó  ↓ + J/V  |  Mando: ↓ + A/✕\n" +
                $"     └─ Efecto: {sp.SignatureMoveDesc}\n\n" +
                "HYPERS Y SUPERS ÚNICOS (BARRA DE ENERGÍA):\n" +
                $"  • [1 BARRA] {h1A}:          I + O (ó X+C) / ↓↘→ + 2 Atk   |   Mando: Y + B\n" +
                $"  • [1 BARRA] {sp.SecondaryHyperName}:  ← + I + O / ↓↙← + 2 Atk  |   Mando: ← + Y + B\n" +
                $"  ★ [3 BARRAS] {h3}:   ↓ + J + I + O  ó  K + L (Q+E)  |   Mando: LB + RB\n" +
                $"  • [1 BARRA] {snap} (Snapback):   ↓↘→ + K / L (Q/E)        |   Mando: ↓↘→ + LB / RB";
        }

        public static string FormatCharacterCustomComboCard(int charId)
        {
            ref readonly var sp = ref FighterRosterCatalog.Get(charId);
            string kbSeq = TranslateComboRoute(sp.CustomComboRoute, toGamepad: false);
            string padSeq = TranslateComboRoute(sp.CustomComboRoute, toGamepad: true);
            return
                $"★ COMBO PERSONALIZADO: {sp.CustomComboName}   (Estilo: {sp.ComboTraits})\n" +
                $"  • NOTACIÓN:   {sp.CustomComboRoute}\n" +
                $"  • TECLADO 1P: {kbSeq}\n" +
                $"  • MANDO PAD:  {padSeq}";
        }

        private static string TranslateComboRoute(string route, bool toGamepad)
        {
            if (string.IsNullOrEmpty(route)) return "";
            if (!toGamepad)
            {
                return route
                    .Replace("Down+S", "↓(S)+J/V")
                    .Replace("214+MH", "←+I+O")
                    .Replace("236+Atk", "→+J/V")
                    .Replace("214+Atk", "←+J/V")
                    .Replace("M+H", "I+O")
                    .Replace("j.L", "Aire+U").Replace("j.M", "Aire+I").Replace("j.H", "Aire+O").Replace("j.S", "Aire+J")
                    .Replace("c.L", "↓(S)+U").Replace("c.H", "↓(S)+O")
                    .Replace("-> L ->", "-> U ->").Replace("-> M ->", "-> I ->").Replace("-> H ->", "-> O ->").Replace("-> S ->", "-> J ->")
                    .Replace("L ->", "U ->").Replace("H ->", "O ->").Replace("-> L (", "-> U (");
            }
            return route
                .Replace("Down+S", "↓+A/✕")
                .Replace("214+MH", "←+Y+B")
                .Replace("236+Atk", "→+A/✕")
                .Replace("214+Atk", "←+A/✕")
                .Replace("M+H", "Y+B")
                .Replace("j.L", "Aire+X").Replace("j.M", "Aire+Y").Replace("j.H", "Aire+B").Replace("j.S", "Aire+A")
                .Replace("c.L", "↓+X").Replace("c.H", "↓+B")
                .Replace("-> L ->", "-> X ->").Replace("-> M ->", "-> Y ->").Replace("-> H ->", "-> B ->").Replace("-> S ->", "-> A ->")
                .Replace("L ->", "X ->").Replace("H ->", "B ->").Replace("-> L (", "-> X (");
        }

        private void RefreshPauseMovelist()
        {
            if (_movesSpecialsTxt == null || _movesComboTxt == null) return;
            var sess = GameSession25D.Instance;

            // Update the 6 squad buttons at top of the Specials & Combos tab
            for (int i = 0; i < 6; i++)
            {
                int team = i < 3 ? 0 : 1;
                int slot = i % 3;
                int cid = Sim != null
                    ? (team == 0 ? Sim.State.Team1.GetSlotCopy(slot).CharacterId : Sim.State.Team2.GetSlotCopy(slot).CharacterId)
                    : (team == 0 ? sess.Team1Ids[slot] : sess.Team2Ids[slot]);
                var pr = ArticulatedFighterBuilder.GetPreset(cid);
                bool active = cid == _inspectedFighterCharId;
                if (_squadPickBtnTxts[i] != null)
                    _squadPickBtnTxts[i].text = $"{(team == 0 ? "1P" : "2P")}·{slot + 1}\n{pr.DisplayName.Replace("THE ", "")}";
                if (_squadPickBtnImgs[i] != null)
                    _squadPickBtnImgs[i].color = active
                        ? ArcadeUiKit.ColGold
                        : (team == 0 ? new Color(0.24f, 0.19f, 0.08f) : new Color(0.08f, 0.22f, 0.34f));
            }

            var preset = ArticulatedFighterBuilder.GetPreset(_inspectedFighterCharId);
            string palName = FighterPaletteCatalog.GetVariant(_inspectedFighterCharId, _inspectedFighterPalette).Name;
            ref readonly var spec = ref FighterRosterCatalog.Get(_inspectedFighterCharId);

            if (_movesPortraitImg != null && ArtCatalog != null)
                _movesPortraitImg.sprite = ArtCatalog.GetPortrait(_inspectedFighterCharId);
            if (_movesHeaderTxt != null)
                _movesHeaderTxt.text = $"{preset.DisplayName}\n{preset.Archetype}\nCOLOR: {palName}\nRASGO: {spec.ComboTraits}";

            _movesSpecialsTxt.text = FormatCharacterSpecialsSheet(_inspectedFighterCharId);
            _movesComboTxt.text = FormatCharacterCustomComboCard(_inspectedFighterCharId);
        }

        private void UpdateKineticBanner()
        {
            if (_bannerTimer <= 0f || _bannerRoot == null) return;
            _bannerTimer -= Time.unscaledDeltaTime;
            float elapsed = _bannerDuration - _bannerTimer;
            float tIn = Mathf.Clamp01(elapsed / 0.22f);
            _bannerRoot.localScale = Vector3.one * Mathf.Lerp(1.65f, 1.0f, CurveTween.EaseOutBack(tIn, 1.7f));
            if (_bannerTimer <= 0f) _bannerRoot.gameObject.SetActive(false);
        }

        private static void SyncBenchHUD(in TeamState team, Image[] hp, Image[] red, Text[] txt)
        {
            int idx = 0;
            for (int i = 0; i < 3 && idx < 2; i++)
            {
                if (i == team.ActivePointIndex) continue;
                var m = team.GetSlotCopy(i);
                hp[idx].fillAmount = m.IsAlive ? Mathf.Clamp01((float)m.CurrentHealth / Mathf.Max(1, m.MaxHealth)) : 0f;
                red[idx].fillAmount = m.IsAlive ? Mathf.Clamp01((float)m.RedRecoverableHealth / Mathf.Max(1, m.MaxHealth)) : 0f;
                string cd = m.AssistCooldownFrames > 0 ? $" [CD {(m.AssistCooldownFrames / 60f):F1}s]" : " [ASSIST OK]";
                txt[idx].text = m.IsAlive ? $"{ArticulatedFighterBuilder.GetPreset(m.CharacterId).DisplayName.Replace("THE ", "")}{cd}" : "K.O.";
                idx++;
            }
        }

        private static void SyncSuperHUD(int meter, Image bar, Image[] pips, Text lvTxt, Color accent)
        {
            int lv = meter / 1000;
            bool max = meter >= SimulationRunner.MaxSuperMeter;
            bar.fillAmount = max ? 1f : Mathf.Clamp01((meter % 1000) / 1000f);
            lvTxt.text = max ? "MAX" : $"LV {lv}";
            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 12f);
            for (int i = 0; i < 5; i++)
                pips[i].color = i < lv ? (accent * (lv >= 3 ? pulse : 1f)) : new Color(0.14f, 0.18f, 0.26f, 0.92f);
        }

        private static string GetHypeCallout(int hits)
        {
            if (hits >= 20) return "UNBELIEVABLE!!";
            if (hits >= 12) return "MARVELLOUS!!";
            if (hits >= 6) return "HYPER CHAIN!";
            return "NICE COMBO!";
        }

        private static InputButtons ReadP1()
        {
            InputButtons b = InputButtons.None;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed) b |= InputButtons.Up;
                if (kb.sKey.isPressed) b |= InputButtons.Down;
                if (kb.aKey.isPressed) b |= InputButtons.Left;
                if (kb.dKey.isPressed) b |= InputButtons.Right;
                if (kb.uKey.isPressed || kb.zKey.isPressed) b |= InputButtons.L;
                if (kb.iKey.isPressed || kb.xKey.isPressed) b |= InputButtons.M;
                if (kb.oKey.isPressed || kb.cKey.isPressed) b |= InputButtons.H;
                if (kb.jKey.isPressed || kb.vKey.isPressed) b |= InputButtons.S;
                if (kb.kKey.isPressed || kb.qKey.isPressed) b |= InputButtons.A1;
                if (kb.lKey.isPressed || kb.eKey.isPressed) b |= InputButtons.A2;
                if (kb.leftShiftKey.isPressed || kb.hKey.isPressed) b |= InputButtons.Roll;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 st = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                if (st.y > 0.4f) b |= InputButtons.Up;
                if (st.y < -0.4f) b |= InputButtons.Down;
                if (st.x < -0.4f) b |= InputButtons.Left;
                if (st.x > 0.4f) b |= InputButtons.Right;
                if (pad.buttonWest.isPressed) b |= InputButtons.L;
                if (pad.buttonNorth.isPressed) b |= InputButtons.M;
                if (pad.buttonEast.isPressed) b |= InputButtons.H;
                if (pad.buttonSouth.isPressed) b |= InputButtons.S;
                if (pad.leftShoulder.isPressed) b |= InputButtons.A1;
                if (pad.rightShoulder.isPressed) b |= InputButtons.A2;
                if (pad.leftTrigger.ReadValue() > 0.45f) b |= InputButtons.Roll;
            }
            return b;
        }

        private static InputButtons ReadP2()
        {
            InputButtons b = InputButtons.None;
            var kb = Keyboard.current;
            if (kb == null) return b;
            if (kb.upArrowKey.isPressed) b |= InputButtons.Up;
            if (kb.downArrowKey.isPressed) b |= InputButtons.Down;
            if (kb.leftArrowKey.isPressed) b |= InputButtons.Left;
            if (kb.rightArrowKey.isPressed) b |= InputButtons.Right;
            if (kb.numpad1Key.isPressed || kb.nKey.isPressed) b |= InputButtons.L;
            if (kb.numpad2Key.isPressed || kb.mKey.isPressed) b |= InputButtons.M;
            if (kb.numpad3Key.isPressed || kb.commaKey.isPressed) b |= InputButtons.H;
            if (kb.numpad0Key.isPressed || kb.periodKey.isPressed) b |= InputButtons.S;
            if (kb.numpad4Key.isPressed || kb.slashKey.isPressed) b |= InputButtons.A1;
            if (kb.numpad5Key.isPressed || kb.rightShiftKey.isPressed) b |= InputButtons.A2;
            if (kb.numpad6Key.isPressed || kb.rightCtrlKey.isPressed) b |= InputButtons.Roll;
            return b;
        }
    }
}
