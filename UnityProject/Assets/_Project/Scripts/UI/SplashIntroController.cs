using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Fighter.Core;
using Fighter.Characters;
using Fighter.Animation;
using Fighter.Presentation;

namespace Fighter.UI
{
    /// <summary>
    /// Scene 01_SplashIntro — Video-Style Real-Time 60fps Animated Arcade Intro (MvC3 / SFA3 Style):
    ///   Act 1 (0.0s - 1.5s): Rotating comic speed-lines, kinetic studio reveal & metallic light-sweep glint.
    ///   Act 2 (1.5s - 5.1s): High-energy 3-beat anime Fighter Montage (Mogul vs Bear -> Iron Hawk vs La Doctora ->
    ///                        El Comandante vs The Chainsaw) with diagonal comic slash panels, live animated
    ///                        full-body sprites, real HD portraits, kinetic captions & flash cuts.
    ///   Act 3 (5.1s - 6.8s): High-speed Center Clash Collision with expanding shockwave rings & spark burst ->
    ///                        Living Animated Title Screen (animated electric arcs, floating embers, subtle
    ///                        parallax motion & pulsing PRESS START banner; seamlessly loops in attract mode!).
    /// </summary>
    public class SplashIntroController : MonoBehaviour
    {
        public HD2DAssetCatalogSO ArtCatalog;
        public Sprite CardGoldSprite;

        private CanvasGroup _act1StudioGroup;
        private RectTransform _studioSweepBar;
        private RectTransform _speedBurstPivot;

        private CanvasGroup _act2MontageGroup;
        private RectTransform _leftSlashPanel;
        private RectTransform _rightSlashPanel;
        private Image _leftPortraitBg, _rightPortraitBg;
        private Image _leftSpriteImg, _rightSpriteImg;
        private Text _leftCaptionTxt, _rightCaptionTxt;
        private Text _montageBannerTxt;

        private CanvasGroup _act3ClashGroup;
        private RectTransform _clashLeftChar, _clashRightChar;
        private Image _clashLeftImg, _clashRightImg;
        private RectTransform _shockwaveRingA, _shockwaveRingB;
        private Image _shockwaveImgA, _shockwaveImgB;

        private CanvasGroup _titleGroup;
        private RectTransform _titleArtRect;
        private RectTransform _titleBoltA, _titleBoltB;
        private Image _titleBoltImgA, _titleBoltImgB;
        private RectTransform[] _embers;
        private CanvasGroup _pressStartGroup;

        private Image _flashOverlay;
        private float _t;
        private int _lastBeat = -1;
        private float _flashAlpha;
        private bool _transitioning;

        // 3 high-energy versus montage beats featuring classic, world-leader & royal roster!
        private readonly (int idL, int idR, string banner)[] _montageBeats =
        {
            (0, 1, "WORLD POWERS COLLIDE"),
            (6, 7, "ROYAL FAMILY SHOWDOWN"),
            (3, 5, "3v3 HYPER TAG CHAOS!!")
        };

        private void Start()
        {
            BuildCinematicUI();
            FighterAudioManager.Instance?.PlayMusic(MusicTrackKind.Intro);
        }

        private void BuildCinematicUI()
        {
            var canvas = ArcadeUiKit.CreateArcadeCanvas(transform, "SplashCinematicCanvas");
            ArcadeUiKit.MakeBox(canvas.transform, "DeepSpaceBg", Vector2.zero, Vector2.one, new Color(0.02f, 0.03f, 0.08f, 1f));

            // Background rotating radial speed-line starburst (alive throughout Acts 1 & 2!)
            var burstGo = new GameObject("SpeedBurstPivot");
            burstGo.transform.SetParent(canvas.transform, false);
            _speedBurstPivot = burstGo.AddComponent<RectTransform>();
            ArcadeUiKit.SetRect(_speedBurstPivot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _speedBurstPivot.sizeDelta = new Vector2(2400f, 2400f);
            for (int i = 0; i < 16; i++)
            {
                var ray = ArcadeUiKit.MakeBox(burstGo.transform, $"Ray_{i}", new Vector2(0.492f, 0.5f), new Vector2(0.508f, 1.0f),
                    (i % 2 == 0) ? new Color(1.0f, 0.80f, 0.18f, 0.10f) : new Color(0.20f, 0.85f, 1.0f, 0.10f));
                ray.rectTransform.pivot = new Vector2(0.5f, 0f);
                ray.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 22.5f);
            }

            // =====================================================================
            // ACT 1: Studio Emblem + Metallic Light-Sweep Glint
            // =====================================================================
            var act1Go = new GameObject("Act1_Studio");
            act1Go.transform.SetParent(canvas.transform, false);
            ArcadeUiKit.SetRect(act1Go.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);
            _act1StudioGroup = act1Go.AddComponent<CanvasGroup>();

            ArcadeUiKit.MakeBox(act1Go.transform, "StdStripe", new Vector2(0.08f, 0.37f), new Vector2(0.92f, 0.65f), new Color(0.04f, 0.06f, 0.14f, 0.90f));
            ArcadeUiKit.MakeBox(act1Go.transform, "StdTopBar", new Vector2(0.08f, 0.642f), new Vector2(0.92f, 0.655f), ArcadeUiKit.ColGold);
            ArcadeUiKit.MakeBox(act1Go.transform, "StdBotBar", new Vector2(0.08f, 0.365f), new Vector2(0.92f, 0.378f), ArcadeUiKit.ColCyan);
            ArcadeUiKit.MakeText(act1Go.transform, "StdTitle", "GLOBAL CLASH STUDIOS", 68, TextAnchor.MiddleCenter, ArcadeUiKit.ColGold, new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.64f));
            ArcadeUiKit.MakeText(act1Go.transform, "StdSub", "HD-2D ILLUSTRATED  •  13 WORLD ARCHETYPES  •  60Hz ROLLBACK ENGINE", 24, TextAnchor.MiddleCenter, ArcadeUiKit.ColCyan, new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.49f));

            var sweepImg = ArcadeUiKit.MakeBox(act1Go.transform, "LightSweep", new Vector2(0f, 0.35f), new Vector2(0.14f, 0.67f), new Color(1f, 0.98f, 0.85f, 0.35f));
            sweepImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            _studioSweepBar = sweepImg.rectTransform;

            // =====================================================================
            // ACT 2: Fast-Cut Anime Fighter Showcase Montage (Diagonal Comic Split)
            // =====================================================================
            var act2Go = new GameObject("Act2_Montage");
            act2Go.transform.SetParent(canvas.transform, false);
            ArcadeUiKit.SetRect(act2Go.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);
            _act2MontageGroup = act2Go.AddComponent<CanvasGroup>();
            _act2MontageGroup.alpha = 0f;

            // Left Fighter Panel (Gold/Crimson)
            var leftP = ArcadeUiKit.MakeBox(act2Go.transform, "LeftPanel", new Vector2(-0.04f, 0.14f), new Vector2(0.51f, 0.90f), new Color(0.14f, 0.08f, 0.04f, 0.96f));
            _leftSlashPanel = leftP.rectTransform;
            _leftPortraitBg = ArcadeUiKit.MakeBox(leftP.transform, "PortL", Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0.32f));
            _leftPortraitBg.preserveAspect = true;
            _leftSpriteImg = ArcadeUiKit.MakeBox(leftP.transform, "SprL", new Vector2(0.10f, 0.04f), new Vector2(0.92f, 0.94f), Color.white);
            _leftSpriteImg.preserveAspect = true;
            ArcadeUiKit.MakeBox(leftP.transform, "CapBgL", new Vector2(0f, 0.02f), new Vector2(0.98f, 0.17f), new Color(0.03f, 0.04f, 0.09f, 0.88f));
            _leftCaptionTxt = ArcadeUiKit.MakeText(leftP.transform, "CapL", "THE MOGUL", 38, TextAnchor.MiddleLeft, ArcadeUiKit.ColGold, new Vector2(0.08f, 0.02f), new Vector2(0.95f, 0.17f));

            // Right Fighter Panel (Cyan/Cobalt)
            var rightP = ArcadeUiKit.MakeBox(act2Go.transform, "RightPanel", new Vector2(0.49f, 0.14f), new Vector2(1.04f, 0.90f), new Color(0.04f, 0.10f, 0.18f, 0.96f));
            _rightSlashPanel = rightP.rectTransform;
            _rightPortraitBg = ArcadeUiKit.MakeBox(rightP.transform, "PortR", Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0.32f));
            _rightPortraitBg.preserveAspect = true;
            _rightSpriteImg = ArcadeUiKit.MakeBox(rightP.transform, "SprR", new Vector2(0.08f, 0.04f), new Vector2(0.90f, 0.94f), Color.white);
            _rightSpriteImg.preserveAspect = true;
            _rightSpriteImg.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            ArcadeUiKit.MakeBox(rightP.transform, "CapBgR", new Vector2(0.02f, 0.02f), new Vector2(1f, 0.17f), new Color(0.03f, 0.04f, 0.09f, 0.88f));
            _rightCaptionTxt = ArcadeUiKit.MakeText(rightP.transform, "CapR", "THE BEAR", 38, TextAnchor.MiddleRight, ArcadeUiKit.ColCyan, new Vector2(0.05f, 0.02f), new Vector2(0.92f, 0.17f));

            // Center Diagonal Lightning Divider + Kinetic Banner
            var divider = ArcadeUiKit.MakeBox(act2Go.transform, "CenterSlash", new Vector2(0.492f, 0.08f), new Vector2(0.508f, 0.95f), Color.white);
            divider.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -9f);
            ArcadeUiKit.MakeBox(act2Go.transform, "MontageTopBar", new Vector2(0.16f, 0.86f), new Vector2(0.84f, 0.96f), new Color(0.03f, 0.04f, 0.10f, 0.92f));
            _montageBannerTxt = ArcadeUiKit.MakeText(act2Go.transform, "MontageTopTxt", "WORLD POWERS COLLIDE", 36, TextAnchor.MiddleCenter, Color.white, new Vector2(0.16f, 0.86f), new Vector2(0.84f, 0.96f));

            // =====================================================================
            // ACT 3a: High-Speed Center Clash Impact Animation (5.1s - 5.95s)
            // =====================================================================
            var act3Go = new GameObject("Act3_ClashCollision");
            act3Go.transform.SetParent(canvas.transform, false);
            ArcadeUiKit.SetRect(act3Go.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);
            _act3ClashGroup = act3Go.AddComponent<CanvasGroup>();
            _act3ClashGroup.alpha = 0f;

            Sprite ringSpr = BuildRingSprite(128);
            _shockwaveImgA = ArcadeUiKit.MakeBox(act3Go.transform, "ShockA", new Vector2(0.38f, 0.28f), new Vector2(0.62f, 0.72f), ArcadeUiKit.ColGold, ringSpr);
            _shockwaveRingA = _shockwaveImgA.rectTransform;
            _shockwaveImgB = ArcadeUiKit.MakeBox(act3Go.transform, "ShockB", new Vector2(0.38f, 0.28f), new Vector2(0.62f, 0.72f), ArcadeUiKit.ColCyan, ringSpr);
            _shockwaveRingB = _shockwaveImgB.rectTransform;

            _clashLeftImg = ArcadeUiKit.MakeBox(act3Go.transform, "ClashL", new Vector2(0.05f, 0.12f), new Vector2(0.48f, 0.92f), Color.white);
            _clashLeftImg.preserveAspect = true;
            _clashLeftChar = _clashLeftImg.rectTransform;
            if (ArtCatalog != null && ArtCatalog.MogulBank != null)
                _clashLeftImg.sprite = ArtCatalog.MogulBank.SmearHeavy ?? ArtCatalog.MogulBank.AttackHeavy;

            _clashRightImg = ArcadeUiKit.MakeBox(act3Go.transform, "ClashR", new Vector2(0.52f, 0.12f), new Vector2(0.95f, 0.92f), Color.white);
            _clashRightImg.preserveAspect = true;
            _clashRightImg.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            _clashRightChar = _clashRightImg.rectTransform;
            if (ArtCatalog != null && ArtCatalog.BearBank != null)
                _clashRightImg.sprite = ArtCatalog.BearBank.SmearHeavy ?? ArtCatalog.BearBank.AttackHeavy;

            // =====================================================================
            // ACT 3b: Living Animated Title Screen (Parallax Drift + Sparks + Embers!)
            // =====================================================================
            var titleWrap = new GameObject("TitleArtGroup");
            titleWrap.transform.SetParent(canvas.transform, false);
            _titleArtRect = titleWrap.AddComponent<RectTransform>();
            ArcadeUiKit.SetRect(_titleArtRect, Vector2.zero, Vector2.one);
            _titleGroup = titleWrap.AddComponent<CanvasGroup>();
            _titleGroup.alpha = 0f;

            Sprite titleSpr = ArtCatalog != null ? ArtCatalog.TitleScreenHD : null;
            var bleedBg = ArcadeUiKit.MakeBox(titleWrap.transform, "TitleBleedBg", Vector2.zero, Vector2.one, new Color(0.16f, 0.18f, 0.26f, 1f), titleSpr);
            var bleedArf = bleedBg.gameObject.AddComponent<AspectRatioFitter>();
            bleedArf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            bleedArf.aspectRatio = 16f / 9f;

            var artImg = ArcadeUiKit.MakeBox(titleWrap.transform, "TitleHDArt", Vector2.zero, Vector2.one, Color.white, titleSpr);
            artImg.preserveAspect = true;
            var arf = artImg.gameObject.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 16f / 9f;

            // Animated electric clash pulses radiating from the fists collision center!
            _titleBoltImgA = ArcadeUiKit.MakeBox(titleWrap.transform, "ClashPulseA", new Vector2(0.40f, 0.30f), new Vector2(0.60f, 0.70f), new Color(1f, 0.88f, 0.35f, 0.5f), ringSpr);
            _titleBoltA = _titleBoltImgA.rectTransform;
            _titleBoltImgB = ArcadeUiKit.MakeBox(titleWrap.transform, "ClashPulseB", new Vector2(0.40f, 0.30f), new Vector2(0.60f, 0.70f), new Color(0.30f, 0.90f, 1f, 0.45f), ringSpr);
            _titleBoltB = _titleBoltImgB.rectTransform;

            // 18 rising live energy embers over the title screen
            _embers = new RectTransform[18];
            for (int i = 0; i < _embers.Length; i++)
            {
                Color ecol = (i % 2 == 0) ? new Color(1f, 0.84f, 0.26f, 0.78f) : new Color(0.32f, 0.92f, 1f, 0.78f);
                var em = ArcadeUiKit.MakeBox(titleWrap.transform, $"Ember_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ecol);
                em.rectTransform.sizeDelta = new Vector2(10f + (i % 3) * 5f, 10f + (i % 3) * 5f);
                em.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _embers[i] = em.rectTransform;
            }

            // Pulsing glowing arcade prompt overlay + invisible full-screen click target
            var promptWrap = new GameObject("PressStartPulse");
            promptWrap.transform.SetParent(titleWrap.transform, false);
            ArcadeUiKit.SetRect(promptWrap.AddComponent<RectTransform>(), new Vector2(0.28f, 0.02f), new Vector2(0.72f, 0.11f));
            _pressStartGroup = promptWrap.AddComponent<CanvasGroup>();
            ArcadeUiKit.MakeBox(promptWrap.transform, "PromptGlow", new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f), new Color(1f, 0.82f, 0.20f, 0.22f));

            ArcadeUiKit.MakeArcadeButton(canvas.transform, "BtnSkipOrStart", "", 22, new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one, HandleAnyPress, null, false);

            // Top-right subtle "SKIP INTRO / PRESS ANY KEY" badge during video acts 1 & 2
            ArcadeUiKit.MakeText(act2Go.transform, "SkipHint", "PRESS ANY KEY TO SKIP", 16, TextAnchor.UpperRight, new Color(1f, 1f, 1f, 0.65f), new Vector2(0.72f, 0.93f), new Vector2(0.98f, 0.985f));

            // Full-screen white impact flash overlay for anime cuts
            _flashOverlay = ArcadeUiKit.MakeBox(canvas.transform, "ImpactCutFlash", Vector2.zero, Vector2.one, new Color(1f, 0.98f, 0.92f, 0f));
            _flashOverlay.raycastTarget = false;
        }

        private void ApplyMontageBeat(int beatIdx)
        {
            if (ArtCatalog == null || beatIdx < 0 || beatIdx >= _montageBeats.Length) return;
            var beat = _montageBeats[beatIdx];
            var pL = ArticulatedFighterBuilder.GetPreset(beat.idL);
            var pR = ArticulatedFighterBuilder.GetPreset(beat.idR);

            _leftPortraitBg.sprite = ArtCatalog.GetPortrait(beat.idL);
            _rightPortraitBg.sprite = ArtCatalog.GetPortrait(beat.idR);
            _leftCaptionTxt.text = pL.DisplayName;
            _rightCaptionTxt.text = pR.DisplayName;
            _montageBannerTxt.text = beat.banner;
            _flashAlpha = 0.85f;
        }

        private void HandleAnyPress()
        {
            FighterAudioManager.Instance?.UnlockWebAudio();
            FighterAudioManager.Instance?.PlayUiConfirm();
            // Pressing any key during Act 1/2 jumps straight into the animated Title Screen; pressing on Title enters Main Menu!
            if (_t < 5.8f)
            {
                _t = 5.85f;
                _flashAlpha = 0.95f;
                FighterAudioManager.Instance?.PlayMusic(MusicTrackKind.Title);
                return;
            }
            ProceedToMenu();
        }

        private void ProceedToMenu()
        {
            if (_transitioning) return;
            _transitioning = true;
            GameSession25D.Instance.LoadScene(GameSession25D.SceneMainMenu);
        }

        private void Update()
        {
            _t += Time.deltaTime;

            // Continuous attract-mode loop if player watches the title screen for >18s
            if (_t > 19.5f)
            {
                _t = 0f;
                _lastBeat = -1;
                _flashAlpha = 0.7f;
            }

            // Continuous rotating background speedlines
            if (_speedBurstPivot != null)
                _speedBurstPivot.localRotation = Quaternion.Euler(0f, 0f, -_t * 28f);

            // Fade white anime cut flash
            if (_flashAlpha > 0f)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, Time.deltaTime * 2.8f);
                _flashOverlay.color = new Color(1f, 0.98f, 0.92f, _flashAlpha);
            }

            // === ACT 1 (0.0s - 1.5s): Studio Identity + Metallic Light Sweep ===
            if (_t < 1.5f)
            {
                float enter = CurveTween.EaseOutExpo(Mathf.Clamp01(_t / 0.45f));
                float exit = _t > 1.22f ? 1f - (_t - 1.22f) / 0.28f : 1f;
                _act1StudioGroup.alpha = Mathf.Clamp01(enter * exit);
                _act1StudioGroup.transform.localScale = Vector3.one * Mathf.Lerp(1.22f, 1.00f, enter);

                float sweepX = Mathf.Lerp(-0.15f, 1.15f, Mathf.Clamp01((_t - 0.25f) / 0.85f));
                _studioSweepBar.anchorMin = new Vector2(sweepX, 0.34f);
                _studioSweepBar.anchorMax = new Vector2(sweepX + 0.14f, 0.68f);

                _act2MontageGroup.alpha = 0f;
                _act3ClashGroup.alpha = 0f;
                _titleGroup.alpha = 0f;
            }
            // === ACT 2 (1.5s - 5.1s): 3-Beat Anime Fighter Showcase Montage ===
            else if (_t < 5.1f)
            {
                _act1StudioGroup.alpha = 0f;
                _act2MontageGroup.alpha = 1f;
                _act3ClashGroup.alpha = 0f;
                _titleGroup.alpha = 0f;

                float mt = _t - 1.5f;
                int beat = Mathf.Clamp((int)(mt / 1.2f), 0, _montageBeats.Length - 1);
                float bt = (mt % 1.2f) / 1.2f;

                if (beat != _lastBeat)
                {
                    _lastBeat = beat;
                    ApplyMontageBeat(beat);
                }

                // Dynamic slam-in + slow heroic zoom pan during each 1.2s cut!
                float slide = CurveTween.EaseOutExpo(Mathf.Clamp01(bt / 0.28f));
                _leftSlashPanel.anchoredPosition = new Vector2(Mathf.Lerp(-420f, 0f, slide) + bt * 24f, 0f);
                _rightSlashPanel.anchoredPosition = new Vector2(Mathf.Lerp(420f, 0f, slide) - bt * 24f, 0f);
                float zoom = Mathf.Lerp(1.00f, 1.09f, bt);
                _leftPortraitBg.rectTransform.localScale = Vector3.one * zoom;
                _rightPortraitBg.rectTransform.localScale = Vector3.one * zoom;

                // Animate live fighting poses (Anticipation -> Smear -> Strike -> Full-Body Idle!) inside montage!
                if (ArtCatalog != null)
                {
                    var bL = ArtCatalog.GetBankForFighter(_montageBeats[beat].idL);
                    var bR = ArtCatalog.GetBankForFighter(_montageBeats[beat].idR);
                    _leftSpriteImg.sprite = PickMontageSprite(bL, bt);
                    _rightSpriteImg.sprite = PickMontageSprite(bR, bt);
                }
            }
            // === ACT 3a (5.1s - 5.85s): High-Speed Center Clash Impact ===
            else if (_t < 5.85f)
            {
                _act1StudioGroup.alpha = 0f;
                _act2MontageGroup.alpha = 0f;
                _act3ClashGroup.alpha = 1f;
                _titleGroup.alpha = 0f;

                float ct = (_t - 5.1f) / 0.75f;
                float rush = CurveTween.EaseOutExpo(Mathf.Clamp01(ct / 0.35f));
                float shake = ct > 0.32f ? Mathf.Sin(ct * 95f) * (1f - ct) * 28f : 0f;
                _clashLeftChar.anchoredPosition = new Vector2(Mathf.Lerp(-520f, 95f, rush) + shake, shake * 0.4f);
                _clashRightChar.anchoredPosition = new Vector2(Mathf.Lerp(520f, -95f, rush) - shake, -shake * 0.4f);

                float ringT = Mathf.Clamp01((ct - 0.28f) / 0.70f);
                _shockwaveRingA.localScale = Vector3.one * Mathf.Lerp(0.1f, 6.2f, CurveTween.EaseOutCubic(ringT));
                _shockwaveRingB.localScale = Vector3.one * Mathf.Lerp(0.1f, 4.6f, CurveTween.EaseOutCubic(ringT));
                _shockwaveImgA.color = new Color(1f, 0.84f, 0.22f, 1f - ringT);
                _shockwaveImgB.color = new Color(0.24f, 0.90f, 1f, 1f - ringT);

                if (ct > 0.88f) _flashAlpha = Mathf.Max(_flashAlpha, 0.96f);
            }
            // === ACT 3b (5.85s+): Living Animated Title Screen (Parallax + Electric Pulse + Rising Embers) ===
            else
            {
                _act1StudioGroup.alpha = 0f;
                _act2MontageGroup.alpha = 0f;
                _act3ClashGroup.alpha = 0f;

                float lt = _t - 5.85f;
                float slam = CurveTween.EaseOutExpo(Mathf.Clamp01(lt / 0.45f));
                _titleGroup.alpha = Mathf.Clamp01(lt / 0.18f);

                // Subtle continuous cinematic camera breathing & parallax drift on the Title Artwork!
                float swayX = Mathf.Sin(lt * 0.95f) * 14f;
                float swayY = Mathf.Cos(lt * 0.72f) * 8f;
                float breathZoom = Mathf.Lerp(1.16f, 1.02f, slam) + Mathf.Sin(lt * 1.4f) * 0.012f;
                _titleArtRect.localScale = Vector3.one * breathZoom;
                _titleArtRect.anchoredPosition = new Vector2(swayX, swayY);

                // Repeating energy shockwaves pulsing out of the center fist clash!
                float pA = (lt * 0.85f) % 1f;
                float pB = ((lt * 0.85f) + 0.5f) % 1f;
                _titleBoltA.localScale = Vector3.one * Mathf.Lerp(0.2f, 3.2f, pA);
                _titleBoltImgA.color = new Color(1f, 0.86f, 0.28f, (1f - pA) * 0.38f);
                _titleBoltB.localScale = Vector3.one * Mathf.Lerp(0.2f, 2.8f, pB);
                _titleBoltImgB.color = new Color(0.28f, 0.92f, 1f, (1f - pB) * 0.34f);

                // Animate 18 rising embers drifting upward continuously
                for (int i = 0; i < _embers.Length; i++)
                {
                    float eCycle = ((lt * (0.22f + (i % 4) * 0.08f)) + i * 0.17f) % 1f;
                    float ex = -860f + (i * 101f) % 1720f + Mathf.Sin(lt * 2.2f + i) * 32f;
                    float ey = Mathf.Lerp(-540f, 540f, eCycle);
                    _embers[i].anchoredPosition = new Vector2(ex, ey);
                    _embers[i].localScale = Vector3.one * Mathf.Sin(eCycle * Mathf.PI);
                }

                // Pulsing PRESS ANY BUTTON highlight glow
                if (_pressStartGroup != null)
                    _pressStartGroup.alpha = 0.25f + 0.75f * Mathf.Abs(Mathf.Sin(lt * 3.8f));
            }

            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (_t > 0.45f && ((kb != null && kb.anyKey.wasPressedThisFrame) || (pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))))
            {
                HandleAnyPress();
            }
        }

        private static Sprite PickMontageSprite(FighterSpriteBank bank, float bt)
        {
            if (bank == null) return null;
            if (bt < 0.20f) return bank.SpecStart ?? bank.Anticipation ?? bank.Idle;
            if (bt < 0.34f) return bank.SmearSpecial ?? bank.Special ?? bank.Idle;
            if (bt < 0.65f) return bank.Special ?? bank.AttackHeavy ?? bank.Idle;
            if (bank.IdleCycle != null && bank.IdleCycle.Length >= 8)
                return bank.IdleCycle[(int)(bt * 16f) % bank.IdleCycle.Length] ?? bank.Idle;
            return bank.Idle;
        }

        private static Sprite BuildRingSprite(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float h = sz * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Exp(-Mathf.Pow((d - 0.82f) / 0.08f, 2f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ring));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        }
    }
}
