using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Fighter.Core;
using Fighter.Characters;
using Fighter.Animation;
using Fighter.Presentation;
using Fighter.Simulation.Core;

namespace Fighter.UI
{
    /// <summary>
    /// Pointer hover helper attached strictly to each roster grid tile root (zero child raycast interference).
    /// </summary>
    public class RosterTilePointerHandler : MonoBehaviour, IPointerEnterHandler
    {
        public int CharId;
        public Action<int> OnHover;

        public void OnPointerEnter(PointerEventData eventData) => OnHover?.Invoke(CharId);
    }

    /// <summary>
    /// Scene 03_CharacterSelect — Authentic Marvel vs. Capcom 3 Style 3v3 Squad & 5-Stage Select:
    /// - 13 100%-Unique World Leaders (ZERO clones / duplicates in roster!)
    /// - Strict MvC3 Zero-Duplicate Team Rule: you CANNOT pick the same character across your 3 slots!
    ///   Locked tiles visibly dim with "1P·1 / 1P·2 / 1P·3" stamps; clicking an already-locked teammate is blocked.
    /// - Sequential MvC3 pick flow (Empty -> POINT -> MID -> ANCHOR) with instant Assist selection (Alpha/Beta/Gamma),
    ///   1-click Undo/Clear slot, Quick Random Squad button, and full Mouse + WASD/Arrows + Gamepad support.
    /// - Visual 5-Stage Thumbnail Selector (OEA, Washington, Kremlin, Buckingham Palace, ONU).
    /// </summary>
    public class CharacterSelect3v3Controller : MonoBehaviour
    {
        public HD2DAssetCatalogSO ArtCatalog;
        public Sprite CardDarkSprite;
        public Sprite CardGoldSprite;
        public Sprite PanelEsportsSprite;

        private const int GridCols = 5;
        private int _editingTeam = 0;
        private int _editingSlot = 0;
        private int _cursorCharId = 0;
        private int _p1DisplayCharId = 0;
        private int _p2DisplayCharId = 1;
        private int _lastConfirmedTeam = 0;
        private float _confirmFlashTimer;
        private float _rejectFlashTimer;
        private float _animClock;

        // -1 = Empty / Not yet picked (authentic MvC3 pick progression!)
        private readonly int[] _team1Picked = { -1, -1, -1 };
        private readonly int[] _team2Picked = { -1, -1, -1 };

        private Text _headerText;
        private Text _statusFeedbackText;
        private Text _editTeamBtnText;
        private Button _fightBtn;
        private Image _fightBtnImg;
        private Text _fightBtnText;

        private Image _p1PortraitImg, _p2PortraitImg;
        private Image _p1SpritePreview, _p2SpritePreview;
        private Text _p1NameText, _p1ArchText;
        private Text _p2NameText, _p2ArchText;
        private readonly Image[] _p1StatBars = new Image[5];
        private readonly Image[] _p2StatBars = new Image[5];
        private readonly Button[] _p1SlotBtns = new Button[3];
        private readonly Button[] _p2SlotBtns = new Button[3];
        private readonly Image[] _p1SlotPorts = new Image[3];
        private readonly Image[] _p2SlotPorts = new Image[3];
        private readonly Text[] _p1SlotTexts = new Text[3];
        private readonly Text[] _p2SlotTexts = new Text[3];

        private Text _assistDetailText;
        private Text _signatureMoveText;
        private Text _colorBtnText;
        private Image _colorSwatchImg;
        private Material _p1PreviewMat;
        private Material _p2PreviewMat;
        private Image[] _tileBorders;
        private Image[] _tilePortraits;
        private Image[] _tileLockOverlay;
        private Image[] _tileP1BadgeBg;
        private Text[] _tileP1BadgeTxt;
        private Image[] _tileP2BadgeBg;
        private Text[] _tileP2BadgeTxt;
        private RectTransform[] _tileRects;
        private Image _cursorHighlightFrame;

        private readonly Image[] _stageCardBorders = new Image[5];
        private static readonly string[] StageShortNames = { "OEA", "WASHINGTON", "KREMLIN", "BUCKINGHAM", "ONU" };

        private void Start()
        {
            InitializeSelectScreen();
        }

        private void OnEnable()
        {
            if (Application.isPlaying && _p1NameText == null && transform.Find("CharSelectCanvas") != null)
                InitializeSelectScreen();
        }

        public void InitializeSelectScreen()
        {
            var old = transform.Find("CharSelectCanvas");
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }

            var s = GameSession25D.Instance;
            int count = ArticulatedFighterBuilder.Presets.Length;

            // MvC3 flow: 1P starts with 3 empty slots to pick cleanly (no stale overrides!)
            _team1Picked[0] = -1;
            _team1Picked[1] = -1;
            _team1Picked[2] = -1;

            if (s.Mode == ArcadeMode25D.Versus3v3Local2P)
            {
                _team2Picked[0] = -1;
                _team2Picked[1] = -1;
                _team2Picked[2] = -1;
            }
            else
            {
                // Auto-populate 3 guaranteed-unique CPU fighters (customizable via Edit Team 2!)
                SanitizeUniqueTeam(s.Team2Ids, count);
                for (int i = 0; i < 3; i++) _team2Picked[i] = s.Team2Ids[i];
            }

            _editingTeam = 0;
            _editingSlot = 0;
            _cursorCharId = 0;
            _p1DisplayCharId = 0;
            _p2DisplayCharId = _team2Picked[0] >= 0 ? _team2Picked[0] : 1;

            BuildUI();
            _statusFeedbackText.text = "1P: SELECT YOUR 1ST FIGHTER (POINT)  —  NO DUPLICATES!  (PRESS C FOR COLOR)";
            FighterAudioManager.Instance?.PlayMusic(MusicTrackKind.CharSelect);
            RefreshAll();
        }

        public int[] GetPickedTeamIds(int teamIdx) => teamIdx == 0 ? _team1Picked : _team2Picked;

        private static void SanitizeUniqueTeam(int[] team, int rosterCount)
        {
            for (int i = 0; i < 3; i++)
                team[i] = Mathf.Clamp(team[i], 0, rosterCount - 1);

            for (int i = 1; i < 3; i++)
            {
                bool dup = false;
                for (int j = 0; j < i; j++)
                    if (team[i] == team[j]) dup = true;
                if (!dup) continue;
                for (int cand = 0; cand < rosterCount; cand++)
                {
                    bool used = false;
                    for (int k = 0; k < 3; k++) if (team[k] == cand) used = true;
                    if (!used) { team[i] = cand; break; }
                }
            }
        }

        private void BuildUI()
        {
            var canvas = ArcadeUiKit.CreateArcadeCanvas(transform, "CharSelectCanvas");
            var bgSolid = ArcadeUiKit.MakeBox(canvas.transform, "Bg", Vector2.zero, Vector2.one, new Color(0.032f, 0.045f, 0.10f, 1f));
            bgSolid.raycastTarget = false;

            if (ArtCatalog != null && ArtCatalog.TitleKeyArtHD != null)
            {
                var bg = ArcadeUiKit.MakeBox(canvas.transform, "KeyBg", Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0.12f), ArtCatalog.TitleKeyArtHD);
                bg.raycastTarget = false;
                var arf = bg.gameObject.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = 16f / 9f;
            }

            var s = GameSession25D.Instance;
            var hdr = ArcadeUiKit.MakeBox(canvas.transform, "HdrBar", new Vector2(0.16f, 0.912f), new Vector2(0.84f, 0.990f), Color.white, CardDarkSprite);
            hdr.raycastTarget = false;
            _headerText = ArcadeUiKit.MakeText(hdr.transform, "HdrTxt", $"3v3 MARVEL-STYLE SQUAD SELECT  —  {s.Mode}", 28, TextAnchor.MiddleCenter, ArcadeUiKit.ColGold, Vector2.zero, Vector2.one);
            _headerText.raycastTarget = false;

            // Left & Right HD-2D Hero Showcases (Portrait + Live 8-Frame Full-Body Idle Sprite!)
            BuildHeroShowcase(canvas.transform, 0, 0.015f, 0.295f, ArcadeUiKit.ColGold, out _p1PortraitImg, out _p1SpritePreview);
            BuildHeroShowcase(canvas.transform, 1, 0.705f, 0.985f, ArcadeUiKit.ColCyan, out _p2PortraitImg, out _p2SpritePreview);

            // Lower Team Stat Cards + MvC3 3-Slot Portrait Trays (click any slot to edit/clear!)
            BuildTeamPanel(canvas.transform, 0, 0.015f, 0.295f, ArcadeUiKit.ColGold, out _p1NameText, out _p1ArchText, _p1StatBars, _p1SlotBtns, _p1SlotPorts, _p1SlotTexts);
            BuildTeamPanel(canvas.transform, 1, 0.705f, 0.985f, ArcadeUiKit.ColCyan, out _p2NameText, out _p2ArchText, _p2StatBars, _p2SlotBtns, _p2SlotPorts, _p2SlotTexts);

            // Central 5x3 Roster Grid (13 100%-Unique World Leaders — ZERO Clones!)
            var gridBox = ArcadeUiKit.MakeBox(canvas.transform, "GridBox", new Vector2(0.305f, 0.435f), new Vector2(0.695f, 0.895f), Color.white, PanelEsportsSprite);
            gridBox.raycastTarget = false;
            var gridLbl = ArcadeUiKit.MakeText(gridBox.transform, "GridLbl", $"CHOOSE 3 UNIQUE FIGHTERS ({ArticulatedFighterBuilder.Presets.Length} WORLD LEADERS  •  NO REPEATS)", 14, TextAnchor.MiddleCenter, Color.white, new Vector2(0.02f, 0.912f), new Vector2(0.98f, 0.985f));
            gridLbl.raycastTarget = false;

            int total = ArticulatedFighterBuilder.Presets.Length;
            int rows = Mathf.CeilToInt(total / (float)GridCols);
            _tileBorders = new Image[total];
            _tilePortraits = new Image[total];
            _tileLockOverlay = new Image[total];
            _tileP1BadgeBg = new Image[total];
            _tileP1BadgeTxt = new Text[total];
            _tileP2BadgeBg = new Image[total];
            _tileP2BadgeTxt = new Text[total];
            _tileRects = new RectTransform[total];

            float padX = 0.020f, padY = 0.022f;
            float cellW = (0.960f - padX * (GridCols - 1)) / GridCols;
            float cellH = (0.875f - padY * (rows - 1)) / rows;

            for (int i = 0; i < total; i++)
            {
                int charId = i;
                var preset = ArticulatedFighterBuilder.Presets[i];
                int col = i % GridCols;
                int row = i / GridCols;
                // Center the final row (3 fighters on row 2) nicely!
                int itemsInRow = (row == rows - 1 && total % GridCols != 0) ? (total % GridCols) : GridCols;
                float rowOffsetX = (GridCols - itemsInRow) * (cellW + padX) * 0.5f;

                float x0 = 0.020f + rowOffsetX + col * (cellW + padX);
                float y1 = 0.898f - row * (cellH + padY);
                float y0 = y1 - cellH;

                var tile = ArcadeUiKit.MakeBox(gridBox.transform, $"FighterTile_{charId}", new Vector2(x0, y0), new Vector2(x0 + cellW, y1), preset.Rim);
                tile.raycastTarget = true;
                _tileBorders[i] = tile;
                _tileRects[i] = tile.rectTransform;

                var handler = tile.gameObject.AddComponent<RosterTilePointerHandler>();
                handler.CharId = charId;
                handler.OnHover = OnHoverFighterTile;

                var btn = tile.gameObject.AddComponent<Button>();
                btn.targetGraphic = tile;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectFighterForActiveSlot(charId));

                Sprite port = ArtCatalog != null ? ArtCatalog.GetPortrait(charId) : null;
                var pImg = ArcadeUiKit.MakeBox(tile.transform, "Port", new Vector2(0.05f, 0.25f), new Vector2(0.95f, 0.95f), Color.white, port);
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;
                _tilePortraits[i] = pImg;

                // MvC3 Locked-Dim overlay when character is already picked by active team
                _tileLockOverlay[i] = ArcadeUiKit.MakeBox(tile.transform, "LockDim", new Vector2(0.05f, 0.25f), new Vector2(0.95f, 0.95f), new Color(0.02f, 0.03f, 0.08f, 0.58f));
                _tileLockOverlay[i].raycastTarget = false;
                _tileLockOverlay[i].gameObject.SetActive(false);

                var lblBg = ArcadeUiKit.MakeBox(tile.transform, "LblBg", new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.26f), new Color(0.04f, 0.06f, 0.12f, 0.95f));
                lblBg.raycastTarget = false;
                var lblTxt = ArcadeUiKit.MakeText(tile.transform, "Lbl", preset.DisplayName.Replace("THE ", ""), 10, TextAnchor.MiddleCenter, Color.white, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.26f));
                lblTxt.raycastTarget = false;

                // 1P & 2P Locked Slot Badges (top-left gold, top-right cyan)
                _tileP1BadgeBg[i] = ArcadeUiKit.MakeBox(tile.transform, "Badge1P", new Vector2(0.03f, 0.71f), new Vector2(0.50f, 0.97f), new Color(0.96f, 0.72f, 0.08f, 0.98f));
                _tileP1BadgeBg[i].raycastTarget = false;
                _tileP1BadgeTxt[i] = ArcadeUiKit.MakeText(_tileP1BadgeBg[i].transform, "Txt", "1P·1", 10, TextAnchor.MiddleCenter, new Color(0.05f, 0.05f, 0.08f), Vector2.zero, Vector2.one, false);
                _tileP1BadgeTxt[i].raycastTarget = false;
                _tileP1BadgeBg[i].gameObject.SetActive(false);

                _tileP2BadgeBg[i] = ArcadeUiKit.MakeBox(tile.transform, "Badge2P", new Vector2(0.50f, 0.71f), new Vector2(0.97f, 0.97f), new Color(0.10f, 0.78f, 0.96f, 0.98f));
                _tileP2BadgeBg[i].raycastTarget = false;
                _tileP2BadgeTxt[i] = ArcadeUiKit.MakeText(_tileP2BadgeBg[i].transform, "Txt", "2P·1", 10, TextAnchor.MiddleCenter, new Color(0.04f, 0.06f, 0.10f), Vector2.zero, Vector2.one, false);
                _tileP2BadgeTxt[i].raycastTarget = false;
                _tileP2BadgeBg[i].gameObject.SetActive(false);
            }

            // Pulsing MvC3 Cursor Highlight Border
            _cursorHighlightFrame = ArcadeUiKit.MakeBox(gridBox.transform, "ActiveCursorOverlay", Vector2.zero, Vector2.zero, Color.white, BuildFrameBorderSprite(64, 6));
            _cursorHighlightFrame.type = Image.Type.Sliced;
            _cursorHighlightFrame.raycastTarget = false;

            // Live Feedback, Unique Move/Combo & Assist Bar
            _statusFeedbackText = ArcadeUiKit.MakeText(canvas.transform, "StatusFeedback", "", 14, TextAnchor.MiddleCenter, ArcadeUiKit.ColGold, new Vector2(0.305f, 0.404f), new Vector2(0.695f, 0.434f));
            _statusFeedbackText.raycastTarget = false;

            _signatureMoveText = ArcadeUiKit.MakeText(canvas.transform, "SignatureInfo", "", 12, TextAnchor.MiddleCenter, new Color(0.95f, 0.88f, 1.0f), new Vector2(0.305f, 0.378f), new Vector2(0.695f, 0.406f));
            _signatureMoveText.raycastTarget = false;

            _assistDetailText = ArcadeUiKit.MakeText(canvas.transform, "AssistInfo", "", 12, TextAnchor.MiddleCenter, ArcadeUiKit.ColMint, new Vector2(0.305f, 0.354f), new Vector2(0.695f, 0.380f));
            _assistDetailText.raycastTarget = false;

            // Control Strip: Edit Team 1/2 | Assist A/B/G | Color 1-4 (Mirror Anti-Clash) | Random Unique Squad
            var editBtn = ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnEditTeam", "TEAM 1 (TAB)", 13, new Color(0.18f, 0.28f, 0.46f), new Vector2(0.306f, 0.302f), new Vector2(0.400f, 0.352f), ToggleEditingTeam, CardDarkSprite);
            _editTeamBtnText = editBtn.GetComponentInChildren<Text>();

            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnCycleAssist", "ASSIST (E)", 13, new Color(0.14f, 0.44f, 0.34f), new Vector2(0.404f, 0.302f), new Vector2(0.498f, 0.352f), CycleAssistForActiveSlot, CardDarkSprite);

            var colBtn = ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnCycleColor", "COLOR: C1 (C)", 13, new Color(0.50f, 0.24f, 0.38f), new Vector2(0.502f, 0.302f), new Vector2(0.606f, 0.352f), CycleColorForActiveSlot, CardDarkSprite);
            _colorBtnText = colBtn.GetComponentInChildren<Text>();
            _colorSwatchImg = ArcadeUiKit.MakeBox(colBtn.transform, "ColorSwatch", new Vector2(0.04f, 0.20f), new Vector2(0.14f, 0.80f), ArcadeUiKit.ColGold);
            _colorSwatchImg.raycastTarget = false;

            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnRandom", "RANDOM (R)", 13, new Color(0.36f, 0.22f, 0.54f), new Vector2(0.610f, 0.302f), new Vector2(0.694f, 0.352f), FillRandomUniqueSquad, CardDarkSprite);

            // 5-STAGE VISUAL SELECTOR STRIP (OEA | WASHINGTON | KREMLIN | BUCKINGHAM | ONU)!
            var stgPanel = ArcadeUiKit.MakeBox(canvas.transform, "StageSelectBar", new Vector2(0.305f, 0.165f), new Vector2(0.695f, 0.298f), new Color(0.04f, 0.06f, 0.14f, 0.92f));
            stgPanel.raycastTarget = false;
            var stgLbl = ArcadeUiKit.MakeText(stgPanel.transform, "StgTitle", "BATTLE STAGE (5 PARALLAX ARENAS)", 12, TextAnchor.MiddleCenter, ArcadeUiKit.ColCyan, new Vector2(0.02f, 0.80f), new Vector2(0.98f, 0.99f));
            stgLbl.raycastTarget = false;

            float sw = 0.184f, sp = 0.012f;
            for (int i = 0; i < 5; i++)
            {
                int stgIdx = i;
                float sx0 = 0.016f + i * (sw + sp);
                var border = ArcadeUiKit.MakeBox(stgPanel.transform, $"StageCard_{i}", new Vector2(sx0, 0.06f), new Vector2(sx0 + sw, 0.78f), new Color(0.22f, 0.28f, 0.42f));
                border.raycastTarget = true;
                _stageCardBorders[i] = border;

                var btn = border.gameObject.AddComponent<Button>();
                btn.targetGraphic = border;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() =>
                {
                    GameSession25D.Instance.SelectedStage = (StageKind25D)stgIdx;
                    _statusFeedbackText.text = $"STAGE SELECTED: {StageShortNames[stgIdx]}";
                    RefreshAll();
                });

                var stgSet = ArtCatalog != null ? ArtCatalog.GetStage((StageKind25D)stgIdx) : null;
                var thumb = ArcadeUiKit.MakeBox(border.transform, "Thumb", new Vector2(0.04f, 0.28f), new Vector2(0.96f, 0.94f), Color.white, stgSet != null ? stgSet.PreviewThumb : null);
                thumb.raycastTarget = false;
                var sbg = ArcadeUiKit.MakeBox(border.transform, "SBg", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.29f), new Color(0.03f, 0.04f, 0.09f, 0.92f));
                sbg.raycastTarget = false;
                var stxt = ArcadeUiKit.MakeText(border.transform, "SLbl", StageShortNames[i], 9, TextAnchor.MiddleCenter, Color.white, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.29f));
                stxt.raycastTarget = false;
            }

            // Launch Fight Button (lights up Gold/Crimson once all 3 unique fighters are locked!)
            _fightBtn = ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnLockFight", "PICK 3 UNIQUE FIGHTERS TO FIGHT", 22, new Color(0.26f, 0.28f, 0.36f), new Vector2(0.308f, 0.060f), new Vector2(0.692f, 0.155f), LaunchBattle, CardGoldSprite);
            _fightBtnImg = _fightBtn.GetComponent<Image>();
            _fightBtnText = _fightBtn.GetComponentInChildren<Text>();

            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnBackMenu", "< MAIN MENU", 16, new Color(0.20f, 0.24f, 0.34f), new Vector2(0.015f, 0.014f), new Vector2(0.145f, 0.065f), () =>
            {
                GameSession25D.Instance.LoadScene(GameSession25D.SceneMainMenu);
            }, null, false);
        }

        private void BuildHeroShowcase(Transform parent, int teamIdx, float xMin, float xMax, Color accent, out Image portImg, out Image sprImg)
        {
            var frame = ArcadeUiKit.MakeBox(parent, $"HeroFrame_{teamIdx}", new Vector2(xMin, 0.47f), new Vector2(xMax, 0.895f), Color.white, PanelEsportsSprite);
            frame.raycastTarget = false;
            portImg = ArcadeUiKit.MakeBox(frame.transform, "HDPortrait", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), new Color(1f, 1f, 1f, 0.50f));
            portImg.preserveAspect = true;
            portImg.raycastTarget = false;

            sprImg = ArcadeUiKit.MakeBox(frame.transform, "AnimatedSprite", new Vector2(0.10f, 0.03f), new Vector2(0.90f, 0.93f), Color.white);
            sprImg.preserveAspect = true;
            sprImg.raycastTarget = false;
            if (teamIdx == 1) sprImg.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            // Live Shader Material so the player sees alternate color palettes (C1..C4) in real time!
            Shader palShader = Shader.Find("ClashOfPowers/ArcadeSprite25D");
            if (palShader != null)
            {
                var mat = new Material(palShader);
                sprImg.material = mat;
                if (teamIdx == 0) _p1PreviewMat = mat;
                else _p2PreviewMat = mat;
            }

            var tag = ArcadeUiKit.MakeText(frame.transform, "Tag", teamIdx == 0 ? "1P" : "2P", 30, teamIdx == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperRight, accent,
                new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.96f));
            tag.raycastTarget = false;
        }

        private void BuildTeamPanel(Transform parent, int teamIdx, float xMin, float xMax, Color accent,
            out Text nameTxt, out Text archTxt, Image[] statBars, Button[] slotBtns, Image[] slotPorts, Text[] slotTexts)
        {
            var card = ArcadeUiKit.MakeBox(parent, $"TeamPanel_{teamIdx}", new Vector2(xMin, 0.072f), new Vector2(xMax, 0.460f), Color.white, PanelEsportsSprite);
            card.raycastTarget = false;
            nameTxt = ArcadeUiKit.MakeText(card.transform, "FighterName", "FIGHTER", 23, TextAnchor.MiddleCenter, accent, new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.96f));
            nameTxt.raycastTarget = false;
            archTxt = ArcadeUiKit.MakeText(card.transform, "Archetype", "ARCHETYPE", 13, TextAnchor.MiddleCenter, Color.white, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.83f));
            archTxt.raycastTarget = false;

            string[] statLabels = { "PWR", "SPD", "RNG", "DEF", "CHS" };
            for (int i = 0; i < 5; i++)
            {
                float yTop = 0.69f - i * 0.072f;
                var sl = ArcadeUiKit.MakeText(card.transform, $"SL_{i}", statLabels[i], 13, TextAnchor.MiddleLeft, new Color(0.8f, 0.9f, 1f), new Vector2(0.05f, yTop - 0.058f), new Vector2(0.22f, yTop), false);
                sl.raycastTarget = false;
                var sbg = ArcadeUiKit.MakeBox(card.transform, $"SBG_{i}", new Vector2(0.23f, yTop - 0.046f), new Vector2(0.94f, yTop - 0.012f), new Color(0.10f, 0.14f, 0.22f, 0.95f));
                sbg.raycastTarget = false;
                statBars[i] = ArcadeUiKit.MakeBar(card.transform, $"SFill_{i}", new Vector2(0.232f, yTop - 0.044f), new Vector2(0.938f, yTop - 0.014f), accent, Image.OriginHorizontal.Left);
                statBars[i].raycastTarget = false;
            }

            // MvC3 3-Slot Visual Team Tray with Mini Portrait + Role + Assist (click to clear/re-pick slot!)
            string[] roles = { "1:POINT", "2:MID", "3:ANCHOR" };
            for (int s = 0; s < 3; s++)
            {
                int capturedSlot = s;
                float sx0 = 0.035f + s * 0.315f;
                var btn = ArcadeUiKit.MakeArcadeButton(card.transform, $"T{teamIdx}_Slot{s}", "", 11, new Color(0.10f, 0.16f, 0.26f),
                    new Vector2(sx0, 0.035f), new Vector2(sx0 + 0.300f, 0.315f), () => OnClickSquadSlot(teamIdx, capturedSlot), null, false);
                slotBtns[s] = btn;

                var mp = ArcadeUiKit.MakeBox(btn.transform, "MiniPort", new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.95f), new Color(1f, 1f, 1f, 0.15f));
                mp.preserveAspect = true;
                mp.raycastTarget = false;
                slotPorts[s] = mp;

                var st = ArcadeUiKit.MakeText(btn.transform, "SlotLbl", $"{roles[s]}\n[ EMPTY ]", 10, TextAnchor.MiddleCenter, Color.white, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.43f));
                st.raycastTarget = false;
                slotTexts[s] = st;
            }
        }

        private void OnClickSquadSlot(int teamIdx, int slotIdx)
        {
            _editingTeam = teamIdx;
            _editingSlot = slotIdx;
            int[] arr = GetPickedTeamIds(teamIdx);
            if (arr[slotIdx] >= 0)
            {
                // MvC3 style: clicking a locked slot unlocks it so you can re-pick a different fighter cleanly!
                int oldId = arr[slotIdx];
                arr[slotIdx] = -1;
                _cursorCharId = oldId;
                if (teamIdx == 0) _p1DisplayCharId = oldId;
                else _p2DisplayCharId = oldId;
                _statusFeedbackText.text = $"CLEARED T{teamIdx + 1} SLOT {slotIdx + 1} — CHOOSE A NEW UNIQUE FIGHTER!";
            }
            else
            {
                _statusFeedbackText.text = $"PICKING TEAM {teamIdx + 1} / SLOT {slotIdx + 1}";
            }
            RefreshAll();
        }

        private void OnHoverFighterTile(int charId)
        {
            _cursorCharId = Mathf.Clamp(charId, 0, ArticulatedFighterBuilder.Presets.Length - 1);
            if (_editingTeam == 0) _p1DisplayCharId = _cursorCharId;
            else _p2DisplayCharId = _cursorCharId;
            FighterAudioManager.Instance?.PlayUiMove();
            RefreshAll();
        }

        /// <summary>
        /// MvC3 Strict Zero-Duplicate Fighter Lock:
        /// Rejects selecting any fighter already present in another slot of the SAME 3v3 team!
        /// </summary>
        public bool SelectFighterForActiveSlot(int charId)
        {
            charId = Mathf.Clamp(charId, 0, ArticulatedFighterBuilder.Presets.Length - 1);
            var s = GameSession25D.Instance;
            int[] arr = GetPickedTeamIds(_editingTeam);

            // STRICT MvC3 ZERO-DUPLICATE RULE: cannot repeat the same character in the 3 slots!
            for (int i = 0; i < 3; i++)
            {
                if (arr[i] == charId)
                {
                    _rejectFlashTimer = 0.45f;
                    var dupName = ArticulatedFighterBuilder.GetPreset(charId).DisplayName;
                    _statusFeedbackText.text = $"ALREADY IN SQUAD ({dupName}) — CANNOT REPEAT FIGHTER IN 3 SLOTS!";
                    _statusFeedbackText.color = ArcadeUiKit.ColCrimson;
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                    return false;
                }
            }

            // Lock fighter into active slot!
            arr[_editingSlot] = charId;
            int[] sessionArr = _editingTeam == 0 ? s.Team1Ids : s.Team2Ids;
            sessionArr[_editingSlot] = charId;

            // Automatic Mirror-Match Anti-Clash: if BOTH teams share this fighter & same color, shift Team 2!
            bool mirrorShifted = FighterPaletteCatalog.ResolveMirrorPalettes(_team1Picked, s.Team1Palettes, _team2Picked, s.Team2Palettes);

            _cursorCharId = charId;
            if (_editingTeam == 0) _p1DisplayCharId = charId;
            else _p2DisplayCharId = charId;

            string[] roleNames = { "POINT", "MID", "ANCHOR" };
            var picked = ArticulatedFighterBuilder.GetPreset(charId);
            int pickedSlot = _editingSlot;
            int pickedTeam = _editingTeam;
            string mirrorNote = mirrorShifted ? "  [MIRROR AUTO-COLOR APPLIED!]" : "";

            // Advance cleanly to the next EMPTY slot on this team
            int nextEmpty = FindNextEmptySlot(arr);
            _statusFeedbackText.color = ArcadeUiKit.ColGold;
            if (nextEmpty >= 0)
            {
                _editingSlot = nextEmpty;
                _statusFeedbackText.text = $"LOCKED T{pickedTeam + 1} {roleNames[pickedSlot]}: {picked.DisplayName}{mirrorNote} -> PICK {roleNames[nextEmpty]}!";
            }
            else if (_editingTeam == 0 && FindNextEmptySlot(_team2Picked) >= 0)
            {
                // 2P Local mode: auto-advance to 2P's first empty slot!
                _editingTeam = 1;
                _editingSlot = FindNextEmptySlot(_team2Picked);
                _statusFeedbackText.text = $"1P TEAM LOCKED!!{mirrorNote} NOW 2P SELECT 3 UNIQUE FIGHTERS!";
            }
            else
            {
                _statusFeedbackText.text = $"3v3 SQUAD COMPLETE ({picked.DisplayName})!{mirrorNote} PICK STAGE & FIGHT!!";
            }

            FighterAudioManager.Instance?.PlayUiConfirm();
            _lastConfirmedTeam = pickedTeam;
            _confirmFlashTimer = 0.35f;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            RefreshAll();
            return true;
        }

        private static int FindNextEmptySlot(int[] arr)
        {
            for (int i = 0; i < 3; i++)
                if (arr[i] < 0) return i;
            return -1;
        }

        public bool IsTeamComplete(int teamIdx) => FindNextEmptySlot(GetPickedTeamIds(teamIdx)) < 0;

        public void FillRandomUniqueSquad()
        {
            int total = ArticulatedFighterBuilder.Presets.Length;
            int[] arr = GetPickedTeamIds(_editingTeam);
            var rng = new System.Random();
            for (int slot = 0; slot < 3; slot++)
            {
                if (arr[slot] >= 0) continue;
                int tries = 0;
                int pick;
                do
                {
                    pick = rng.Next(0, total);
                    tries++;
                } while ((arr[0] == pick || arr[1] == pick || arr[2] == pick) && tries < 60);
                arr[slot] = pick;
            }
            SyncPickedToSession();
            int lastId = arr[2] >= 0 ? arr[2] : arr[0];
            if (_editingTeam == 0) _p1DisplayCharId = lastId;
            else _p2DisplayCharId = lastId;
            _cursorCharId = lastId;
            _statusFeedbackText.color = ArcadeUiKit.ColMint;
            _statusFeedbackText.text = $"TEAM {_editingTeam + 1} RANDOMIZED (3 UNIQUE FIGHTERS)!  READY TO FIGHT!";
            RefreshAll();
        }

        private void ToggleEditingTeam()
        {
            _editingTeam = 1 - _editingTeam;
            int[] arr = GetPickedTeamIds(_editingTeam);
            int empty = FindNextEmptySlot(arr);
            _editingSlot = empty >= 0 ? empty : 0;
            if (arr[_editingSlot] >= 0)
            {
                _cursorCharId = arr[_editingSlot];
                if (_editingTeam == 0) _p1DisplayCharId = _cursorCharId;
                else _p2DisplayCharId = _cursorCharId;
            }
            _statusFeedbackText.color = ArcadeUiKit.ColGold;
            _statusFeedbackText.text = $"EDITING TEAM {_editingTeam + 1} / SLOT {_editingSlot + 1}";
            RefreshAll();
        }

        private void CycleAssistForActiveSlot()
        {
            var s = GameSession25D.Instance;
            var arr = _editingTeam == 0 ? s.Team1Assists : s.Team2Assists;
            arr[_editingSlot] = (AssistSlotType)(((int)arr[_editingSlot] + 1) % 3);
            FighterAudioManager.Instance?.PlayUiMove();
            RefreshAll();
        }

        public void CycleColorForActiveSlot()
        {
            var s = GameSession25D.Instance;
            byte[] pals = _editingTeam == 0 ? s.Team1Palettes : s.Team2Palettes;
            pals[_editingSlot] = (byte)((pals[_editingSlot] + 1) % FighterPaletteCatalog.PaletteCount);
            bool mirrorFixed = FighterPaletteCatalog.ResolveMirrorPalettes(_team1Picked, s.Team1Palettes, _team2Picked, s.Team2Palettes);
            var variant = FighterPaletteCatalog.GetVariant(_editingTeam == 0 ? _p1DisplayCharId : _p2DisplayCharId, pals[_editingSlot]);
            _statusFeedbackText.color = ArcadeUiKit.ColGold;
            _statusFeedbackText.text = $"T{_editingTeam + 1} SLOT {_editingSlot + 1} COLOR: {variant.Name} ({variant.ShortTag})" + (mirrorFixed ? "  [MIRROR AUTO-ADJUSTED]" : "");
            FighterAudioManager.Instance?.PlayUiMove();
            RefreshAll();
        }

        private void SyncPickedToSession()
        {
            var s = GameSession25D.Instance;
            int total = ArticulatedFighterBuilder.Presets.Length;
            for (int i = 0; i < 3; i++)
            {
                if (_team1Picked[i] >= 0) s.Team1Ids[i] = _team1Picked[i];
                if (_team2Picked[i] >= 0) s.Team2Ids[i] = _team2Picked[i];
            }
            SanitizeUniqueTeam(s.Team1Ids, total);
            SanitizeUniqueTeam(s.Team2Ids, total);
            FighterPaletteCatalog.ResolveMirrorPalettes(s.Team1Ids, s.Team1Palettes, s.Team2Ids, s.Team2Palettes);
        }

        private void LaunchBattle()
        {
            if (!IsTeamComplete(0))
            {
                _rejectFlashTimer = 0.45f;
                int pickedCount = (_team1Picked[0] >= 0 ? 1 : 0) + (_team1Picked[1] >= 0 ? 1 : 0) + (_team1Picked[2] >= 0 ? 1 : 0);
                _statusFeedbackText.color = ArcadeUiKit.ColCrimson;
                _statusFeedbackText.text = $"SELECT ALL 3 UNIQUE 1P FIGHTERS FIRST ({pickedCount}/3) OR PRESS RANDOM!";
                return;
            }
            if (!IsTeamComplete(1))
            {
                _editingTeam = 1;
                _editingSlot = FindNextEmptySlot(_team2Picked);
                _rejectFlashTimer = 0.45f;
                _statusFeedbackText.color = ArcadeUiKit.ColCrimson;
                _statusFeedbackText.text = "2P MUST SELECT ALL 3 UNIQUE FIGHTERS FIRST!";
                RefreshAll();
                return;
            }

            SyncPickedToSession();
            GameSession25D.Instance.LoadScene(GameSession25D.SceneBattleArena);
        }

        private void RefreshAll()
        {
            var s = GameSession25D.Instance;
            string[] roleNames = { "POINT", "MID", "ANCHOR" };
            bool ready = IsTeamComplete(0) && IsTeamComplete(1);
            _headerText.text = ready
                ? "ALL 3v3 SQUADS LOCKED!!  —  CHOOSE STAGE & FIGHT!!"
                : $"3v3 SQUAD SELECT  —  PICKING TEAM {_editingTeam + 1} / SLOT {_editingSlot + 1} ({roleNames[_editingSlot]})";

            var p1 = ArticulatedFighterBuilder.GetPreset(_p1DisplayCharId);
            var p2 = ArticulatedFighterBuilder.GetPreset(_p2DisplayCharId);

            _p1NameText.text = p1.DisplayName;
            _p1ArchText.text = p1.Archetype;
            SetStatBars(_p1StatBars, p1.Stats);

            _p2NameText.text = p2.DisplayName;
            _p2ArchText.text = p2.Archetype;
            SetStatBars(_p2StatBars, p2.Stats);

            if (ArtCatalog != null)
            {
                _p1PortraitImg.sprite = ArtCatalog.GetPortrait(_p1DisplayCharId);
                _p2PortraitImg.sprite = ArtCatalog.GetPortrait(_p2DisplayCharId);
            }

            // Update live shader palette previews on Left (1P) & Right (2P) animated sprites!
            byte p1PreviewPal = s.Team1Palettes[Mathf.Clamp(_editingTeam == 0 ? _editingSlot : 0, 0, 2)];
            byte p2PreviewPal = s.Team2Palettes[Mathf.Clamp(_editingTeam == 1 ? _editingSlot : 0, 0, 2)];
            // If P2 preview happens to show the same fighter & same color as P1 preview, show Rival EX live!
            if (_p1DisplayCharId == _p2DisplayCharId && p1PreviewPal == p2PreviewPal)
                p2PreviewPal = (byte)((p1PreviewPal + 1) % FighterPaletteCatalog.PaletteCount);
            FighterPaletteCatalog.ApplyToMaterial(_p1PreviewMat, _p1DisplayCharId, p1PreviewPal);
            FighterPaletteCatalog.ApplyToMaterial(_p2PreviewMat, _p2DisplayCharId, p2PreviewPal);

            // Update MvC3 Squad Cards (Mini Portrait + Role + Assist + Color, or [ EMPTY ])
            string[] roles = { "1:POINT", "2:MID", "3:ANCHOR" };
            for (int i = 0; i < 3; i++)
            {
                UpdateSlotCard(_p1SlotBtns[i], _p1SlotPorts[i], _p1SlotTexts[i], _team1Picked[i], s.Team1Assists[i], s.Team1Palettes[i], roles[i], _editingTeam == 0 && _editingSlot == i, new Color(0.88f, 0.58f, 0.10f));
                UpdateSlotCard(_p2SlotBtns[i], _p2SlotPorts[i], _p2SlotTexts[i], _team2Picked[i], s.Team2Assists[i], s.Team2Palettes[i], roles[i], _editingTeam == 1 && _editingSlot == i, new Color(0.10f, 0.60f, 0.84f));
            }

            // Update Roster Grid: MvC3 Dimmed Locked Overlay + 1P / 2P Slot Badges!
            int total = ArticulatedFighterBuilder.Presets.Length;
            int[] activeTeamArr = GetPickedTeamIds(_editingTeam);
            for (int i = 0; i < total; i++)
            {
                int slot1 = Array.IndexOf(_team1Picked, i);
                int slot2 = Array.IndexOf(_team2Picked, i);
                bool lockedByActiveTeam = Array.IndexOf(activeTeamArr, i) >= 0;

                _tileLockOverlay[i].gameObject.SetActive(lockedByActiveTeam);
                _tilePortraits[i].color = lockedByActiveTeam ? new Color(0.55f, 0.58f, 0.68f, 1f) : Color.white;

                _tileP1BadgeBg[i].gameObject.SetActive(slot1 >= 0);
                if (slot1 >= 0) _tileP1BadgeTxt[i].text = $"1P·{slot1 + 1}";

                _tileP2BadgeBg[i].gameObject.SetActive(slot2 >= 0);
                if (slot2 >= 0) _tileP2BadgeTxt[i].text = $"2P·{slot2 + 1}";
            }

            if (_cursorHighlightFrame != null && _cursorCharId >= 0 && _cursorCharId < _tileRects.Length)
            {
                var tr = _tileRects[_cursorCharId];
                _cursorHighlightFrame.rectTransform.anchorMin = tr.anchorMin - new Vector2(0.006f, 0.007f);
                _cursorHighlightFrame.rectTransform.anchorMax = tr.anchorMax + new Vector2(0.006f, 0.007f);
                _cursorHighlightFrame.rectTransform.offsetMin = Vector2.zero;
                _cursorHighlightFrame.rectTransform.offsetMax = Vector2.zero;
            }

            // Update 5 Stage Card Highlights
            int selStg = (int)s.SelectedStage;
            for (int i = 0; i < 5; i++)
                _stageCardBorders[i].color = (i == selStg) ? ArcadeUiKit.ColGold : new Color(0.20f, 0.25f, 0.38f);

            if (_editTeamBtnText != null)
                _editTeamBtnText.text = $"TEAM {_editingTeam + 1} (TAB)";

            var activePreset = _editingTeam == 0 ? p1 : p2;
            int activeCharId = _editingTeam == 0 ? _p1DisplayCharId : _p2DisplayCharId;
            ref readonly var activeSimSpec = ref FighterRosterCatalog.Get(activeCharId);
            int activeAssistIdx = (int)(_editingTeam == 0 ? s.Team1Assists[_editingSlot] : s.Team2Assists[_editingSlot]);
            byte activePal = (_editingTeam == 0 ? s.Team1Palettes[_editingSlot] : s.Team2Palettes[_editingSlot]);
            var palVar = FighterPaletteCatalog.GetVariant(activeCharId, activePal);

            if (_signatureMoveText != null)
                _signatureMoveText.text = $"UNIQUE (22+Atk/Down+S): {activeSimSpec.SignatureMoveName}  |  COMBO: {activeSimSpec.CustomComboName}";
            _assistDetailText.text = $"ASSIST: {activePreset.Assists[Mathf.Clamp(activeAssistIdx, 0, 2)]}  |  COLOR: {palVar.Name}";
            if (_colorBtnText != null) _colorBtnText.text = $"  {palVar.ShortTag}: {palVar.Name.Split(' ')[0]}";
            if (_colorSwatchImg != null) _colorSwatchImg.color = palVar.SwatchColor;

            // Highlight FIGHT button once both teams are complete!
            if (_fightBtnImg != null && _fightBtnText != null)
            {
                _fightBtnImg.color = ready ? Color.white : new Color(0.45f, 0.48f, 0.56f, 0.85f);
                _fightBtnText.text = ready
                    ? $"LOCK 3v3 SQUADS & FIGHT!!  ({StageShortNames[Mathf.Clamp(selStg, 0, 4)]})"
                    : $"PICK 3 UNIQUE FIGHTERS  ({CountPicked(_team1Picked)}/3 LOCKED)";
            }
        }

        private void UpdateSlotCard(Button btn, Image miniPort, Text lbl, int charId, AssistSlotType assist, byte palIdx, string role, bool active, Color activeCol)
        {
            btn.GetComponent<Image>().color = active ? activeCol : new Color(0.10f, 0.15f, 0.25f);
            string palTag = FighterPaletteCatalog.GetVariant(Mathf.Max(0, charId), palIdx).ShortTag;
            if (charId >= 0)
            {
                var pr = ArticulatedFighterBuilder.GetPreset(charId);
                miniPort.sprite = ArtCatalog != null ? ArtCatalog.GetPortrait(charId) : null;
                miniPort.color = Color.white;
                lbl.text = $"{role}\n{pr.DisplayName.Replace("THE ", "")} [{assist.ToString()[0]}·{palTag}]";
            }
            else
            {
                miniPort.sprite = null;
                miniPort.color = new Color(1f, 1f, 1f, 0.08f);
                lbl.text = $"{role} [{palTag}]\n[ PICK FIGHTER ]";
            }
        }

        private static int CountPicked(int[] arr) => (arr[0] >= 0 ? 1 : 0) + (arr[1] >= 0 ? 1 : 0) + (arr[2] >= 0 ? 1 : 0);

        private void Update()
        {
            HandleKeyboardAndGamepadNav();

            if (_confirmFlashTimer > 0f)
            {
                _confirmFlashTimer = Mathf.Max(0f, _confirmFlashTimer - Time.unscaledDeltaTime);
                float pop = _confirmFlashTimer > 0f ? (1f + Mathf.Sin((_confirmFlashTimer / 0.35f) * Mathf.PI) * 0.08f) : 1f;
                var targetImg = _lastConfirmedTeam == 0 ? _p1SpritePreview : _p2SpritePreview;
                if (targetImg != null)
                {
                    float sx = _lastConfirmedTeam == 1 ? -pop : pop;
                    targetImg.rectTransform.localScale = new Vector3(sx, pop, 1f);
                }
            }

            if (_rejectFlashTimer > 0f)
                _rejectFlashTimer = Mathf.Max(0f, _rejectFlashTimer - Time.unscaledDeltaTime);

            if (_cursorHighlightFrame != null)
            {
                Color baseCol = _rejectFlashTimer > 0f ? ArcadeUiKit.ColCrimson : (_editingTeam == 0 ? ArcadeUiKit.ColGold : ArcadeUiKit.ColCyan);
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 11f);
                _cursorHighlightFrame.color = new Color(baseCol.r, baseCol.g, baseCol.b, pulse);
            }

            if (ArtCatalog == null) return;
            _animClock += Time.deltaTime;
            var b1 = ArtCatalog.GetBankForFighter(_p1DisplayCharId);
            var b2 = ArtCatalog.GetBankForFighter(_p2DisplayCharId);
            if (_p1SpritePreview != null && b1 != null)
                _p1SpritePreview.sprite = PickFullBodyIdle(b1, _animClock);
            if (_p2SpritePreview != null && b2 != null)
                _p2SpritePreview.sprite = PickFullBodyIdle(b2, _animClock + 0.35f);
        }

        private void HandleKeyboardAndGamepadNav()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            int total = ArticulatedFighterBuilder.Presets.Length;
            int nextCursor = _cursorCharId;

            bool left = (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.left.wasPressedThisFrame);
            bool right = (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.right.wasPressedThisFrame);
            bool up = (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame);
            bool down = (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame);

            if (right) nextCursor = (_cursorCharId + 1) % total;
            else if (left) nextCursor = (_cursorCharId - 1 + total) % total;
            else if (down) nextCursor = (_cursorCharId + GridCols) % total;
            else if (up) nextCursor = (_cursorCharId - GridCols + total) % total;

            if (nextCursor != _cursorCharId) OnHoverFighterTile(nextCursor);

            bool confirm = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame || kb.uKey.wasPressedThisFrame))
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (confirm) SelectFighterForActiveSlot(_cursorCharId);

            if (kb != null && kb.tabKey.wasPressedThisFrame) ToggleEditingTeam();
            if (kb != null && kb.eKey.wasPressedThisFrame) CycleAssistForActiveSlot();
            if ((kb != null && kb.cKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame)) CycleColorForActiveSlot();
            if (kb != null && kb.rKey.wasPressedThisFrame) FillRandomUniqueSquad();
            if ((kb != null && kb.backspaceKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                // Undo last locked fighter on active team (classic MvC3 Cancel/Back!)
                int[] arr = GetPickedTeamIds(_editingTeam);
                for (int i = 2; i >= 0; i--)
                {
                    if (arr[i] >= 0) { OnClickSquadSlot(_editingTeam, i); break; }
                }
            }
            if ((kb != null && kb.fKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame))
                LaunchBattle();
        }

        private static Sprite PickFullBodyIdle(FighterSpriteBank b, float clock)
        {
            if (b.IdleCycle != null && b.IdleCycle.Length >= 8)
                return b.IdleCycle[Mathf.FloorToInt(clock * 10f) % b.IdleCycle.Length] ?? b.Idle;
            int step = Mathf.FloorToInt(clock * 7.5f) % 4;
            return step == 1 ? b.IdleB1 : (step == 3 ? b.IdleB2 : b.Idle);
        }

        private static void SetStatBars(Image[] bars, ArchetypeStats st)
        {
            bars[0].fillAmount = st.Power / 10f;
            bars[1].fillAmount = st.Speed / 10f;
            bars[2].fillAmount = st.Range / 10f;
            bars[3].fillAmount = st.Defense / 10f;
            bars[4].fillAmount = st.Chaos / 10f;
        }

        private static Sprite BuildFrameBorderSprite(int sz, int thickness)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    bool edge = x < thickness || x >= sz - thickness || y < thickness || y >= sz - thickness;
                    tex.SetPixel(x, y, edge ? Color.white : Color.clear);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz, 0, SpriteMeshType.FullRect, new Vector4(thickness, thickness, thickness, thickness));
        }
    }
}
