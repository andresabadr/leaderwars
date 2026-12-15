using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using Fighter.Simulation.Core;

namespace Fighter.Presentation
{
    public enum ArcadeScreenState
    {
        Title,
        MainMenu,
        CharacterSelect,
        Options,
        VsLoading,
        Battle,
        Victory
    }

    public class ArcadeFlowUI : MonoBehaviour
    {
        [Header("HD-2D Character & Key Art")]
        public Sprite TitleKeyArt;
        public Sprite ModernTitleScreenSprite;
        public Sprite TheDonPortrait;
        public Sprite TheTsarPortrait;
        public Sprite TheDonHeroSprite;
        public Sprite TheTsarHeroSprite;

        [Header("Modern Esports UI Sprites")]
        public Sprite CardDarkSprite;
        public Sprite CardGoldSprite;
        public Sprite TabActiveSprite;
        public Sprite TabIdleSprite;
        public Sprite PanelEsportsSprite;
        public Sprite FightstickMapSprite;

        [Header("Controllers")]
        public BattleController Battle;
        public FighterAudioManager Audio;

        private ArcadeScreenState _screen = ArcadeScreenState.Title;
        private ArcadeScreenState _optionsReturnScreen = ArcadeScreenState.MainMenu;
        private GameSettingsData _settings;
        private readonly GameSessionConfig _draftConfig = new GameSessionConfig();
        private Font _font;
        private Canvas _canvas;

        // Screen roots
        private GameObject _titlePanel;
        private GameObject _menuPanel;
        private GameObject _selectPanel;
        private GameObject _optionsPanel;
        private GameObject _vsPanel;
        private GameObject _hudPanel;
        private GameObject _pauseOverlay;
        private GameObject _victoryPanel;

        // First focusable controls for full Keyboard / Gamepad navigation (P1-1)
        private readonly Button[] _menuButtons = new Button[5];
        private readonly Image[] _menuCardImages = new Image[5];
        private GameObject _firstSelectButton;
        private GameObject _firstOptionsButton;
        private GameObject _firstPauseButton;
        private GameObject _firstVictoryButton;
        private Text _menuNetBadgeText;

        // Select screen dynamic UI
        private Text _selectHeaderText;
        private Image _p1PreviewPortrait;
        private Image _p2PreviewPortrait;
        private readonly Text[] _p1SlotLabels = new Text[3];
        private readonly Text[] _p2SlotLabels = new Text[3];
        private readonly Image[] _p1SlotFrames = new Image[3];
        private readonly Image[] _p2SlotFrames = new Image[3];
        private Text _p1StatusText;
        private Text _p2StatusText;
        private Text _p1AssistInfoText;
        private Text _p2AssistInfoText;
        private Image _donGridBorder;
        private Image _tsarGridBorder;
        private int _editingTeam = 0; // 0 = Team 1, 1 = Team 2
        private int _editingSlot = 0; // 0..2

        // Options screen dynamic UI (with per-tab filtering P1-3)
        private int _activeOptionsTab = 1; // Default to CONTROLS tab
        private readonly Image[] _optTabImages = new Image[5];
        private readonly Text[] _optTabTexts = new Text[5];
        private readonly Outline[] _optTabOutlines = new Outline[5];
        private readonly GameObject[] _optRowObjects = new GameObject[9];
        private Text _optHeaderBadge;
        private Text _optControlClassicTxt;
        private Text _optControlSimpleTxt;
        private Outline _optControlClassicOut;
        private Outline _optControlSimpleOut;
        private Image _optControlClassicBg;
        private Image _optControlSimpleBg;
        private Text _optInputDelayVal;
        private Text _optRollbackHudVal;
        private Text _optTrainingHitboxVal;
        private Text _optVSyncVal;
        private Text _optSimLatencyVal;
        private Image _optMasterBar;
        private Text _optMasterPct;
        private Image _optBgmBar;
        private Text _optBgmPct;
        private Image _optSfxBar;
        private Text _optSfxPct;
        private Text _optRightPanelHint;

        // VS Screen dynamic UI
        private float _vsTimer;
        private Text _vsMatchupText;
        private Image _vsLeftPortrait;
        private Image _vsRightPortrait;

        // HUD dynamic UI (SFA3 + MvC3 hybrid with 5-pip Super stock + Bench Mini-Bars + Super Cut-in)
        private Image _p1PortraitHud;
        private Image _p2PortraitHud;
        private Text _p1NameHud;
        private Text _p2NameHud;
        private Image _p1HpFill;
        private Image _p1RedFill;
        private Image _p2HpFill;
        private Image _p2RedFill;
        private Image _p1GuardFill;
        private Image _p2GuardFill;
        private Image _p1SuperFill;
        private Image _p2SuperFill;
        private readonly Image[] _p1SuperPips = new Image[5];
        private readonly Image[] _p2SuperPips = new Image[5];
        private Text _p1SuperLvText;
        private Text _p2SuperLvText;
        private readonly Image[] _p1BenchHpBars = new Image[2];
        private readonly Text[] _p1BenchLabels = new Text[2];
        private readonly Image[] _p2BenchHpBars = new Image[2];
        private readonly Text[] _p2BenchLabels = new Text[2];
        private Text _timerText;
        private Text _p1ComboText;
        private Text _p2ComboText;
        private Text _bannerText;
        private Text _netTelemetryText;
        private GameObject _trainingBar;
        private GameObject _superCutInRoot;
        private Image _superCutInPortrait;
        private Text _superCutInTitle;

        // Victory dynamic UI
        private Image _victoryPortrait;
        private Text _victoryTitleText;
        private Text _victoryQuoteText;

        private static readonly Color ColBgCarbon = new Color(0.045f, 0.065f, 0.115f, 1f);
        private static readonly Color ColGold = new Color(1f, 0.80f, 0.20f, 1f);
        private static readonly Color ColCyan = new Color(0.24f, 0.85f, 1f, 1f);
        private static readonly Color ColCrimson = new Color(0.92f, 0.22f, 0.26f, 1f);
        private static readonly Color ColMint = new Color(0.22f, 0.90f, 0.56f, 1f);

        private static readonly string[] DonWinQuotes =
        {
            "\"Tremendous combo! People are saying it's the greatest 3v3 combo in fighting game history!\"",
            "\"You're FIRED from the Global Summit! Build that Guard Gauge higher next time!\""
        };

        private static readonly string[] TsarWinQuotes =
        {
            "\"Tactical precision. Three fighters enter the mat, only one strategy remains standing.\"",
            "\"Your defense cracked faster than Siberian ice. Rematch when you are ready.\""
        };

        private void Awake()
        {
            if (Battle == null) Battle = FindAnyObjectByType<BattleController>();
            if (Audio == null) Audio = FindAnyObjectByType<FighterAudioManager>();

            _settings = GameSettingsData.Load();
            ApplySettingsToSessionAndAudio();

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvasHierarchy();
            SwitchScreen(ArcadeScreenState.Title);
        }

        private void ApplySettingsToSessionAndAudio()
        {
            if (_settings == null) return;
            _settings.ApplyRuntime();
            Audio?.ApplyVolumeSettings(_settings.MasterVolume, _settings.BgmVolume, _settings.SfxVolume);
            _draftConfig.ControlType = _settings.ControlType;
            _draftConfig.InputDelayFrames = _settings.InputDelayFrames;
            _draftConfig.ShowRollbackTelemetry = _settings.ShowRollbackTelemetryHud;
            _draftConfig.DefaultShowTrainingHitboxes = _settings.ShowTrainingHitboxes;
            _draftConfig.SimulatedNetLatencyFrames = _settings.SimulatedLatencyFrames;
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCanvasHierarchy()
        {
            var canvasGo = new GameObject("ArcadeFlowCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            // ScreenSpaceCamera integrates cleanly with URP 2D, post-processing, and ScreenCapture
            if (Camera.main != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = Camera.main;
                _canvas.planeDistance = 2f;
            }
            else
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildTitleScreen(canvasGo.transform);
            BuildMainMenuScreen(canvasGo.transform);
            BuildCharacterSelectScreen(canvasGo.transform);
            BuildOptionsScreen(canvasGo.transform);
            BuildVsLoadingScreen(canvasGo.transform);
            BuildBattleHud(canvasGo.transform);
            BuildPauseOverlay(canvasGo.transform);
            BuildVictoryScreen(canvasGo.transform);
        }

        // =====================================================================
        // 1. MODERN 16:9 TITLE SCREEN (Ultrawide-safe AspectRatioFitter P1-4)
        // =====================================================================
        private void BuildTitleScreen(Transform root)
        {
            _titlePanel = CreatePanel(root, "Screen_Title", Color.black);
            Sprite bgArt = ModernTitleScreenSprite != null ? ModernTitleScreenSprite : TitleKeyArt;
            var bg = CreateImage(_titlePanel.transform, "ModernTitleArt", bgArt, Vector2.zero, Vector2.one, Color.white);
            bg.preserveAspect = true;
            var arf = bg.gameObject.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = 16f / 9f;

            var clickOverlay = CreateButton(_titlePanel.transform, "BtnStartFull", "", 20, new Color(0f, 0f, 0f, 0f), () =>
            {
                Audio?.UnlockWebAudio();
                Audio?.PlayUiConfirm();
                SwitchScreen(ArcadeScreenState.MainMenu);
            });
            SetRect(clickOverlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        }

        // =====================================================================
        // 2. MODERN 16:9 MAIN MENU HUB (Keyboard/Gamepad Focus + Facing Heroes)
        // =====================================================================
        private void BuildMainMenuScreen(Transform root)
        {
            _menuPanel = CreatePanel(root, "Screen_MainMenu", ColBgCarbon);
            if (TitleKeyArt != null)
            {
                var bg = CreateImage(_menuPanel.transform, "MenuBG", TitleKeyArt, Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0.14f));
                var arf = bg.gameObject.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = 16f / 9f;
            }

            CreateImage(_menuPanel.transform, "TopHeaderLine", null, new Vector2(0f, 0.875f), new Vector2(1f, 0.880f), new Color(1f, 0.80f, 0.20f, 0.55f));
            var brand = CreateText(_menuPanel.transform, "BrandLogo", "CLASH OF POWERS", 42, TextAnchor.MiddleLeft, ColGold);
            SetRect(brand.rectTransform, new Vector2(0.03f, 0.90f), new Vector2(0.32f, 0.98f));
            var sub = CreateText(_menuPanel.transform, "MenuTitle", "MAIN MENU  //  v1.0 • 3v3 HYPER EDITION", 24, TextAnchor.MiddleLeft, new Color(0.76f, 0.86f, 0.98f));
            SetRect(sub.rectTransform, new Vector2(0.31f, 0.905f), new Vector2(0.68f, 0.975f));

            var profCard = CreateImage(_menuPanel.transform, "ProfileCard", PanelEsportsSprite, new Vector2(0.73f, 0.895f), new Vector2(0.97f, 0.98f), new Color(1f, 1f, 1f, 0.95f));
            var profTxt = CreateText(profCard.transform, "ProfTxt", "CHAMPION_01  |  LATAM / US-EAST\nROLLBACK NETCODE READY", 17, TextAnchor.MiddleCenter, new Color(0.86f, 0.95f, 1f));
            SetRect(profTxt.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));

            _menuButtons[0] = AddModernMenuCard(_menuPanel.transform, 0, "ARCADE / VS CPU (3v3)", "CLASSIC 3v3 TAG BATTLE VS DETERMINISTIC AI", 0.72f, true, () => OpenSelect(GamePlayMode.ArcadeVsCpu));
            _menuButtons[1] = AddModernMenuCard(_menuPanel.transform, 1, "ONLINE RANKED & LOBBY (ROLLBACK)", "GGPO ROLLBACK LAB • WEBRTC CROSSPLAY READY", 0.58f, false, () => OpenSelect(GamePlayMode.OnlineRollbackLab));
            _menuButtons[2] = AddModernMenuCard(_menuPanel.transform, 2, "VERSUS LOCAL 2P", "HEAD-TO-HEAD SHARED KEYBOARD / GAMEPAD", 0.44f, false, () => OpenSelect(GamePlayMode.VersusLocal2P));
            _menuButtons[3] = AddModernMenuCard(_menuPanel.transform, 3, "TRAINING & FRAME LAB", "LIVE HITBOX / HURTBOX VIEWER & COMBO PRACTICE", 0.30f, false, () => OpenSelect(GamePlayMode.Training));
            _menuButtons[4] = AddModernMenuCard(_menuPanel.transform, 4, "OPTIONS & CONTROLS", "INPUT DELAY • CLASSIC/SIMPLE • AUDIO • FIGHTSTICK MAP", 0.16f, false, () => OpenOptions(ArcadeScreenState.MainMenu));

            // Wire explicit Up/Down Keyboard & Gamepad navigation across the 5 menu cards (P1-1)
            for (int i = 0; i < _menuButtons.Length; i++)
            {
                var nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = _menuButtons[(i - 1 + _menuButtons.Length) % _menuButtons.Length],
                    selectOnDown = _menuButtons[(i + 1) % _menuButtons.Length]
                };
                _menuButtons[i].navigation = nav;
            }

            // Right Showcase: THE DON & THE TSAR facing EACH OTHER dramatically (P1-4)
            if (TheDonHeroSprite != null)
            {
                var donArt = CreateImage(_menuPanel.transform, "HeroDon", TheDonHeroSprite, new Vector2(0.46f, 0.12f), new Vector2(0.76f, 0.83f), Color.white);
                donArt.preserveAspect = true;
            }
            if (TheTsarHeroSprite != null)
            {
                var tsarArt = CreateImage(_menuPanel.transform, "HeroTsar", TheTsarHeroSprite, new Vector2(0.69f, 0.10f), new Vector2(0.98f, 0.80f), Color.white);
                tsarArt.preserveAspect = true;
                tsarArt.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // Face left toward The Don!
            }

            var donBadge = CreateText(_menuPanel.transform, "BadgeDon", "THE DON", 40, TextAnchor.MiddleCenter, ColGold);
            SetRect(donBadge.rectTransform, new Vector2(0.48f, 0.15f), new Vector2(0.68f, 0.24f));
            var tsarBadge = CreateText(_menuPanel.transform, "BadgeTsar", "THE TSAR", 40, TextAnchor.MiddleCenter, ColCyan);
            SetRect(tsarBadge.rectTransform, new Vector2(0.77f, 0.12f), new Vector2(0.96f, 0.21f));

            CreateImage(_menuPanel.transform, "FooterBg", null, new Vector2(0f, 0f), new Vector2(1f, 0.075f), new Color(0.02f, 0.03f, 0.06f, 0.94f));
            var footLeft = CreateText(_menuPanel.transform, "FootLeft", "[W/S / D-PAD] NAVIGATE   •   [ENTER / CLICK] CONFIRM   •   [ESC] PAUSE", 19, TextAnchor.MiddleLeft, new Color(0.80f, 0.88f, 0.96f));
            SetRect(footLeft.rectTransform, new Vector2(0.03f, 0f), new Vector2(0.66f, 0.075f));

            _menuNetBadgeText = CreateText(_menuPanel.transform, "FootRight", "ONLINE  •  60 FPS LOCK  •  INPUT DELAY: 1F", 19, TextAnchor.MiddleRight, ColMint);
            SetRect(_menuNetBadgeText.rectTransform, new Vector2(0.66f, 0f), new Vector2(0.97f, 0.075f));
        }

        private Button AddModernMenuCard(Transform parent, int index, string title, string subtitle, float yMin, bool primary, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Card_" + title);
            go.transform.SetParent(parent, false);
            SetRect(go.AddComponent<RectTransform>(), new Vector2(0.04f, yMin), new Vector2(0.46f, yMin + 0.115f));

            var img = go.AddComponent<Image>();
            img.sprite = primary ? CardGoldSprite : CardDarkSprite;
            img.color = Color.white;
            if (img.sprite == null) img.color = primary ? new Color(0.82f, 0.34f, 0.12f) : new Color(0.11f, 0.16f, 0.26f);
            _menuCardImages[index] = img;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                Audio?.UnlockWebAudio();
                Audio?.PlayUiConfirm();
                onClick();
            });

            var tMain = CreateText(go.transform, "Title", title, 26, TextAnchor.MiddleLeft, Color.white);
            SetRect(tMain.rectTransform, new Vector2(0.08f, 0.40f), new Vector2(0.94f, 0.88f));

            var tSub = CreateText(go.transform, "Sub", subtitle, 15, TextAnchor.MiddleLeft, primary ? new Color(1f, 0.94f, 0.72f) : new Color(0.65f, 0.80f, 0.96f));
            SetRect(tSub.rectTransform, new Vector2(0.08f, 0.10f), new Vector2(0.94f, 0.42f));
            return btn;
        }

        // =====================================================================
        // 3. MODERN 16:9 3v3 CHARACTER SELECT SCREEN (Slot Preview + Assist Names)
        // =====================================================================
        private void BuildCharacterSelectScreen(Transform root)
        {
            _selectPanel = CreatePanel(root, "Screen_CharacterSelect", ColBgCarbon);

            var hdrBg = CreateImage(_selectPanel.transform, "SelectHdrBg", CardDarkSprite, new Vector2(0.24f, 0.885f), new Vector2(0.76f, 0.975f), Color.white);
            _selectHeaderText = CreateText(hdrBg.transform, "SelectHeader", "PLAYER SELECT — 3v3 TAG", 36, TextAnchor.MiddleCenter, ColGold);
            SetRect(_selectHeaderText.rectTransform, Vector2.zero, Vector2.one);

            var vsLogo = CreateText(_selectPanel.transform, "CenterVS", "VS", 68, TextAnchor.MiddleCenter, ColGold);
            SetRect(vsLogo.rectTransform, new Vector2(0.44f, 0.75f), new Vector2(0.56f, 0.88f));

            // LEFT 1P FRAME
            var p1Frame = CreateImage(_selectPanel.transform, "P1Frame", PanelEsportsSprite, new Vector2(0.025f, 0.25f), new Vector2(0.32f, 0.86f), new Color(1f, 0.94f, 0.78f, 0.96f));
            _p1PreviewPortrait = CreateImage(p1Frame.transform, "P1Portrait", TheDonPortrait, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.94f), Color.white);
            _p1PreviewPortrait.preserveAspect = true;
            var p1Tag = CreateText(p1Frame.transform, "P1Badge", "1P", 32, TextAnchor.UpperLeft, ColGold);
            SetRect(p1Tag.rectTransform, new Vector2(0.06f, 0.84f), new Vector2(0.30f, 0.96f));
            _p1StatusText = CreateText(p1Frame.transform, "P1NameBanner", "THE DON", 30, TextAnchor.MiddleCenter, ColGold);
            SetRect(_p1StatusText.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.19f));
            _p1AssistInfoText = CreateText(p1Frame.transform, "P1AssistInfo", "ASSIST Alpha: Media Blast", 17, TextAnchor.MiddleCenter, new Color(0.86f, 0.95f, 1f));
            SetRect(_p1AssistInfoText.rectTransform, new Vector2(0.05f, 0.01f), new Vector2(0.95f, 0.09f));

            // RIGHT 2P FRAME
            var p2Frame = CreateImage(_selectPanel.transform, "P2Frame", PanelEsportsSprite, new Vector2(0.68f, 0.25f), new Vector2(0.975f, 0.86f), new Color(0.84f, 0.95f, 1f, 0.96f));
            _p2PreviewPortrait = CreateImage(p2Frame.transform, "P2Portrait", TheTsarPortrait, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.94f), Color.white);
            _p2PreviewPortrait.preserveAspect = true;
            var p2Tag = CreateText(p2Frame.transform, "P2Badge", "2P", 32, TextAnchor.UpperRight, ColCyan);
            SetRect(p2Tag.rectTransform, new Vector2(0.70f, 0.84f), new Vector2(0.94f, 0.96f));
            _p2StatusText = CreateText(p2Frame.transform, "P2NameBanner", "THE TSAR", 30, TextAnchor.MiddleCenter, ColCyan);
            SetRect(_p2StatusText.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.19f));
            _p2AssistInfoText = CreateText(p2Frame.transform, "P2AssistInfo", "ASSIST Alpha: Kodiak Charge", 17, TextAnchor.MiddleCenter, new Color(0.86f, 0.95f, 1f));
            SetRect(_p2AssistInfoText.rectTransform, new Vector2(0.05f, 0.01f), new Vector2(0.95f, 0.09f));

            BuildTeamSlotStrip(_selectPanel.transform, 0, 0.025f, 0.32f);
            BuildTeamSlotStrip(_selectPanel.transform, 1, 0.68f, 0.975f);

            // CENTRAL 4x3 ROSTER GRID
            var gridBg = CreateImage(_selectPanel.transform, "RosterGridFrame", PanelEsportsSprite, new Vector2(0.34f, 0.30f), new Vector2(0.66f, 0.74f), Color.white);
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int idx = r * 4 + c;
                    float x0 = 0.04f + c * 0.235f;
                    float y1 = 0.95f - r * 0.305f;
                    float y0 = y1 - 0.275f;

                    if (idx == 0)
                    {
                        _donGridBorder = BuildRosterTile(gridBg.transform, "THE DON", TheDonPortrait, x0, y0, x0 + 0.215f, y1, ColGold, () => AssignSelectedFighter(FighterRosterCatalog.IdTheDon));
                        _firstSelectButton = _donGridBorder.gameObject;
                    }
                    else if (idx == 1)
                    {
                        _tsarGridBorder = BuildRosterTile(gridBg.transform, "THE TSAR", TheTsarPortrait, x0, y0, x0 + 0.215f, y1, ColCyan, () => AssignSelectedFighter(FighterRosterCatalog.IdTheTsar));
                    }
                    else
                    {
                        var lockTile = CreateImage(gridBg.transform, $"Locked_{idx}", null, new Vector2(x0, y0), new Vector2(x0 + 0.215f, y1), new Color(0.09f, 0.13f, 0.22f, 0.92f));
                        var q = CreateText(lockTile.transform, "Q", idx < 6 ? "DLC\nEC" : "?", 24, TextAnchor.MiddleCenter, new Color(0.35f, 0.48f, 0.65f, 0.75f), useOutline: false);
                        SetRect(q.rectTransform, Vector2.zero, Vector2.one);
                    }
                }
            }

            var swTeam = CreateStyledBtn(_selectPanel.transform, "BtnSwitchTeam", "EDIT TEAM 1 / 2", 18, CardDarkSprite, new Color(0.18f, 0.28f, 0.44f), () =>
            {
                _editingTeam = 1 - _editingTeam;
                Audio?.PlayUiMove();
                RefreshSelectUI();
            });
            SetRect(swTeam.GetComponent<RectTransform>(), new Vector2(0.34f, 0.22f), new Vector2(0.495f, 0.285f));

            var swAssist = CreateStyledBtn(_selectPanel.transform, "BtnCycleAssist", "ASSIST: A / B / G", 18, CardDarkSprite, new Color(0.16f, 0.42f, 0.32f), () =>
            {
                var arr = _editingTeam == 0 ? _draftConfig.Team1Assists : _draftConfig.Team2Assists;
                arr[_editingSlot] = (AssistSlotType)(((int)arr[_editingSlot] + 1) % 3);
                Audio?.PlayUiMove();
                RefreshSelectUI();
            });
            SetRect(swAssist.GetComponent<RectTransform>(), new Vector2(0.505f, 0.22f), new Vector2(0.66f, 0.285f));

            var fightBtn = CreateStyledBtn(_selectPanel.transform, "BtnFight", "LOCK TEAMS & FIGHT!!", 28, CardGoldSprite, ColCrimson, () =>
            {
                Audio?.PlayUiConfirm();
                BeginVsLoading();
            });
            SetRect(fightBtn.GetComponent<RectTransform>(), new Vector2(0.34f, 0.105f), new Vector2(0.66f, 0.205f));

            CreateImage(_selectPanel.transform, "SelFoot", null, new Vector2(0f, 0f), new Vector2(1f, 0.07f), new Color(0.02f, 0.03f, 0.06f, 0.94f));
            var backBtn = CreateButton(_selectPanel.transform, "SelBack", "< BACK TO MENU", 18, new Color(0.20f, 0.24f, 0.34f), () => { Audio?.PlayUiMove(); SwitchScreen(ArcadeScreenState.MainMenu); });
            SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.02f, 0.01f), new Vector2(0.16f, 0.06f));

            var optBtn = CreateButton(_selectPanel.transform, "SelOpt", "OPTIONS / CONTROLS", 18, new Color(0.22f, 0.34f, 0.54f), () => { Audio?.PlayUiMove(); OpenOptions(ArcadeScreenState.CharacterSelect); });
            SetRect(optBtn.GetComponent<RectTransform>(), new Vector2(0.82f, 0.01f), new Vector2(0.98f, 0.06f));

            var selHint = CreateText(_selectPanel.transform, "SelHint", "SELECT SLOT 1-3 TO PREVIEW  •  CLICK PALETTE P1-P6  •  [ESC] BACK", 18, TextAnchor.MiddleCenter, new Color(0.80f, 0.90f, 1f));
            SetRect(selHint.rectTransform, new Vector2(0.18f, 0f), new Vector2(0.80f, 0.07f));
        }

        private void BuildTeamSlotStrip(Transform parent, int teamIndex, float xMin, float xMax)
        {
            float width = xMax - xMin;
            float slotW = (width - 0.016f) / 3f;
            var labelsArr = teamIndex == 0 ? _p1SlotLabels : _p2SlotLabels;
            var framesArr = teamIndex == 0 ? _p1SlotFrames : _p2SlotFrames;

            for (int s = 0; s < 3; s++)
            {
                int capturedSlot = s;
                float sx0 = xMin + s * (slotW + 0.008f);
                var btn = CreateButton(parent, $"T{teamIndex}_Slot{s}", "", 16, new Color(0.10f, 0.15f, 0.25f, 0.95f), () =>
                {
                    _editingTeam = teamIndex;
                    _editingSlot = capturedSlot;
                    Audio?.PlayUiMove();
                    RefreshSelectUI();
                });
                SetRect(btn.GetComponent<RectTransform>(), new Vector2(sx0, 0.14f), new Vector2(sx0 + slotW, 0.235f));
                framesArr[s] = btn.GetComponent<Image>();
                labelsArr[s] = btn.GetComponentInChildren<Text>();
            }

            // 6 Crisp Palette Dots WITHOUT muddy black outline (P1-2)
            float dotW = (width - 0.025f) / 6f;
            for (int p = 0; p < 6; p++)
            {
                byte capturedPal = (byte)p;
                float px0 = xMin + p * (dotW + 0.005f);
                var pBtn = CreateButton(parent, $"T{teamIndex}_Pal{p}", $"P{p + 1}", 15, GameSessionConfig.PaletteTints[p], () =>
                {
                    var pals = teamIndex == 0 ? _draftConfig.Team1Palettes : _draftConfig.Team2Palettes;
                    int slotIdx = _editingTeam == teamIndex ? _editingSlot : 0;
                    pals[slotIdx] = capturedPal;
                    Audio?.PlayUiMove();
                    RefreshSelectUI();
                }, useOutline: false);
                SetRect(pBtn.GetComponent<RectTransform>(), new Vector2(px0, 0.088f), new Vector2(px0 + dotW, 0.128f));
                pBtn.GetComponentInChildren<Text>().color = new Color(0.06f, 0.08f, 0.12f);
            }
        }

        private Image BuildRosterTile(Transform parent, string label, Sprite portrait, float x0, float y0, float x1, float y1, Color borderCol, UnityEngine.Events.UnityAction onClick)
        {
            var border = CreateImage(parent, "TileBorder_" + label, null, new Vector2(x0, y0), new Vector2(x1, y1), borderCol);
            var btn = border.gameObject.AddComponent<Button>();
            btn.targetGraphic = border;
            btn.onClick.AddListener(onClick);
            var inner = CreateImage(border.transform, "Portrait", portrait, new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.95f), Color.white);
            inner.preserveAspect = true;
            var txt = CreateText(border.transform, "Name", label, 15, TextAnchor.MiddleCenter, Color.white);
            SetRect(txt.rectTransform, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.24f));
            return border;
        }

        // =====================================================================
        // 4. MODERN 16:9 OPTIONS & SETTINGS SCREEN (Clean Contrast + Real Tabs P1-2/P1-3)
        // =====================================================================
        private void BuildOptionsScreen(Transform root)
        {
            _optionsPanel = CreatePanel(root, "Screen_Options", ColBgCarbon);

            var hdr = CreateText(_optionsPanel.transform, "OptHeader", "OPTIONS // SETTINGS", 46, TextAnchor.MiddleLeft, Color.white);
            SetRect(hdr.rectTransform, new Vector2(0.04f, 0.89f), new Vector2(0.50f, 0.98f));
            CreateImage(_optionsPanel.transform, "OptLine", null, new Vector2(0f, 0.885f), new Vector2(1f, 0.890f), new Color(1f, 0.80f, 0.20f, 0.65f));

            _optHeaderBadge = CreateText(_optionsPanel.transform, "OptVerBadge", "VER. 1.0  //  60 FPS  //  INPUT DELAY: 1F", 20, TextAnchor.MiddleRight, new Color(0.75f, 0.88f, 1f));
            SetRect(_optHeaderBadge.rectTransform, new Vector2(0.55f, 0.90f), new Vector2(0.96f, 0.97f));

            string[] tabNames = { "GAMEPLAY", "CONTROLS", "GRAPHICS HD-2D", "AUDIO", "ONLINE / ROLLBACK" };
            for (int i = 0; i < 5; i++)
            {
                int captured = i;
                float x0 = 0.08f + i * 0.168f;
                var btn = CreateStyledBtn(_optionsPanel.transform, $"Tab_{i}", tabNames[i], 20, TabIdleSprite, new Color(0.12f, 0.18f, 0.28f), () =>
                {
                    _activeOptionsTab = captured;
                    Audio?.PlayUiMove();
                    RefreshOptionsUI();
                });
                SetRect(btn.GetComponent<RectTransform>(), new Vector2(x0, 0.79f), new Vector2(x0 + 0.162f, 0.86f));
                _optTabImages[i] = btn.GetComponent<Image>();
                _optTabTexts[i] = btn.GetComponentInChildren<Text>();
                _optTabOutlines[i] = _optTabTexts[i].GetComponent<Outline>();
                if (i == 1) _firstOptionsButton = btn.gameObject;
            }

            var leftPanel = CreateImage(_optionsPanel.transform, "OptLeftPanel", PanelEsportsSprite, new Vector2(0.04f, 0.12f), new Vector2(0.495f, 0.76f), Color.white);

            // Row 0: Control Type (CLASSIC / SIMPLE) — clean outline toggle (P1-2)
            _optRowObjects[0] = CreateRowContainer(leftPanel.transform, "Row_ControlType", 0.84f, 0.93f);
            var r1 = CreateText(_optRowObjects[0].transform, "LblCtrl", "CONTROL TYPE", 20, TextAnchor.MiddleLeft, ColGold);
            SetRect(r1.rectTransform, new Vector2(0.05f, 0f), new Vector2(0.46f, 1f));
            var bClassic = CreateButton(_optRowObjects[0].transform, "BtnClassic", "CLASSIC", 18, ColGold, () => { _settings.ControlType = ControlSchemeType.Classic; Audio?.PlayUiMove(); RefreshOptionsUI(); });
            SetRect(bClassic.GetComponent<RectTransform>(), new Vector2(0.48f, 0.05f), new Vector2(0.71f, 0.95f));
            _optControlClassicBg = bClassic.GetComponent<Image>();
            _optControlClassicTxt = bClassic.GetComponentInChildren<Text>();
            _optControlClassicOut = _optControlClassicTxt.GetComponent<Outline>();

            var bSimple = CreateButton(_optRowObjects[0].transform, "BtnSimple", "SIMPLE", 18, new Color(0.18f, 0.24f, 0.35f), () => { _settings.ControlType = ControlSchemeType.Simple; Audio?.PlayUiMove(); RefreshOptionsUI(); });
            SetRect(bSimple.GetComponent<RectTransform>(), new Vector2(0.72f, 0.05f), new Vector2(0.95f, 0.95f));
            _optControlSimpleBg = bSimple.GetComponent<Image>();
            _optControlSimpleTxt = bSimple.GetComponentInChildren<Text>();
            _optControlSimpleOut = _optControlSimpleTxt.GetComponent<Outline>();

            // Rows 1..8
            _optRowObjects[1] = BuildStepperRow(leftPanel.transform, "INPUT DELAY FRAMES", 0.73f, out _optInputDelayVal,
                () => { _settings.InputDelayFrames = Mathf.Max(0, _settings.InputDelayFrames - 1); RefreshOptionsUI(); },
                () => { _settings.InputDelayFrames = Mathf.Min(4, _settings.InputDelayFrames + 1); RefreshOptionsUI(); });

            _optRowObjects[2] = BuildToggleRow(leftPanel.transform, "ROLLBACK TELEMETRY HUD", 0.62f, out _optRollbackHudVal, () => { _settings.ShowRollbackTelemetryHud = !_settings.ShowRollbackTelemetryHud; RefreshOptionsUI(); });
            _optRowObjects[3] = BuildToggleRow(leftPanel.transform, "TRAINING HITBOX DISPLAY", 0.51f, out _optTrainingHitboxVal, () => { _settings.ShowTrainingHitboxes = !_settings.ShowTrainingHitboxes; RefreshOptionsUI(); });

            _optRowObjects[4] = BuildVolumeRow(leftPanel.transform, "MASTER AUDIO", 0.39f, out _optMasterBar, out _optMasterPct,
                () => { _settings.MasterVolume = Mathf.Clamp01(_settings.MasterVolume - 0.1f); ApplySettingsToSessionAndAudio(); RefreshOptionsUI(); },
                () => { _settings.MasterVolume = Mathf.Clamp01(_settings.MasterVolume + 0.1f); ApplySettingsToSessionAndAudio(); RefreshOptionsUI(); });

            _optRowObjects[5] = BuildVolumeRow(leftPanel.transform, "BGM MUSIC", 0.29f, out _optBgmBar, out _optBgmPct,
                () => { _settings.BgmVolume = Mathf.Clamp01(_settings.BgmVolume - 0.1f); ApplySettingsToSessionAndAudio(); RefreshOptionsUI(); },
                () => { _settings.BgmVolume = Mathf.Clamp01(_settings.BgmVolume + 0.1f); ApplySettingsToSessionAndAudio(); RefreshOptionsUI(); });

            _optRowObjects[6] = BuildVolumeRow(leftPanel.transform, "COMBAT SFX", 0.19f, out _optSfxBar, out _optSfxPct,
                () => { _settings.SfxVolume = Mathf.Clamp01(_settings.SfxVolume - 0.1f); ApplySettingsToSessionAndAudio(); Audio?.PlayUiConfirm(); RefreshOptionsUI(); },
                () => { _settings.SfxVolume = Mathf.Clamp01(_settings.SfxVolume + 0.1f); ApplySettingsToSessionAndAudio(); Audio?.PlayUiConfirm(); RefreshOptionsUI(); });

            _optRowObjects[7] = BuildToggleRow(leftPanel.transform, "V-SYNC / 60 FPS LOCK", 0.09f, out _optVSyncVal, () => { _settings.VSync60Lock = !_settings.VSync60Lock; _settings.ApplyRuntime(); RefreshOptionsUI(); });
            _optRowObjects[8] = BuildStepperRow(leftPanel.transform, "ONLINE LAB SIM PING", 0.01f, out _optSimLatencyVal,
                () => { _settings.SimulatedLatencyFrames = Mathf.Max(1, _settings.SimulatedLatencyFrames - 1); RefreshOptionsUI(); },
                () => { _settings.SimulatedLatencyFrames = Mathf.Min(6, _settings.SimulatedLatencyFrames + 1); RefreshOptionsUI(); });

            // Right Panel: Labeled Fightstick Diagram + Crisp ASCII Legend (P1-2 / P1-3)
            var rightPanel = CreateImage(_optionsPanel.transform, "OptRightPanel", PanelEsportsSprite, new Vector2(0.51f, 0.12f), new Vector2(0.96f, 0.76f), Color.white);
            var mapTitle = CreateText(rightPanel.transform, "MapTitle", "ARCADE FIGHTSTICK / GAMEPAD / KEYBOARD MAP", 22, TextAnchor.MiddleCenter, ColCyan);
            SetRect(mapTitle.rectTransform, new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.96f));

            var stickImg = CreateImage(rightPanel.transform, "FightstickImg", FightstickMapSprite, new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.87f), Color.white);
            stickImg.preserveAspect = true;

            _optRightPanelHint = CreateText(rightPanel.transform, "MapLegend", "", 18, TextAnchor.MiddleCenter, new Color(0.90f, 0.96f, 1f));
            SetRect(_optRightPanelHint.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.33f));

            // Footer
            CreateImage(_optionsPanel.transform, "OptFoot", null, new Vector2(0f, 0f), new Vector2(1f, 0.085f), new Color(0.02f, 0.03f, 0.06f, 0.94f));

            var saveBtn = CreateStyledBtn(_optionsPanel.transform, "BtnApplySave", "APPLY & SAVE", 22, CardGoldSprite, ColGold, () =>
            {
                _settings.Save();
                ApplySettingsToSessionAndAudio();
                Audio?.PlayUiConfirm();
                SwitchScreen(_optionsReturnScreen);
            });
            SetRect(saveBtn.GetComponent<RectTransform>(), new Vector2(0.46f, 0.012f), new Vector2(0.65f, 0.072f));

            var resetBtn = CreateButton(_optionsPanel.transform, "BtnResetDef", "RESET DEFAULTS", 19, new Color(0.24f, 0.28f, 0.38f), () =>
            {
                _settings.ResetDefaults();
                ApplySettingsToSessionAndAudio();
                Audio?.PlayUiMove();
                RefreshOptionsUI();
            });
            SetRect(resetBtn.GetComponent<RectTransform>(), new Vector2(0.67f, 0.015f), new Vector2(0.83f, 0.070f));

            var backBtn = CreateButton(_optionsPanel.transform, "BtnOptBack", "BACK (ESC)", 19, new Color(0.45f, 0.16f, 0.20f), () =>
            {
                Audio?.PlayUiMove();
                SwitchScreen(_optionsReturnScreen);
            });
            SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.85f, 0.015f), new Vector2(0.96f, 0.070f));
        }

        private static GameObject CreateRowContainer(Transform parent, string name, float yMin, float yMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetRect(go.AddComponent<RectTransform>(), new Vector2(0f, yMin), new Vector2(1f, yMax));
            return go;
        }

        private GameObject BuildStepperRow(Transform parent, string label, float yMin, out Text valueTxt, UnityEngine.Events.UnityAction onDec, UnityEngine.Events.UnityAction onInc)
        {
            var row = CreateRowContainer(parent, "Row_" + label, yMin, yMin + 0.08f);
            var lbl = CreateText(row.transform, "Lbl_" + label, label, 18, TextAnchor.MiddleLeft, Color.white);
            SetRect(lbl.rectTransform, new Vector2(0.05f, 0f), new Vector2(0.52f, 1f));

            var bDec = CreateButton(row.transform, "Dec_" + label, "<", 22, new Color(0.16f, 0.26f, 0.42f), () => { Audio?.PlayUiMove(); onDec(); });
            SetRect(bDec.GetComponent<RectTransform>(), new Vector2(0.55f, 0.10f), new Vector2(0.63f, 0.90f));

            valueTxt = CreateText(row.transform, "Val_" + label, "1F", 20, TextAnchor.MiddleCenter, ColCyan);
            SetRect(valueTxt.rectTransform, new Vector2(0.64f, 0f), new Vector2(0.86f, 1f));

            var bInc = CreateButton(row.transform, "Inc_" + label, ">", 22, new Color(0.16f, 0.26f, 0.42f), () => { Audio?.PlayUiMove(); onInc(); });
            SetRect(bInc.GetComponent<RectTransform>(), new Vector2(0.87f, 0.10f), new Vector2(0.95f, 0.90f));
            return row;
        }

        private GameObject BuildToggleRow(Transform parent, string label, float yMin, out Text valueTxt, UnityEngine.Events.UnityAction onToggle)
        {
            var row = CreateRowContainer(parent, "Row_" + label, yMin, yMin + 0.08f);
            var lbl = CreateText(row.transform, "Lbl_" + label, label, 18, TextAnchor.MiddleLeft, Color.white);
            SetRect(lbl.rectTransform, new Vector2(0.05f, 0f), new Vector2(0.66f, 1f));

            var btn = CreateButton(row.transform, "Tog_" + label, "ON", 18, new Color(0.14f, 0.48f, 0.56f), () => { Audio?.PlayUiMove(); onToggle(); });
            SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.70f, 0.10f), new Vector2(0.95f, 0.90f));
            valueTxt = btn.GetComponentInChildren<Text>();
            return row;
        }

        private GameObject BuildVolumeRow(Transform parent, string label, float yMin, out Image fillBar, out Text pctTxt, UnityEngine.Events.UnityAction onDec, UnityEngine.Events.UnityAction onInc)
        {
            var row = CreateRowContainer(parent, "Row_" + label, yMin, yMin + 0.075f);
            var lbl = CreateText(row.transform, "Lbl_" + label, label, 17, TextAnchor.MiddleLeft, new Color(0.85f, 0.92f, 1f));
            SetRect(lbl.rectTransform, new Vector2(0.05f, 0f), new Vector2(0.36f, 1f));

            var bDec = CreateButton(row.transform, "VDec_" + label, "-", 22, new Color(0.16f, 0.24f, 0.36f), onDec);
            SetRect(bDec.GetComponent<RectTransform>(), new Vector2(0.37f, 0.10f), new Vector2(0.43f, 0.90f));

            CreateImage(row.transform, "VBg_" + label, null, new Vector2(0.44f, 0.24f), new Vector2(0.76f, 0.76f), new Color(0.08f, 0.12f, 0.20f, 1f));
            fillBar = CreateFilledBar(row.transform, "VFill_" + label, new Vector2(0.442f, 0.27f), new Vector2(0.758f, 0.73f), ColCyan, Image.OriginHorizontal.Left);

            var bInc = CreateButton(row.transform, "VInc_" + label, "+", 22, new Color(0.16f, 0.24f, 0.36f), onInc);
            SetRect(bInc.GetComponent<RectTransform>(), new Vector2(0.77f, 0.10f), new Vector2(0.83f, 0.90f));

            pctTxt = CreateText(row.transform, "VPct_" + label, "100%", 17, TextAnchor.MiddleRight, Color.white);
            SetRect(pctTxt.rectTransform, new Vector2(0.84f, 0f), new Vector2(0.95f, 1f));
            return row;
        }

        private void OpenOptions(ArcadeScreenState returnTo)
        {
            _optionsReturnScreen = returnTo;
            RefreshOptionsUI();
            SwitchScreen(ArcadeScreenState.Options);
        }

        private void RefreshOptionsUI()
        {
            for (int i = 0; i < 5; i++)
            {
                bool active = i == _activeOptionsTab;
                if (_optTabImages[i] != null)
                {
                    _optTabImages[i].sprite = active ? TabActiveSprite : TabIdleSprite;
                    _optTabImages[i].color = Color.white;
                }
                if (_optTabTexts[i] != null)
                    _optTabTexts[i].color = active ? new Color(0.05f, 0.07f, 0.12f) : Color.white;
                // Disable thick dark outline on gold active tab for crisp legibility (P1-2)
                if (_optTabOutlines[i] != null)
                    _optTabOutlines[i].enabled = !active;
            }

            // Tab-specific visual emphasis (show all on tab 0/1, emphasize relevant group on Graphics/Audio/Online)
            for (int r = 0; r < _optRowObjects.Length; r++)
            {
                if (_optRowObjects[r] == null) continue;
                var cg = _optRowObjects[r].GetComponent<CanvasGroup>();
                if (cg == null) cg = _optRowObjects[r].AddComponent<CanvasGroup>();
                bool relevant = _activeOptionsTab == 0 ||
                                (_activeOptionsTab == 1 && (r == 0 || r == 1 || r == 3)) ||
                                (_activeOptionsTab == 2 && (r == 3 || r == 7)) ||
                                (_activeOptionsTab == 3 && (r == 4 || r == 5 || r == 6)) ||
                                (_activeOptionsTab == 4 && (r == 1 || r == 2 || r == 8));
                cg.alpha = relevant ? 1.0f : 0.35f;
            }

            bool isClassic = _settings.ControlType == ControlSchemeType.Classic;
            _optControlClassicBg.color = isClassic ? ColGold : new Color(0.15f, 0.20f, 0.30f);
            _optControlClassicTxt.color = isClassic ? new Color(0.05f, 0.07f, 0.12f) : Color.white;
            if (_optControlClassicOut != null) _optControlClassicOut.enabled = !isClassic;

            _optControlSimpleBg.color = !isClassic ? ColGold : new Color(0.15f, 0.20f, 0.30f);
            _optControlSimpleTxt.color = !isClassic ? new Color(0.05f, 0.07f, 0.12f) : Color.white;
            if (_optControlSimpleOut != null) _optControlSimpleOut.enabled = isClassic;

            _optInputDelayVal.text = $"{_settings.InputDelayFrames}F";
            _optRollbackHudVal.text = _settings.ShowRollbackTelemetryHud ? "ON" : "OFF";
            _optTrainingHitboxVal.text = _settings.ShowTrainingHitboxes ? "ON" : "OFF";
            _optVSyncVal.text = _settings.VSync60Lock ? "ON (60 FPS)" : "OFF";
            int rttMs = (_settings.SimulatedLatencyFrames * 2 * 1000) / SimulationRunner.FixedFps;
            _optSimLatencyVal.text = $"{rttMs}ms ({_settings.SimulatedLatencyFrames}f)";

            _optMasterBar.fillAmount = _settings.MasterVolume;
            _optMasterPct.text = $"{Mathf.RoundToInt(_settings.MasterVolume * 100)}%";
            _optBgmBar.fillAmount = _settings.BgmVolume;
            _optBgmPct.text = $"{Mathf.RoundToInt(_settings.BgmVolume * 100)}%";
            _optSfxBar.fillAmount = _settings.SfxVolume;
            _optSfxPct.text = $"{Mathf.RoundToInt(_settings.SfxVolume * 100)}%";

            _optHeaderBadge.text = $"VER. 1.0  //  60 FPS  //  INPUT DELAY: {_settings.InputDelayFrames}F  //  {_settings.ControlType.ToString().ToUpperInvariant()}";

            string[] tabHints =
            {
                "GAMEPLAY: 3v3 Tag-Team • 8-Frame Hitstop Input Buffer • Magic Series • Guard Crush • Factor Viral.",
                "P1 KEYS: L [U/Z]  M [I/X]  H [O/C]  S Launcher [J/V]  |  A1 [K/Q]  A2 [L/E]  |  DASH [L+M]  VIRAL [L+M+H+S]\nGAMEPAD: West=L  North=M  East=H  South=S  L1=A1  R1=A2  |  SIMPLE MODE: [SPACE] = Instant Lv.1 Hyper!",
                "GRAPHICS HD-2D: 1920x1080 URP 2D • Ultrawide Aspect Fit • Dynamic Zoom & Shake • 60 FPS Deterministic Render.",
                "AUDIO: Adaptive Fighting BGM with Pinch Mode (<25% HP) & Super Flash Ducking • WebGL Audio Auto-Unlock.",
                $"ONLINE / ROLLBACK: GGPO 16-Frame Resimulation • Signaling: {_draftConfig.SignalingServerUrl} • Room: {_draftConfig.OnlineRoomCode}"
            };
            _optRightPanelHint.text = tabHints[Mathf.Clamp(_activeOptionsTab, 0, tabHints.Length - 1)];
        }

        // =====================================================================
        // 5. VS / LOADING, BATTLE HUD (P0-4, P0-5, P1-5, P1-6, P1-7)
        // =====================================================================
        private void BuildVsLoadingScreen(Transform root)
        {
            _vsPanel = CreatePanel(root, "Screen_VS", ColBgCarbon);
            if (TitleKeyArt != null)
            {
                var bg = CreateImage(_vsPanel.transform, "VsBg", TitleKeyArt, Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0.25f));
                var arf = bg.gameObject.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = 16f / 9f;
            }

            _vsLeftPortrait = CreateImage(_vsPanel.transform, "VsLeft", TheDonPortrait, new Vector2(0.05f, 0.22f), new Vector2(0.42f, 0.85f), Color.white);
            _vsLeftPortrait.preserveAspect = true;

            _vsRightPortrait = CreateImage(_vsPanel.transform, "VsRight", TheTsarPortrait, new Vector2(0.58f, 0.22f), new Vector2(0.95f, 0.85f), Color.white);
            _vsRightPortrait.preserveAspect = true;

            var vsLogo = CreateText(_vsPanel.transform, "VsText", "VS", 124, TextAnchor.MiddleCenter, ColGold);
            SetRect(vsLogo.rectTransform, new Vector2(0.40f, 0.42f), new Vector2(0.60f, 0.68f));

            _vsMatchupText = CreateText(_vsPanel.transform, "VsStage", "STAGE: GLOBAL SUMMIT PRESS HALL", 30, TextAnchor.MiddleCenter, new Color(0.88f, 0.96f, 1f));
            SetRect(_vsMatchupText.rectTransform, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.18f));
        }

        private void BuildBattleHud(Transform root)
        {
            _hudPanel = new GameObject("Screen_BattleHUD");
            _hudPanel.transform.SetParent(root, false);
            SetRect(_hudPanel.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);

            _p1PortraitHud = CreateImage(_hudPanel.transform, "P1HudPortrait", TheDonPortrait, new Vector2(0.015f, 0.84f), new Vector2(0.085f, 0.97f), Color.white);
            _p1PortraitHud.preserveAspect = true;
            _p2PortraitHud = CreateImage(_hudPanel.transform, "P2HudPortrait", TheTsarPortrait, new Vector2(0.915f, 0.84f), new Vector2(0.985f, 0.97f), Color.white);
            _p2PortraitHud.preserveAspect = true;

            CreateImage(_hudPanel.transform, "P1HpBg", null, new Vector2(0.09f, 0.905f), new Vector2(0.45f, 0.955f), new Color(0.08f, 0.10f, 0.16f, 0.94f));
            _p1RedFill = CreateFilledBar(_hudPanel.transform, "P1Red", new Vector2(0.092f, 0.908f), new Vector2(0.448f, 0.952f), ColCrimson, Image.OriginHorizontal.Right);
            _p1HpFill = CreateFilledBar(_hudPanel.transform, "P1Hp", new Vector2(0.092f, 0.908f), new Vector2(0.448f, 0.952f), new Color(0.20f, 0.92f, 0.34f), Image.OriginHorizontal.Right);

            CreateImage(_hudPanel.transform, "P2HpBg", null, new Vector2(0.55f, 0.905f), new Vector2(0.91f, 0.955f), new Color(0.08f, 0.10f, 0.16f, 0.94f));
            _p2RedFill = CreateFilledBar(_hudPanel.transform, "P2Red", new Vector2(0.552f, 0.908f), new Vector2(0.908f, 0.952f), ColCrimson, Image.OriginHorizontal.Left);
            _p2HpFill = CreateFilledBar(_hudPanel.transform, "P2Hp", new Vector2(0.552f, 0.908f), new Vector2(0.908f, 0.952f), new Color(0.20f, 0.92f, 0.34f), Image.OriginHorizontal.Left);

            CreateImage(_hudPanel.transform, "P1GuardBg", null, new Vector2(0.23f, 0.875f), new Vector2(0.45f, 0.896f), new Color(0.06f, 0.08f, 0.14f, 0.92f));
            _p1GuardFill = CreateFilledBar(_hudPanel.transform, "P1Guard", new Vector2(0.232f, 0.877f), new Vector2(0.448f, 0.894f), ColCyan, Image.OriginHorizontal.Right);

            CreateImage(_hudPanel.transform, "P2GuardBg", null, new Vector2(0.55f, 0.875f), new Vector2(0.77f, 0.896f), new Color(0.06f, 0.08f, 0.14f, 0.92f));
            _p2GuardFill = CreateFilledBar(_hudPanel.transform, "P2Guard", new Vector2(0.552f, 0.877f), new Vector2(0.768f, 0.894f), ColCyan, Image.OriginHorizontal.Left);

            _p1NameHud = CreateText(_hudPanel.transform, "P1Name", "THE DON", 24, TextAnchor.MiddleLeft, Color.white);
            SetRect(_p1NameHud.rectTransform, new Vector2(0.09f, 0.860f), new Vector2(0.23f, 0.90f));
            _p2NameHud = CreateText(_hudPanel.transform, "P2Name", "THE TSAR", 24, TextAnchor.MiddleRight, Color.white);
            SetRect(_p2NameHud.rectTransform, new Vector2(0.77f, 0.860f), new Vector2(0.91f, 0.90f));

            // MvC3-Style Dark Framed Bench Mini-HP Bars (P1-5)
            BuildBenchMiniBars(_hudPanel.transform, true, _p1BenchHpBars, _p1BenchLabels);
            BuildBenchMiniBars(_hudPanel.transform, false, _p2BenchHpBars, _p2BenchLabels);

            // Center 99 Timer
            CreateImage(_hudPanel.transform, "TimerBg", null, new Vector2(0.46f, 0.865f), new Vector2(0.54f, 0.975f), new Color(0.06f, 0.09f, 0.18f, 0.96f));
            _timerText = CreateText(_hudPanel.transform, "Timer", "99", 54, TextAnchor.MiddleCenter, ColGold);
            SetRect(_timerText.rectTransform, new Vector2(0.46f, 0.865f), new Vector2(0.54f, 0.975f));

            // Bottom MvC3/SFA3 Super Combo Meters with 5 Glowing Stock Pips (P0-5)
            BuildSuperMeterCluster(_hudPanel.transform, true, out _p1SuperFill, _p1SuperPips, out _p1SuperLvText);
            BuildSuperMeterCluster(_hudPanel.transform, false, out _p2SuperFill, _p2SuperPips, out _p2SuperLvText);

            _p1ComboText = CreateText(_hudPanel.transform, "P1Combo", "", 42, TextAnchor.MiddleLeft, ColGold);
            SetRect(_p1ComboText.rectTransform, new Vector2(0.03f, 0.54f), new Vector2(0.36f, 0.70f));
            _p2ComboText = CreateText(_hudPanel.transform, "P2Combo", "", 42, TextAnchor.MiddleRight, ColCyan);
            SetRect(_p2ComboText.rectTransform, new Vector2(0.64f, 0.54f), new Vector2(0.97f, 0.70f));

            // Super Freeze Dramatic Cut-in Banner (P1-7)
            _superCutInRoot = CreatePanel(_hudPanel.transform, "SuperCutInBanner", new Color(0.05f, 0.07f, 0.16f, 0.88f));
            SetRect(_superCutInRoot.GetComponent<RectTransform>(), new Vector2(0f, 0.34f), new Vector2(1f, 0.56f));
            CreateImage(_superCutInRoot.transform, "CutTopLine", null, new Vector2(0f, 0.95f), new Vector2(1f, 1f), ColGold);
            CreateImage(_superCutInRoot.transform, "CutBotLine", null, new Vector2(0f, 0f), new Vector2(1f, 0.05f), ColCyan);
            _superCutInPortrait = CreateImage(_superCutInRoot.transform, "CutPortrait", TheDonPortrait, new Vector2(0.08f, 0.06f), new Vector2(0.28f, 0.94f), Color.white);
            _superCutInPortrait.preserveAspect = true;
            _superCutInTitle = CreateText(_superCutInRoot.transform, "CutTitle", "HYPER COMBO!!", 62, TextAnchor.MiddleLeft, ColGold);
            SetRect(_superCutInTitle.rectTransform, new Vector2(0.31f, 0.12f), new Vector2(0.94f, 0.88f));
            _superCutInRoot.SetActive(false);

            _bannerText = CreateText(_hudPanel.transform, "Banner", "", 58, TextAnchor.MiddleCenter, ColGold);
            SetRect(_bannerText.rectTransform, new Vector2(0.10f, 0.42f), new Vector2(0.90f, 0.58f));

            _netTelemetryText = CreateText(_hudPanel.transform, "NetTelemetry", "", 20, TextAnchor.LowerCenter, ColMint);
            SetRect(_netTelemetryText.rectTransform, new Vector2(0.26f, 0.085f), new Vector2(0.74f, 0.13f));

            // P0-4 FIX: Compact Training Quick Bar moved cleanly to TOP-CENTER below Timer (never overlaps fighters!)
            _trainingBar = new GameObject("TrainingQuickBar");
            _trainingBar.transform.SetParent(_hudPanel.transform, false);
            SetRect(_trainingBar.AddComponent<RectTransform>(), new Vector2(0.34f, 0.785f), new Vector2(0.66f, 0.835f));
            var b1 = CreateButton(_trainingBar.transform, "TrHitbox", "HITBOXES", 16, new Color(0.12f, 0.50f, 0.32f, 0.90f), () => { Battle.ShowHitboxes = !Battle.ShowHitboxes; });
            SetRect(b1.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.32f, 1f));
            var b2 = CreateButton(_trainingBar.transform, "TrRefill", "REFILL ALL", 16, new Color(0.16f, 0.42f, 0.72f, 0.90f), () => { Battle.RefillTrainingResources(); });
            SetRect(b2.GetComponent<RectTransform>(), new Vector2(0.34f, 0f), new Vector2(0.66f, 1f));
            var b3 = CreateButton(_trainingBar.transform, "TrCpu", "CPU ON/OFF", 16, new Color(0.66f, 0.20f, 0.22f, 0.90f), () => { Battle.TrainingCpuActive = !Battle.TrainingCpuActive; });
            SetRect(b3.GetComponent<RectTransform>(), new Vector2(0.68f, 0f), new Vector2(1f, 1f));
        }

        private void BuildBenchMiniBars(Transform parent, bool isLeft, Image[] bars, Text[] labels)
        {
            for (int i = 0; i < 2; i++)
            {
                float yTop = 0.848f - i * 0.042f;
                float yBot = yTop - 0.034f;
                float xMin = isLeft ? 0.09f : 0.73f;
                float xMax = isLeft ? 0.27f : 0.91f;

                var bg = CreateImage(parent, (isLeft ? "P1" : "P2") + $"BenchBg{i}", null, new Vector2(xMin, yBot), new Vector2(xMax, yTop), new Color(0.05f, 0.07f, 0.13f, 0.86f));
                bars[i] = CreateFilledBar(bg.transform, "Hp", new Vector2(0.02f, 0.10f), new Vector2(0.98f, 0.36f), isLeft ? ColGold : ColCyan, isLeft ? Image.OriginHorizontal.Left : Image.OriginHorizontal.Right);
                labels[i] = CreateText(bg.transform, "Lbl", "BENCH", 14, isLeft ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, Color.white);
                SetRect(labels[i].rectTransform, new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.98f));
            }
        }

        private void BuildSuperMeterCluster(Transform parent, bool isLeft, out Image fillBar, Image[] pips, out Text lvText)
        {
            Color accent = isLeft ? ColGold : ColCyan;
            float xBarMin = isLeft ? 0.08f : 0.56f;
            float xBarMax = isLeft ? 0.44f : 0.92f;

            // 5 Stock Pips above partial meter (illuminates Lv 1..5 immediately!)
            float pipW = (xBarMax - xBarMin - 0.020f) / 5f;
            for (int i = 0; i < 5; i++)
            {
                int visualIdx = isLeft ? i : (4 - i);
                float px0 = xBarMin + visualIdx * (pipW + 0.005f);
                pips[i] = CreateImage(parent, (isLeft ? "P1" : "P2") + $"Pip{i}", null, new Vector2(px0, 0.068f), new Vector2(px0 + pipW, 0.086f), new Color(0.14f, 0.18f, 0.26f, 0.92f));
            }

            CreateImage(parent, (isLeft ? "P1" : "P2") + "SuperBg", null, new Vector2(xBarMin, 0.028f), new Vector2(xBarMax, 0.060f), new Color(0.06f, 0.09f, 0.18f, 0.94f));
            fillBar = CreateFilledBar(parent, (isLeft ? "P1" : "P2") + "Super", new Vector2(xBarMin + 0.003f, 0.031f), new Vector2(xBarMax - 0.003f, 0.057f), accent, isLeft ? Image.OriginHorizontal.Left : Image.OriginHorizontal.Right);

            lvText = CreateText(parent, (isLeft ? "P1" : "P2") + "SuperLv", "LV 1", 32, TextAnchor.MiddleCenter, accent);
            SetRect(lvText.rectTransform, isLeft ? new Vector2(0.01f, 0.02f) : new Vector2(0.925f, 0.02f), isLeft ? new Vector2(0.078f, 0.088f) : new Vector2(0.995f, 0.088f));
        }

        private void BuildPauseOverlay(Transform root)
        {
            _pauseOverlay = CreatePanel(root, "Overlay_PauseMoveList", new Color(0.03f, 0.05f, 0.12f, 0.94f));
            var panel = CreateImage(_pauseOverlay.transform, "PauseBox", PanelEsportsSprite, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), Color.white);

            var title = CreateText(panel.transform, "PauseTitle", "PAUSED  //  COMMAND LIST (SFA3 / MvC3)", 40, TextAnchor.MiddleCenter, ColGold);
            SetRect(title.rectTransform, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.96f));

            string moves =
                "UNIVERSAL 3v3 MECHANICS\n" +
                "  * Magic Series Combo: L -> M -> H -> S (Launcher) -> Up (Super Jump) -> Air L/M/H/S\n" +
                "  * Dash / Air Dash / Pushblock (in guard): L + M   |   Factor Viral (X-Factor): L + M + H + S\n" +
                "  * Assist Call: Tap A1 (K/Q) or A2 (L/E)   |   Hard Tag: Hold A1/A2   |   Snapback: 236 + A1/A2 (1 Bar)\n\n" +
                "THE DON (Zoner / Powerhouse)\n" +
                "  * Media Blast (Projectile): 236 + Atk (or Forward + S)      * The Great Wall (Anti-Air): 623 + Atk\n" +
                "  * You're Fired! (Armor Wall Bounce): 214 + Atk (or Back + S)\n" +
                "  * Lv.1 HYPER Prime Time Barrage: M + H (1 Bar)             * Lv.3 ULTIMATE EXECUTIVE OVERRIDE: Down + S + M + H (3 Bars)\n\n" +
                "THE TSAR (Rushdown / Judo & Sambo)\n" +
                "  * Kodiak Charge (Pressure): 236 + Atk (or Forward + S)      * Frost DP (Invuln Anti-Air): 623 + Atk\n" +
                "  * Ippon Slam (Ground Bounce): 214 + Atk (or Back + S)\n" +
                "  * Lv.1 HYPER Red Square Rush: M + H (1 Bar)                * Lv.3 ULTIMATE IRON CURTAIN: Down + S + M + H (3 Bars)";

            var body = CreateText(panel.transform, "MoveListBody", moves, 21, TextAnchor.UpperLeft, Color.white);
            SetRect(body.rectTransform, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.82f));

            var resume = CreateStyledBtn(panel.transform, "BtnResume", "RESUME (ESC)", 21, CardGoldSprite, ColMint, () => { Battle.IsPaused = false; SyncPauseOverlay(false); });
            SetRect(resume.GetComponent<RectTransform>(), new Vector2(0.05f, 0.06f), new Vector2(0.26f, 0.16f));
            _firstPauseButton = resume.gameObject;

            var opt = CreateStyledBtn(panel.transform, "BtnPauseOpt", "OPTIONS", 21, CardDarkSprite, new Color(0.22f, 0.36f, 0.56f), () => { SyncPauseOverlay(false); OpenOptions(ArcadeScreenState.Battle); });
            SetRect(opt.GetComponent<RectTransform>(), new Vector2(0.28f, 0.06f), new Vector2(0.49f, 0.16f));

            var sel = CreateStyledBtn(panel.transform, "BtnToSelect", "CHAR SELECT", 21, CardDarkSprite, new Color(0.20f, 0.42f, 0.72f), () => { Battle.StopMatch(); SyncPauseOverlay(false); SwitchScreen(ArcadeScreenState.CharacterSelect); });
            SetRect(sel.GetComponent<RectTransform>(), new Vector2(0.51f, 0.06f), new Vector2(0.72f, 0.16f));

            var menu = CreateStyledBtn(panel.transform, "BtnToMenu", "MAIN MENU", 21, CardDarkSprite, ColCrimson, () => { Battle.StopMatch(); SyncPauseOverlay(false); SwitchScreen(ArcadeScreenState.MainMenu); });
            SetRect(menu.GetComponent<RectTransform>(), new Vector2(0.74f, 0.06f), new Vector2(0.95f, 0.16f));

            _pauseOverlay.SetActive(false);
        }

        private void BuildVictoryScreen(Transform root)
        {
            _victoryPanel = CreatePanel(root, "Screen_Victory", new Color(0.04f, 0.06f, 0.13f, 0.96f));
            var frame = CreateImage(_victoryPanel.transform, "VicPortraitFrame", PanelEsportsSprite, new Vector2(0.05f, 0.18f), new Vector2(0.43f, 0.86f), Color.white);
            _victoryPortrait = CreateImage(frame.transform, "VictoryPortrait", TheDonPortrait, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), Color.white);
            _victoryPortrait.preserveAspect = true;

            _victoryTitleText = CreateText(_victoryPanel.transform, "VictoryTitle", "TEAM 1 WINS!", 64, TextAnchor.MiddleLeft, ColGold);
            SetRect(_victoryTitleText.rectTransform, new Vector2(0.47f, 0.66f), new Vector2(0.95f, 0.82f));

            _victoryQuoteText = CreateText(_victoryPanel.transform, "VictoryQuote", "", 26, TextAnchor.UpperLeft, Color.white);
            SetRect(_victoryQuoteText.rectTransform, new Vector2(0.47f, 0.30f), new Vector2(0.95f, 0.62f));

            var rematch = CreateStyledBtn(_victoryPanel.transform, "BtnRematch", "REMATCH", 24, CardGoldSprite, ColCrimson, () => { Audio?.PlayUiConfirm(); Battle.StartMatch(_draftConfig); SwitchScreen(ArcadeScreenState.Battle); });
            SetRect(rematch.GetComponent<RectTransform>(), new Vector2(0.47f, 0.14f), new Vector2(0.62f, 0.24f));
            _firstVictoryButton = rematch.gameObject;

            var select = CreateStyledBtn(_victoryPanel.transform, "BtnCharSel", "CHAR SELECT", 24, CardDarkSprite, new Color(0.20f, 0.45f, 0.80f), () => { Audio?.PlayUiConfirm(); SwitchScreen(ArcadeScreenState.CharacterSelect); });
            SetRect(select.GetComponent<RectTransform>(), new Vector2(0.64f, 0.14f), new Vector2(0.79f, 0.24f));

            var menu = CreateStyledBtn(_victoryPanel.transform, "BtnVicMenu", "MAIN MENU", 24, CardDarkSprite, new Color(0.28f, 0.28f, 0.36f), () => { Audio?.PlayUiConfirm(); SwitchScreen(ArcadeScreenState.MainMenu); });
            SetRect(menu.GetComponent<RectTransform>(), new Vector2(0.81f, 0.14f), new Vector2(0.96f, 0.24f));
        }

        private void OpenSelect(GamePlayMode mode)
        {
            ApplySettingsToSessionAndAudio();
            _draftConfig.Mode = mode;
            _editingTeam = 0;
            _editingSlot = 0;
            RefreshSelectUI();
            SwitchScreen(ArcadeScreenState.CharacterSelect);
        }

        private void AssignSelectedFighter(int charId)
        {
            Audio?.PlayUiConfirm();
            var ids = _editingTeam == 0 ? _draftConfig.Team1CharIds : _draftConfig.Team2CharIds;
            ids[_editingSlot] = charId;
            _editingSlot = (_editingSlot + 1) % 3;
            RefreshSelectUI();
        }

        private static string GetAssistMoveLabel(int charId, AssistSlotType assist)
        {
            ref readonly var spec = ref FighterRosterCatalog.Get(charId);
            MoveKind mk = assist == AssistSlotType.Alpha ? spec.AssistAlphaMove
                : (assist == AssistSlotType.Beta ? spec.AssistBetaMove : spec.AssistGammaMove);
            string moveName = spec.TryGetMove(mk, out SimMoveSpec m) ? m.Name : mk.ToString();
            return $"ASSIST {assist}: {moveName}";
        }

        private void RefreshSelectUI()
        {
            string modeLabel = _draftConfig.Mode.ToString().ToUpperInvariant();
            _selectHeaderText.text = $"PLAYER SELECT — 3v3 TAG ({modeLabel})";

            // P1-5 FIX: Preview currently active editing slot on that team!
            int slot1 = _editingTeam == 0 ? _editingSlot : 0;
            int slot2 = _editingTeam == 1 ? _editingSlot : 0;

            int p1Id = _draftConfig.Team1CharIds[slot1];
            int p2Id = _draftConfig.Team2CharIds[slot2];
            _p1PreviewPortrait.sprite = GetPortrait(p1Id);
            _p1PreviewPortrait.color = GameSessionConfig.PaletteTints[_draftConfig.Team1Palettes[slot1] % GameSessionConfig.PaletteTints.Length];
            _p1StatusText.text = $"SLOT {slot1 + 1}: {FighterRosterCatalog.Get(p1Id).DisplayName}";
            _p1AssistInfoText.text = GetAssistMoveLabel(p1Id, _draftConfig.Team1Assists[slot1]);

            _p2PreviewPortrait.sprite = GetPortrait(p2Id);
            _p2PreviewPortrait.color = GameSessionConfig.PaletteTints[_draftConfig.Team2Palettes[slot2] % GameSessionConfig.PaletteTints.Length];
            _p2StatusText.text = $"SLOT {slot2 + 1}: {FighterRosterCatalog.Get(p2Id).DisplayName}";
            _p2AssistInfoText.text = GetAssistMoveLabel(p2Id, _draftConfig.Team2Assists[slot2]);

            string[] roleTags = { "1: POINT", "2: ASS-1", "3: ASS-2" };
            for (int i = 0; i < 3; i++)
            {
                bool active1 = _editingTeam == 0 && _editingSlot == i;
                _p1SlotFrames[i].color = active1 ? new Color(0.86f, 0.58f, 0.12f, 0.96f) : new Color(0.10f, 0.15f, 0.26f, 0.94f);
                _p1SlotLabels[i].text = $"{roleTags[i]}\n{FighterRosterCatalog.Get(_draftConfig.Team1CharIds[i]).DisplayName}\n[{_draftConfig.Team1Assists[i]}] P{_draftConfig.Team1Palettes[i] + 1}";

                bool active2 = _editingTeam == 1 && _editingSlot == i;
                _p2SlotFrames[i].color = active2 ? new Color(0.14f, 0.56f, 0.78f, 0.96f) : new Color(0.10f, 0.15f, 0.26f, 0.94f);
                _p2SlotLabels[i].text = $"{roleTags[i]}\n{FighterRosterCatalog.Get(_draftConfig.Team2CharIds[i]).DisplayName}\n[{_draftConfig.Team2Assists[i]}] P{_draftConfig.Team2Palettes[i] + 1}";
            }

            if (_donGridBorder != null)
                _donGridBorder.color = (_editingTeam == 0 && _draftConfig.Team1CharIds[_editingSlot] == 0) ? ColGold : new Color(0.55f, 0.44f, 0.16f);
            if (_tsarGridBorder != null)
                _tsarGridBorder.color = (_editingTeam == 1 && _draftConfig.Team2CharIds[_editingSlot] == 1) ? ColCyan : new Color(0.18f, 0.48f, 0.62f);
        }

        private void BeginVsLoading()
        {
            ApplySettingsToSessionAndAudio();
            _vsLeftPortrait.sprite = GetPortrait(_draftConfig.Team1CharIds[0]);
            _vsRightPortrait.sprite = GetPortrait(_draftConfig.Team2CharIds[0]);
            _vsMatchupText.text = $"STAGE: GLOBAL SUMMIT PRESS HALL  //  MODE: {_draftConfig.Mode}  //  CONTROL: {_draftConfig.ControlType}\nTIP: Chain L -> M -> H -> S (Launcher) -> Up -> Air Combo!";
            _vsTimer = 1.5f;
            SwitchScreen(ArcadeScreenState.VsLoading);
        }

        public void SyncPauseOverlay(bool paused)
        {
            if (_pauseOverlay != null) _pauseOverlay.SetActive(paused);
            if (paused && EventSystem.current != null && _firstPauseButton != null)
                EventSystem.current.SetSelectedGameObject(_firstPauseButton);
        }

        public void OnMatchFinished(in MatchSnapshot finalState)
        {
            bool t1Won = finalState.Outcome != MatchOutcome.Team2Wins;
            int winCharId = t1Won ? finalState.Team1.GetActivePointCopy().CharacterId : finalState.Team2.GetActivePointCopy().CharacterId;
            _victoryPortrait.sprite = GetPortrait(winCharId);
            _victoryTitleText.text = t1Won ? "TEAM 1 VICTORY!!" : "TEAM 2 VICTORY!!";
            string[] pool = winCharId == FighterRosterCatalog.IdTheDon ? DonWinQuotes : TsarWinQuotes;
            int durSecs = SimulationRunner.MaxRoundSeconds - finalState.RoundTimerFrames / 60;
            _victoryQuoteText.text = pool[finalState.Frame % pool.Length] +
                $"\n\nMatch Duration: {durSecs}s   |   Alive: {finalState.Team1.AliveCount} vs {finalState.Team2.AliveCount}\n" +
                $"Max Combo: P1 {finalState.Team1.MaxComboAchieved} Hits ({finalState.Team1.TotalDamageDealt / 1000}k dmg)  vs  P2 {finalState.Team2.MaxComboAchieved} Hits ({finalState.Team2.TotalDamageDealt / 1000}k dmg)";
            SwitchScreen(ArcadeScreenState.Victory);
            Audio?.PlayMusic(MusicTrackKind.Victory);
        }

        private void SwitchScreen(ArcadeScreenState next)
        {
            _screen = next;
            _titlePanel.SetActive(next == ArcadeScreenState.Title);
            _menuPanel.SetActive(next == ArcadeScreenState.MainMenu);
            _selectPanel.SetActive(next == ArcadeScreenState.CharacterSelect);
            _optionsPanel.SetActive(next == ArcadeScreenState.Options);
            _vsPanel.SetActive(next == ArcadeScreenState.VsLoading);
            _hudPanel.SetActive(next == ArcadeScreenState.Battle);
            _victoryPanel.SetActive(next == ArcadeScreenState.Victory);

            if (next == ArcadeScreenState.Battle && Battle != null && Battle.IsPaused)
                SyncPauseOverlay(true);

            // Set initial Keyboard/Gamepad focus for Steam Deck & Arcade Stick navigation (P1-1)
            if (EventSystem.current != null)
            {
                GameObject focusTarget = next switch
                {
                    ArcadeScreenState.MainMenu => _menuButtons[0] != null ? _menuButtons[0].gameObject : null,
                    ArcadeScreenState.CharacterSelect => _firstSelectButton,
                    ArcadeScreenState.Options => _firstOptionsButton,
                    ArcadeScreenState.Victory => _firstVictoryButton,
                    _ => null
                };
                if (focusTarget != null) EventSystem.current.SetSelectedGameObject(focusTarget);
            }

            if (next == ArcadeScreenState.MainMenu && _menuNetBadgeText != null)
                _menuNetBadgeText.text = $"ONLINE  •  60 FPS LOCK  •  INPUT DELAY: {_settings.InputDelayFrames}F  •  {_settings.ControlType.ToString().ToUpperInvariant()}";

            if (next == ArcadeScreenState.Title || next == ArcadeScreenState.MainMenu || next == ArcadeScreenState.Options)
                Audio?.PlayMusic(MusicTrackKind.Title);
            else if (next == ArcadeScreenState.CharacterSelect)
                Audio?.PlayMusic(MusicTrackKind.CharSelect);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool backPressed = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);

            if (_screen == ArcadeScreenState.Title)
            {
                bool anyStart = (kb != null && kb.anyKey.wasPressedThisFrame) ||
                                (pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame));
                if (anyStart)
                {
                    Audio?.UnlockWebAudio();
                    Audio?.PlayUiConfirm();
                    SwitchScreen(ArcadeScreenState.MainMenu);
                }
            }
            else if (_screen == ArcadeScreenState.MainMenu)
            {
                // Highlight whichever Main Menu card is currently focused via Keyboard/Gamepad (P1-1)
                GameObject sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                for (int i = 0; i < _menuButtons.Length; i++)
                {
                    if (_menuCardImages[i] == null || _menuButtons[i] == null) continue;
                    bool isFocused = sel == _menuButtons[i].gameObject || (sel == null && i == 0);
                    _menuCardImages[i].sprite = isFocused ? CardGoldSprite : CardDarkSprite;
                }
            }
            else if (_screen == ArcadeScreenState.CharacterSelect)
            {
                if (backPressed)
                {
                    Audio?.PlayUiMove();
                    SwitchScreen(ArcadeScreenState.MainMenu);
                }
            }
            else if (_screen == ArcadeScreenState.Options)
            {
                if (backPressed)
                {
                    Audio?.PlayUiMove();
                    SwitchScreen(_optionsReturnScreen);
                }
            }
            else if (_screen == ArcadeScreenState.VsLoading)
            {
                _vsTimer -= Time.unscaledDeltaTime;
                if (_vsTimer <= 0f)
                {
                    Battle.StartMatch(_draftConfig);
                    SwitchScreen(ArcadeScreenState.Battle);
                }
            }
            else if (_screen == ArcadeScreenState.Battle && Battle != null && Battle.Sim != null)
            {
                UpdateHud();
            }
        }

        private void UpdateHud()
        {
            var s = Battle.Sim.State;
            var p1 = s.Team1.GetActivePointCopy();
            var p2 = s.Team2.GetActivePointCopy();

            _p1PortraitHud.sprite = GetPortrait(p1.CharacterId);
            _p2PortraitHud.sprite = GetPortrait(p2.CharacterId);
            _p1NameHud.text = FighterRosterCatalog.Get(p1.CharacterId).DisplayName + (s.Team1.FactorViralFramesRemaining > 0 ? " [VIRAL]" : "");
            _p2NameHud.text = FighterRosterCatalog.Get(p2.CharacterId).DisplayName + (s.Team2.FactorViralFramesRemaining > 0 ? " [VIRAL]" : "");

            _p1HpFill.fillAmount = Mathf.Clamp01((float)p1.CurrentHealth / Mathf.Max(1, p1.MaxHealth));
            _p1RedFill.fillAmount = Mathf.Clamp01((float)p1.RedRecoverableHealth / Mathf.Max(1, p1.MaxHealth));
            _p2HpFill.fillAmount = Mathf.Clamp01((float)p2.CurrentHealth / Mathf.Max(1, p2.MaxHealth));
            _p2RedFill.fillAmount = Mathf.Clamp01((float)p2.RedRecoverableHealth / Mathf.Max(1, p2.MaxHealth));

            _p1GuardFill.fillAmount = Mathf.Clamp01((float)p1.GuardGauge / SimulationRunner.GuardGaugeMax);
            _p2GuardFill.fillAmount = Mathf.Clamp01((float)p2.GuardGauge / SimulationRunner.GuardGaugeMax);

            // P0-5 FIX: 5 glowing stock pips + partial fill bar
            UpdateSuperCluster(s.Team1.SuperMeter, _p1SuperFill, _p1SuperPips, _p1SuperLvText, ColGold);
            UpdateSuperCluster(s.Team2.SuperMeter, _p2SuperFill, _p2SuperPips, _p2SuperLvText, ColCyan);

            // P1-5 FIX: Dark framed MvC3 Bench Mini-HP Bars
            UpdateBenchBars(s.Team1, _p1BenchHpBars, _p1BenchLabels);
            UpdateBenchBars(s.Team2, _p2BenchHpBars, _p2BenchLabels);

            int secs = Mathf.Clamp(s.RoundTimerFrames / SimulationRunner.FixedFps, 0, 99);
            _timerText.text = secs.ToString("00");

            _p1ComboText.text = s.Team1.ComboHitCount >= 2 ? $"{s.Team1.ComboHitCount} HITS!\n{GetComboCallout(s.Team1.ComboHitCount)}" : "";
            _p2ComboText.text = s.Team2.ComboHitCount >= 2 ? $"{s.Team2.ComboHitCount} HITS!\n{GetComboCallout(s.Team2.ComboHitCount)}" : "";

            // P1-7 FIX: Dramatic Super Cut-in Banner during SuperFreezeFrames
            bool showCutIn = s.SuperFreezeFrames > 0;
            if (_superCutInRoot != null)
            {
                _superCutInRoot.SetActive(showCutIn);
                if (showCutIn)
                {
                    var caster = s.SuperFreezeTeam == 0 ? p1 : p2;
                    _superCutInPortrait.sprite = GetPortrait(caster.CharacterId);
                    _superCutInTitle.text = caster.ActiveMoveKind == MoveKind.HyperLv3
                        ? $"{FighterRosterCatalog.Get(caster.CharacterId).DisplayName} — LEVEL 3 ULTIMATE!!"
                        : $"{FighterRosterCatalog.Get(caster.CharacterId).DisplayName} — HYPER COMBO!!";
                    _superCutInTitle.color = s.SuperFreezeTeam == 0 ? ColGold : ColCyan;
                }
            }

            _bannerText.text = (!showCutIn && Battle.ActiveBannerTimer > 0f) ? Battle.ActiveBannerText : "";
            _trainingBar.SetActive(Battle.Session.Mode == GamePlayMode.Training);

            if (Battle.Session.ShowRollbackTelemetry && Battle.Session.Mode == GamePlayMode.OnlineRollbackLab && Battle.RollbackP1 != null)
                _netTelemetryText.text = $"GGPO ROLLBACK  |  PING: {Battle.GetEstimatedPingMs()}ms  |  DELAY: {Battle.Session.InputDelayFrames}F  |  ROLLBACKS: {Battle.RollbackP1.RollbackCount}  |  DESYNC: {(Battle.RollbackP1.DesyncDetected ? "YES" : "0")}";
            else
                _netTelemetryText.text = "";
        }

        private static void UpdateSuperCluster(int meter, Image fillBar, Image[] pips, Text lvText, Color accent)
        {
            int lv = meter / 1000;
            bool isMax = meter >= SimulationRunner.MaxSuperMeter;
            fillBar.fillAmount = isMax ? 1f : Mathf.Clamp01((meter % 1000) / 1000f);
            lvText.text = isMax ? "MAX" : $"LV {lv}";
            float pulse = 0.80f + 0.20f * Mathf.Sin(Time.time * 10f);
            for (int i = 0; i < 5; i++)
            {
                bool lit = i < lv;
                pips[i].color = lit ? (accent * (lv >= 3 ? pulse : 1f)) : new Color(0.14f, 0.18f, 0.26f, 0.92f);
            }
        }

        private static void UpdateBenchBars(in TeamState team, Image[] bars, Text[] labels)
        {
            int slotOut = 0;
            for (int i = 0; i < 3 && slotOut < 2; i++)
            {
                if (i == team.ActivePointIndex) continue;
                var m = team.GetSlotCopy(i);
                float ratio = m.IsAlive ? Mathf.Clamp01((float)m.CurrentHealth / Mathf.Max(1, m.MaxHealth)) : 0f;
                bars[slotOut].fillAmount = ratio;
                string name = FighterRosterCatalog.Get(m.CharacterId).DisplayName;
                labels[slotOut].text = m.IsAlive ? $"{name}  {Mathf.RoundToInt(ratio * 100)}%" : $"{name}  [K.O.]";
                labels[slotOut].color = m.IsAlive ? Color.white : new Color(0.55f, 0.55f, 0.60f);
                slotOut++;
            }
        }

        private static string GetComboCallout(int hits)
        {
            if (hits >= 12) return "EXECUTIVE OVERRIDE!!";
            if (hits >= 8) return "GLOBAL CRISIS!!";
            if (hits >= 5) return "BREAKING NEWS!";
            return "HYPER CHAIN!";
        }

        private Sprite GetPortrait(int charId) =>
            charId == FighterRosterCatalog.IdTheDon ? TheDonPortrait : TheTsarPortrait;

        private static void SetRect(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetRect(go.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetRect(go.AddComponent<RectTransform>(), min, max);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private static Image CreateFilledBar(Transform parent, string name, Vector2 min, Vector2 max, Color color, Image.OriginHorizontal origin)
        {
            var tex = Texture2D.whiteTexture;
            var spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            var img = CreateImage(parent, name, spr, min, max, color);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)origin;
            img.fillAmount = 1f;
            return img;
        }

        private Text CreateText(Transform parent, string name, string content, int size, TextAnchor align, Color color, bool useOutline = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = color;
            if (useOutline)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.82f);
                outline.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        private Button CreateButton(Transform parent, string name, string label, int fontSize, Color bgColor, UnityEngine.Events.UnityAction onClick, bool useOutline = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var txt = CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, Color.white, useOutline);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one);
            return btn;
        }

        private Button CreateStyledBtn(Transform parent, string name, string label, int fontSize, Sprite sprite, Color fallbackCol, UnityEngine.Events.UnityAction onClick)
        {
            var btn = CreateButton(parent, name, label, fontSize, sprite != null ? Color.white : fallbackCol, onClick);
            if (sprite != null) btn.GetComponent<Image>().sprite = sprite;
            return btn;
        }
    }
}
