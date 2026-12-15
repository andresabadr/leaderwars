using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Fighter.Core;
using Fighter.Characters;
using Fighter.Animation;
using Fighter.Presentation;

namespace Fighter.UI
{
    /// <summary>
    /// Scene 02_MainMenu (Upgraded HD-2D ArtSource Edition):
    /// Epic Key Art backdrop + Live Stepped-Animation HD-2D Illustrated Fighters (The Mogul vs The Bear)
    /// + Skewed Spring-Physics Arcade Cards + Integrated Options & Labeled Fightstick Popup!
    /// </summary>
    public class MainMenu25DController : MonoBehaviour
    {
        public HD2DAssetCatalogSO ArtCatalog;
        public Sprite CardDarkSprite;
        public Sprite CardGoldSprite;
        public Sprite PanelEsportsSprite;
        public Sprite FightstickMapSprite;

        private GameObject _optionsPopup;
        private Text _masterTxt;
        private Text _bgmTxt;
        private Text _postFxTxt;
        private Image _heroLeftImg;
        private Image _heroRightImg;
        private float _animClock;

        private void Start()
        {
            BuildUI();
            var s = GameSession25D.Instance;
            FighterAudioManager.Instance?.ApplyVolumeSettings(s.MasterVolume, s.BgmVolume, s.SfxVolume);
            FighterAudioManager.Instance?.PlayMusic(MusicTrackKind.MainMenu);
        }

        private void BuildUI()
        {
            var canvas = ArcadeUiKit.CreateArcadeCanvas(transform, "MainMenuCanvas");
            ArcadeUiKit.MakeBox(canvas.transform, "DarkBase", Vector2.zero, Vector2.one, new Color(0.035f, 0.05f, 0.10f, 1f));

            if (ArtCatalog != null && ArtCatalog.TitleKeyArtHD != null)
            {
                var bg = ArcadeUiKit.MakeBox(canvas.transform, "KeyArtBg", Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0.24f), ArtCatalog.TitleKeyArtHD);
                var arf = bg.gameObject.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = 16f / 9f;
            }

            // Header
            ArcadeUiKit.MakeBox(canvas.transform, "TopStrip", new Vector2(0f, 0.89f), new Vector2(1f, 1f), new Color(0.03f, 0.04f, 0.09f, 0.90f));
            ArcadeUiKit.MakeBox(canvas.transform, "TopGoldLine", new Vector2(0f, 0.886f), new Vector2(1f, 0.891f), ArcadeUiKit.ColGold);
            ArcadeUiKit.MakeText(canvas.transform, "TitleBrand", "CLASH OF POWERS  //  HD-2D 3v3", 40, TextAnchor.MiddleLeft, ArcadeUiKit.ColGold, new Vector2(0.03f, 0.90f), new Vector2(0.55f, 0.99f));
            ArcadeUiKit.MakeText(canvas.transform, "RegionBadge", "60Hz DETERMINISTIC  •  SMEAR FRAMES  •  6 ARCHETYPES", 19, TextAnchor.MiddleRight, ArcadeUiKit.ColCyan, new Vector2(0.52f, 0.90f), new Vector2(0.97f, 0.99f));

            // Left Skewed Spring-Physics Menu Cards
            var b0 = ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnVersusCpu", "VERSUS 3v3  (VS CPU)", 28, ArcadeUiKit.ColCrimson, new Vector2(0.04f, 0.72f), new Vector2(0.43f, 0.83f), () => LaunchSelect(ArcadeMode25D.Versus3v3Cpu), CardGoldSprite);
            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnVersus2P", "VERSUS 3v3  (2P LOCAL)", 26, new Color(0.14f, 0.24f, 0.42f), new Vector2(0.04f, 0.59f), new Vector2(0.43f, 0.70f), () => LaunchSelect(ArcadeMode25D.Versus3v3Local2P), CardDarkSprite);
            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnArcadeTower", "ARCADE TOWER  (LADDER)", 26, new Color(0.14f, 0.24f, 0.42f), new Vector2(0.04f, 0.46f), new Vector2(0.43f, 0.57f), () => LaunchSelect(ArcadeMode25D.ArcadeTower), CardDarkSprite);
            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnTrainingLab", "TRAINING LAB  (HITBOXES)", 26, new Color(0.14f, 0.24f, 0.42f), new Vector2(0.04f, 0.33f), new Vector2(0.43f, 0.44f), () => LaunchSelect(ArcadeMode25D.TrainingLab), CardDarkSprite);
            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnOptions", "OPTIONS & CONTROLS", 26, new Color(0.14f, 0.24f, 0.42f), new Vector2(0.04f, 0.20f), new Vector2(0.43f, 0.31f), () => _optionsPopup.SetActive(true), CardDarkSprite);

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b0.gameObject);

            // Right Live Animated HD-2D Illustrated Fighters (Comic Ink Outlines + Stepped Breathing!)
            if (ArtCatalog != null)
            {
                _heroLeftImg = ArcadeUiKit.MakeBox(canvas.transform, "HeroMogul", new Vector2(0.45f, 0.12f), new Vector2(0.75f, 0.84f), Color.white, ArtCatalog.MogulBank.Idle);
                _heroLeftImg.preserveAspect = true;

                _heroRightImg = ArcadeUiKit.MakeBox(canvas.transform, "HeroBear", new Vector2(0.69f, 0.12f), new Vector2(0.98f, 0.84f), Color.white, ArtCatalog.BearBank.Idle);
                _heroRightImg.preserveAspect = true;
                _heroRightImg.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // Facing The Mogul!
            }

            ArcadeUiKit.MakeText(canvas.transform, "LblMogul", "THE MOGUL", 36, TextAnchor.MiddleCenter, ArcadeUiKit.ColGold, new Vector2(0.47f, 0.12f), new Vector2(0.69f, 0.21f));
            ArcadeUiKit.MakeText(canvas.transform, "LblBear", "THE BEAR TACTICIAN", 32, TextAnchor.MiddleCenter, ArcadeUiKit.ColCyan, new Vector2(0.72f, 0.12f), new Vector2(0.97f, 0.21f));

            // Footer
            ArcadeUiKit.MakeBox(canvas.transform, "FootStrip", new Vector2(0f, 0f), new Vector2(1f, 0.075f), new Color(0.02f, 0.03f, 0.06f, 0.94f));
            ArcadeUiKit.MakeText(canvas.transform, "FootL", "WASD / D-PAD: NAVIGATE   •   CLICK / ENTER: SELECT   •   DHC & TEAM SUPERS ENABLED", 19, TextAnchor.MiddleLeft, Color.white, new Vector2(0.03f, 0f), new Vector2(0.78f, 0.075f));
            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnSplashBack", "TITLE SCREEN", 17, new Color(0.22f, 0.25f, 0.35f), new Vector2(0.84f, 0.01f), new Vector2(0.97f, 0.065f), () => GameSession25D.Instance.LoadScene(GameSession25D.SceneSplash), null, false);

            BuildOptionsPopup(canvas.transform);
        }

        private void BuildOptionsPopup(Transform root)
        {
            _optionsPopup = ArcadeUiKit.MakeBox(root, "OptionsPopup", Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.08f, 0.92f)).gameObject;
            var box = ArcadeUiKit.MakeBox(_optionsPopup.transform, "OptBox", new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.90f), Color.white, PanelEsportsSprite);
            ArcadeUiKit.MakeText(box.transform, "OptTitle", "OPTIONS & LABELED FIGHTSTICK MAP", 38, TextAnchor.MiddleCenter, ArcadeUiKit.ColGold, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f));

            var s = GameSession25D.Instance;
            _masterTxt = ArcadeUiKit.MakeText(box.transform, "MasterLbl", $"MASTER VOLUME: {Mathf.RoundToInt(s.MasterVolume * 100)}%", 22, TextAnchor.MiddleLeft, Color.white, new Vector2(0.05f, 0.72f), new Vector2(0.35f, 0.80f));
            ArcadeUiKit.MakeArcadeButton(box.transform, "MMinus", "-", 22, new Color(0.2f, 0.3f, 0.45f), new Vector2(0.36f, 0.72f), new Vector2(0.42f, 0.80f), () => { s.MasterVolume = Mathf.Clamp01(s.MasterVolume - 0.1f); s.ApplyAudioPrefs(); RefreshOpt(); }, null, false);
            ArcadeUiKit.MakeArcadeButton(box.transform, "MPlus", "+", 22, new Color(0.2f, 0.3f, 0.45f), new Vector2(0.43f, 0.72f), new Vector2(0.49f, 0.80f), () => { s.MasterVolume = Mathf.Clamp01(s.MasterVolume + 0.1f); s.ApplyAudioPrefs(); RefreshOpt(); }, null, false);

            _bgmTxt = ArcadeUiKit.MakeText(box.transform, "BgmLbl", $"BGM MUSIC: {Mathf.RoundToInt(s.BgmVolume * 100)}%", 22, TextAnchor.MiddleLeft, Color.white, new Vector2(0.05f, 0.60f), new Vector2(0.35f, 0.68f));
            ArcadeUiKit.MakeArcadeButton(box.transform, "BMinus", "-", 22, new Color(0.2f, 0.3f, 0.45f), new Vector2(0.36f, 0.60f), new Vector2(0.42f, 0.68f), () => { s.BgmVolume = Mathf.Clamp01(s.BgmVolume - 0.1f); RefreshOpt(); }, null, false);
            ArcadeUiKit.MakeArcadeButton(box.transform, "BPlus", "+", 22, new Color(0.2f, 0.3f, 0.45f), new Vector2(0.43f, 0.60f), new Vector2(0.49f, 0.68f), () => { s.BgmVolume = Mathf.Clamp01(s.BgmVolume + 0.1f); RefreshOpt(); }, null, false);

            _postFxTxt = ArcadeUiKit.MakeText(box.transform, "PostLbl", $"URP BLOOM & POST-FX: {(s.EnablePostProcessing ? "ON" : "OFF")}", 21, TextAnchor.MiddleLeft, ArcadeUiKit.ColCyan, new Vector2(0.05f, 0.48f), new Vector2(0.37f, 0.56f));
            ArcadeUiKit.MakeArcadeButton(box.transform, "PostTog", "TOGGLE", 20, new Color(0.16f, 0.48f, 0.56f), new Vector2(0.38f, 0.48f), new Vector2(0.49f, 0.56f), () => { s.EnablePostProcessing = !s.EnablePostProcessing; RefreshOpt(); }, null, false);

            if (FightstickMapSprite != null)
            {
                var stick = ArcadeUiKit.MakeBox(box.transform, "StickDiagram", new Vector2(0.51f, 0.30f), new Vector2(0.96f, 0.84f), Color.white, FightstickMapSprite);
                stick.preserveAspect = true;
            }

            ArcadeUiKit.MakeText(box.transform, "KeyHelp",
                "P1: WASD Move/Jump (Forward/Back Flips) | LeftShift/H or Down+L+M = Dodge Roll | U/I/O/J = L/M/H/Launcher\n" +
                "K/L = Assist 1/2 (Hold = Hard Tag) | M+H = Lv.1 Hyper | A1/A2 during Hyper = DHC | A1+A2 (Lv.3) = Team Hyper",
                18, TextAnchor.MiddleCenter, new Color(0.86f, 0.95f, 1f), new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.30f));

            ArcadeUiKit.MakeArcadeButton(box.transform, "BtnCloseOpt", "APPLY & CLOSE", 24, ArcadeUiKit.ColCrimson, new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.14f), () => _optionsPopup.SetActive(false), CardGoldSprite);
            _optionsPopup.SetActive(false);
        }

        private void RefreshOpt()
        {
            var s = GameSession25D.Instance;
            FighterAudioManager.Instance?.ApplyVolumeSettings(s.MasterVolume, s.BgmVolume, s.SfxVolume);
            _masterTxt.text = $"MASTER VOLUME: {Mathf.RoundToInt(s.MasterVolume * 100)}%";
            _bgmTxt.text = $"BGM MUSIC: {Mathf.RoundToInt(s.BgmVolume * 100)}%";
            _postFxTxt.text = $"URP BLOOM & POST-FX: {(s.EnablePostProcessing ? "ON" : "OFF")}";
        }

        private void LaunchSelect(ArcadeMode25D mode)
        {
            var s = GameSession25D.Instance;
            s.Mode = mode;
            s.ShowHitboxVisualizer = mode == ArcadeMode25D.TrainingLab;
            s.LoadScene(GameSession25D.SceneCharSelect);
        }

        private void Update()
        {
            if (ArtCatalog == null) return;
            _animClock += Time.deltaTime;
            if (_heroLeftImg != null && ArtCatalog.MogulBank != null)
            {
                var cyc = ArtCatalog.MogulBank.IdleCycle;
                _heroLeftImg.sprite = (cyc != null && cyc.Length >= 8) ? (cyc[Mathf.FloorToInt(_animClock * 10f) % cyc.Length] ?? ArtCatalog.MogulBank.Idle) : ArtCatalog.MogulBank.Idle;
            }
            if (_heroRightImg != null && ArtCatalog.BearBank != null)
            {
                var cyc = ArtCatalog.BearBank.IdleCycle;
                _heroRightImg.sprite = (cyc != null && cyc.Length >= 8) ? (cyc[Mathf.FloorToInt((_animClock + 0.35f) * 10f) % cyc.Length] ?? ArtCatalog.BearBank.Idle) : ArtCatalog.BearBank.Idle;
            }
        }
    }
}
