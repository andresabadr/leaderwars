using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Fighter.Simulation.Core;
using Fighter.Netcode;

namespace Fighter.Presentation
{
    public class BattleController : MonoBehaviour
    {
        [Header("HD-2D Fighter Art")]
        public Sprite[] TheDonPoses = new Sprite[8];
        public Sprite[] TheTsarPoses = new Sprite[8];
        public Sprite StageGlobalSummitSprite;
        public Sprite ProjGoldBlastSprite;
        public Sprite ProjIceWaveSprite;

        [Header("Scene References")]
        public Camera MainCamera;
        public FighterVfxPool VfxPool;
        public FighterAudioManager AudioManager;
        public ArcadeFlowUI FlowUI;

        public GameSessionConfig Session { get; private set; } = new GameSessionConfig();
        public SimulationRunner Sim { get; private set; }
        public RollbackManager RollbackP1 { get; private set; }
        public bool IsBattleRunning { get; private set; }
        public bool IsPaused { get; set; }
        public bool ShowHitboxes { get; set; }
        public bool TrainingCpuActive { get; set; }
        public string ActiveBannerText { get; private set; }
        public float ActiveBannerTimer { get; private set; }

        private FighterVisualRig _rigP1Point;
        private FighterVisualRig _rigP2Point;
        private FighterVisualRig _rigP1Assist;
        private FighterVisualRig _rigP2Assist;
        private readonly SpriteRenderer[] _projectileRenderers = new SpriteRenderer[4];
        private SpriteRenderer _stageRenderer;
        private SpriteRenderer _superDimOverlay;
        private SpriteRenderer _cameraFlashOverlay;

        private SimCpuController _cpuP2;
        private SimCpuController _cpuOnlinePeer;
        private SimulationRunner _remotePeerSim;
        private RollbackManager _rollbackP2;
        private SimulatedLatencyTransport _netTransportP1;

        private float _accumulator;
        private const float FixedStep = 1f / SimulationRunner.FixedFps;
        private float _flashAlpha;

        private void Awake()
        {
            if (MainCamera == null) MainCamera = Camera.main;
            if (VfxPool == null) VfxPool = FindAnyObjectByType<FighterVfxPool>();
            if (AudioManager == null) AudioManager = FindAnyObjectByType<FighterAudioManager>();
            if (FlowUI == null) FlowUI = FindAnyObjectByType<ArcadeFlowUI>();
        }

        private void Start()
        {
            BuildStageAndRigs();
        }

        private void BuildStageAndRigs()
        {
            if (VfxPool != null) VfxPool.BindCamera(MainCamera);

            // Global Summit 2D Stage backdrop
            var stageGo = new GameObject("Stage_GlobalSummit");
            stageGo.transform.position = new Vector3(0f, 1.35f, 4f);
            _stageRenderer = stageGo.AddComponent<SpriteRenderer>();
            _stageRenderer.sprite = StageGlobalSummitSprite;
            _stageRenderer.sortingOrder = -20;
            if (StageGlobalSummitSprite != null)
            {
                float targetWidth = 24.5f;
                float s = targetWidth / Mathf.Max(0.01f, StageGlobalSummitSprite.bounds.size.x);
                stageGo.transform.localScale = new Vector3(s, s, 1f);
            }

            // Super Freeze dark tint overlay
            var dimGo = new GameObject("VFX_SuperDim");
            dimGo.transform.position = new Vector3(0f, 1.5f, 1f);
            dimGo.transform.localScale = new Vector3(40f, 25f, 1f);
            _superDimOverlay = dimGo.AddComponent<SpriteRenderer>();
            _superDimOverlay.sprite = VfxPool != null ? VfxPool.PixelSprite : null;
            _superDimOverlay.color = new Color(0.02f, 0.03f, 0.08f, 0f);
            _superDimOverlay.sortingOrder = 2;

            // Press photographer camera flash overlay on heavy hits
            var flashGo = new GameObject("VFX_PressFlash");
            flashGo.transform.position = new Vector3(0f, 1.5f, 0.5f);
            flashGo.transform.localScale = new Vector3(40f, 25f, 1f);
            _cameraFlashOverlay = flashGo.AddComponent<SpriteRenderer>();
            _cameraFlashOverlay.sprite = VfxPool != null ? VfxPool.PixelSprite : null;
            _cameraFlashOverlay.color = new Color(1f, 0.98f, 0.92f, 0f);
            _cameraFlashOverlay.sortingOrder = 3;

            Sprite pix = VfxPool != null ? VfxPool.PixelSprite : null;
            _rigP1Point = CreateRig("Rig_Team1_Point", pix, 16);
            _rigP2Point = CreateRig("Rig_Team2_Point", pix, 15);
            _rigP1Assist = CreateRig("Rig_Team1_Assist", pix, 12);
            _rigP2Assist = CreateRig("Rig_Team2_Assist", pix, 11);

            for (int i = 0; i < 4; i++)
            {
                var pGo = new GameObject($"Projectile_{i}");
                var sr = pGo.AddComponent<SpriteRenderer>();
                sr.sprite = pix;
                sr.sortingOrder = 24;
                pGo.SetActive(false);
                _projectileRenderers[i] = sr;
            }

            SetArenaVisible(false);
        }

        private FighterVisualRig CreateRig(string name, Sprite pixel, int sortingOrder)
        {
            var go = new GameObject(name);
            var rig = go.AddComponent<FighterVisualRig>();
            rig.Initialize(TheDonPoses, TheTsarPoses, pixel, sortingOrder);
            return rig;
        }

        public void SetArenaVisible(bool visible)
        {
            if (_stageRenderer != null) _stageRenderer.gameObject.SetActive(visible);
            if (_rigP1Point != null) _rigP1Point.gameObject.SetActive(visible);
            if (_rigP2Point != null) _rigP2Point.gameObject.SetActive(visible);
            if (_rigP1Assist != null) _rigP1Assist.gameObject.SetActive(false);
            if (_rigP2Assist != null) _rigP2Assist.gameObject.SetActive(false);
            for (int i = 0; i < _projectileRenderers.Length; i++)
                if (_projectileRenderers[i] != null) _projectileRenderers[i].gameObject.SetActive(false);
        }

        public void StartMatch(GameSessionConfig config)
        {
            Session = config;
            Sim = new SimulationRunner();
            var initial = SimulationRunner.CreateDefault3v3Match(
                config.Team1CharIds, config.Team1Assists, config.Team1Palettes,
                config.Team2CharIds, config.Team2Assists, config.Team2Palettes);
            Sim.InitializeMatch(initial);

            _cpuP2 = new SimCpuController(2026u);
            RollbackP1 = null;
            _rollbackP2 = null;
            _netTransportP1 = null;

            if (config.Mode == GamePlayMode.OnlineRollbackLab)
            {
                _remotePeerSim = new SimulationRunner();
                _remotePeerSim.InitializeMatch(initial);
                _cpuOnlinePeer = new SimCpuController(7777u);
                var pair = SimulatedLatencyTransport.CreatePair(Mathf.Clamp(config.SimulatedNetLatencyFrames, 1, 6));
                _netTransportP1 = pair.a;
                int delay = Mathf.Clamp(config.InputDelayFrames, 0, 4);
                RollbackP1 = new RollbackManager(Sim, pair.a, 0, inputDelayFrames: delay);
                _rollbackP2 = new RollbackManager(_remotePeerSim, pair.b, 1, inputDelayFrames: delay);
            }

            ShowHitboxes = config.Mode == GamePlayMode.Training && config.DefaultShowTrainingHitboxes;
            TrainingCpuActive = false;
            IsPaused = false;
            IsBattleRunning = true;
            _accumulator = 0f;
            SetArenaVisible(true);
            ShowBanner("3v3 HYPER CLASH — FIGHT!", 1.5f);
            AudioManager?.PlayMusic(MusicTrackKind.StageGlobalSummit);
        }

        public void StopMatch()
        {
            IsBattleRunning = false;
            IsPaused = false;
            SetArenaVisible(false);
        }

        public void RefillTrainingResources()
        {
            if (Sim == null) return;
            for (int i = 0; i < 3; i++)
            {
                ref var m1 = ref TeamState.GetSlot(ref Sim.State.Team1, i);
                m1.IsAlive = true;
                m1.CurrentHealth = m1.MaxHealth;
                m1.RedRecoverableHealth = m1.MaxHealth;
                m1.GuardGauge = SimulationRunner.GuardGaugeMax;

                ref var m2 = ref TeamState.GetSlot(ref Sim.State.Team2, i);
                m2.IsAlive = true;
                m2.CurrentHealth = m2.MaxHealth;
                m2.RedRecoverableHealth = m2.MaxHealth;
                m2.GuardGauge = SimulationRunner.GuardGaugeMax;
            }
            Sim.State.Team1.SuperMeter = SimulationRunner.MaxSuperMeter;
            Sim.State.Team2.SuperMeter = SimulationRunner.MaxSuperMeter;
            Sim.State.Team1.FactorViralUsed = false;
            Sim.State.Team2.FactorViralUsed = false;
            Sim.State.RoundTimerFrames = SimulationRunner.MaxRoundSeconds * SimulationRunner.FixedFps;
        }

        public int GetEstimatedPingMs() => _netTransportP1 != null ? _netTransportP1.EstimatedPingMs : 0;

        private void ShowBanner(string text, float duration)
        {
            ActiveBannerText = text;
            ActiveBannerTimer = duration;
        }

        private void Update()
        {
            if (!IsBattleRunning || Sim == null) return;

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                IsPaused = !IsPaused;
                AudioManager?.PlayUiConfirm();
                FlowUI?.SyncPauseOverlay(IsPaused);
            }

            if (ActiveBannerTimer > 0f)
                ActiveBannerTimer -= Time.unscaledDeltaTime;

            if (IsPaused) return;

            _accumulator += Mathf.Min(Time.deltaTime, 0.05f);
            while (_accumulator >= FixedStep)
            {
                _accumulator -= FixedStep;
                StepFixedSimulation();
            }

            SyncVisuals();
        }

        private void StepFixedSimulation()
        {
            InputButtons p1Buttons = ReadPlayer1Input();

            if (Session.Mode == GamePlayMode.OnlineRollbackLab && RollbackP1 != null && _rollbackP2 != null)
            {
                var remoteBtn = _cpuOnlinePeer.ComputeInput(_remotePeerSim.State, 1, Session.CpuDifficulty).Buttons;
                RollbackP1.AdvanceFrame(p1Buttons);
                _rollbackP2.AdvanceFrame(remoteBtn);
            }
            else
            {
                var p1In = new PlayerFrameInput { Frame = Sim.State.Frame + 1, Buttons = p1Buttons };
                PlayerFrameInput p2In;

                if (Session.Mode == GamePlayMode.VersusLocal2P)
                    p2In = new PlayerFrameInput { Frame = Sim.State.Frame + 1, Buttons = ReadPlayer2Input() };
                else if (Session.Mode == GamePlayMode.Training && !TrainingCpuActive)
                    p2In = new PlayerFrameInput { Frame = Sim.State.Frame + 1, Buttons = InputButtons.None };
                else
                    p2In = _cpuP2.ComputeInput(Sim.State, 1, Session.CpuDifficulty);

                Sim.StepFrame(p1In, p2In);
            }

            // Training mode auto-keeps timer & restores HP when combo ends
            if (Session.Mode == GamePlayMode.Training)
            {
                Sim.State.RoundTimerFrames = SimulationRunner.MaxRoundSeconds * SimulationRunner.FixedFps;
                if (Sim.State.Team1.ComboHitCount == 0 && Sim.State.Team2.ComboHitCount == 0)
                {
                    ref var p2 = ref TeamState.GetActivePoint(ref Sim.State.Team2);
                    if (p2.CurrentHealth < p2.MaxHealth)
                        p2.CurrentHealth = Mathf.Min(p2.MaxHealth, p2.CurrentHealth + 12000);
                }
            }

            ProcessSimEvents();
        }

        private void ProcessSimEvents()
        {
            for (int i = 0; i < Sim.FrameEvents.Count; i++)
            {
                var ev = Sim.FrameEvents[i];
                AudioManager?.PlaySimEvent(ev.Kind);

                Vector3 world = new Vector3(ev.WorldPos.X.ToFloat(), ev.WorldPos.Y.ToFloat() - 2.35f, 0f);
                switch (ev.Kind)
                {
                    case SimEventKind.HitLight:
                        VfxPool?.SpawnHitspark(world, false);
                        break;
                    case SimEventKind.HitHeavy:
                    case SimEventKind.Launcher:
                    case SimEventKind.WallBounce:
                    case SimEventKind.GroundBounce:
                        VfxPool?.SpawnHitspark(world, true);
                        _flashAlpha = 0.28f;
                        if (ev.Kind == SimEventKind.Launcher) ShowBanner("AERIAL RAVE!", 0.9f);
                        break;
                    case SimEventKind.Block:
                    case SimEventKind.Pushblock:
                        VfxPool?.SpawnBlockspark(world);
                        if (ev.Kind == SimEventKind.Pushblock) ShowBanner("ADVANCING GUARD!", 0.7f);
                        break;
                    case SimEventKind.GuardCrush:
                        VfxPool?.SpawnSuperFlash(world, Color.red);
                        ShowBanner("GUARD CRUSH!!", 1.1f);
                        break;
                    case SimEventKind.SuperFlash:
                        VfxPool?.SpawnSuperFlash(world, ev.TeamIndex == 0 ? new Color(1f, 0.78f, 0.12f) : new Color(0.2f, 0.85f, 1f));
                        ShowBanner(ev.Value == (int)MoveKind.HyperLv3 ? "LEVEL 3 ULTIMATE HYPER!!" : "HYPER COMBO!!", 1.2f);
                        _flashAlpha = 0.5f;
                        break;
                    case SimEventKind.FactorViral:
                        VfxPool?.SpawnSuperFlash(world, new Color(1f, 0.2f, 0.25f));
                        ShowBanner($"FACTOR VIRAL LV.{ev.Value}!!", 1.2f);
                        break;
                    case SimEventKind.Snapback:
                        ShowBanner("SNAPBACK FORCED TAG!", 1.0f);
                        break;
                    case SimEventKind.CharacterKO:
                        VfxPool?.SpawnSuperFlash(world, Color.white);
                        ShowBanner("DOWN! NEXT FIGHTER IN!", 1.3f);
                        break;
                    case SimEventKind.MatchEnd:
                        ShowBanner(Sim.State.Outcome == MatchOutcome.Team1Wins ? "K.O. — TEAM 1 WINS!" : "K.O. — TEAM 2 WINS!", 2.5f);
                        IsBattleRunning = false;
                        FlowUI?.OnMatchFinished(Sim.State);
                        break;
                }
            }
        }

        private void SyncVisuals()
        {
            var s = Sim.State;
            var p1 = s.Team1.GetActivePointCopy();
            var p2 = s.Team2.GetActivePointCopy();

            _rigP1Point.Sync(p1, s.Team1.FactorViralFramesRemaining > 0, ShowHitboxes, VfxPool, true);
            _rigP2Point.Sync(p2, s.Team2.FactorViralFramesRemaining > 0, ShowHitboxes, VfxPool, true);

            bool a1Vis = s.Team1.ActiveAssistIndex >= 0;
            _rigP1Assist.Sync(a1Vis ? s.Team1.GetSlotCopy(s.Team1.ActiveAssistIndex) : default, false, ShowHitboxes, VfxPool, a1Vis);

            bool a2Vis = s.Team2.ActiveAssistIndex >= 0;
            _rigP2Assist.Sync(a2Vis ? s.Team2.GetSlotCopy(s.Team2.ActiveAssistIndex) : default, false, ShowHitboxes, VfxPool, a2Vis);

            // Sync Projectiles (HD-2D Energy Sprites flipped by travel direction)
            for (int i = 0; i < 4; i++)
            {
                var proj = s.GetProjectileCopy(i);
                var sr = _projectileRenderers[i];
                sr.gameObject.SetActive(proj.Active);
                if (proj.Active)
                {
                    bool isDon = proj.OwnerCharId == FighterRosterCatalog.IdTheDon;
                    Sprite pSpr = isDon ? ProjGoldBlastSprite : ProjIceWaveSprite;
                    if (pSpr != null) sr.sprite = pSpr;
                    float dirSign = proj.VelocityX.Raw >= 0 ? 1f : -1f;
                    sr.transform.position = new Vector3(proj.Position.X.ToFloat(), proj.Position.Y.ToFloat() - 2.35f, -0.1f);
                    float scaleMul = proj.IsHyper ? 1.45f : 0.85f;
                    sr.transform.localScale = pSpr != null
                        ? new Vector3(dirSign * scaleMul, scaleMul, 1f)
                        : new Vector3(dirSign * (proj.IsHyper ? 2.4f : 1.25f), proj.IsHyper ? 1.3f : 0.65f, 1f);
                    sr.color = pSpr != null
                        ? Color.white
                        : (isDon ? new Color(1f, 0.78f, 0.12f, 0.92f) : new Color(0.28f, 0.88f, 1f, 0.92f));
                }
            }

            // Dynamic Camera & Stage Parallax
            VfxPool?.UpdateDynamicCamera(_rigP1Point.transform.position, _rigP2Point.transform.position, s.SuperFreezeFrames > 0);
            if (_stageRenderer != null && MainCamera != null)
                _stageRenderer.transform.position = new Vector3(MainCamera.transform.position.x * 0.25f, 1.35f, 4f);

            // Super Freeze dark background dim
            if (_superDimOverlay != null)
            {
                float targetDim = s.SuperFreezeFrames > 0 ? 0.68f : 0f;
                var c = _superDimOverlay.color;
                c.a = Mathf.Lerp(c.a, targetDim, Time.unscaledDeltaTime * 18f);
                _superDimOverlay.color = c;
            }

            // Press Flash fade
            if (_cameraFlashOverlay != null)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, Time.unscaledDeltaTime * 2.2f);
                var fc = _cameraFlashOverlay.color;
                fc.a = _flashAlpha;
                _cameraFlashOverlay.color = fc;
            }

            // Adaptive music Pinch Mode (<25% total alive health on either active point)
            bool pinch = (p1.CurrentHealth < p1.MaxHealth / 4 && s.Team1.AliveCount == 1) ||
                         (p2.CurrentHealth < p2.MaxHealth / 4 && s.Team2.AliveCount == 1);
            AudioManager?.SetPinchIntensity(pinch);
        }

        private InputButtons ReadPlayer1Input()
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
                // Simple control shortcut: Space triggers Lv.1 Hyper (M+H) automatically
                if (Session.ControlType == ControlSchemeType.Simple && kb.spaceKey.isPressed)
                    b |= InputButtons.M | InputButtons.H;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                if (stick.y > 0.4f) b |= InputButtons.Up;
                if (stick.y < -0.4f) b |= InputButtons.Down;
                if (stick.x < -0.4f) b |= InputButtons.Left;
                if (stick.x > 0.4f) b |= InputButtons.Right;
                if (pad.buttonWest.isPressed) b |= InputButtons.L;
                if (pad.buttonNorth.isPressed) b |= InputButtons.M;
                if (pad.buttonEast.isPressed) b |= InputButtons.H;
                if (pad.buttonSouth.isPressed) b |= InputButtons.S;
                if (pad.leftShoulder.isPressed) b |= InputButtons.A1;
                if (pad.rightShoulder.isPressed) b |= InputButtons.A2;
            }

            return b;
        }

        private static InputButtons ReadPlayer2Input()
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

            return b;
        }
    }
}
