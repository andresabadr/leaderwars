using System;
using UnityEngine;
using Fighter.Core;
using Fighter.Characters;
using Fighter.Simulation.Core;
using Fighter.Presentation;

namespace Fighter.Animation
{
    public enum KoFallPhase
    {
        None = 0,
        ImpactFreeze,
        SlowMoAscent,
        SlowMoDescent,
        GroundBounce,
        FlatOnBack
    }

    /// <summary>
    /// Deterministic presentation physics controller for the classic Street Fighter / MvC3
    /// slow-motion K.O. finishing fall where the defeated fighter arcs backward in slow motion,
    /// bounces once on impact, and settles flat on their back on the stage floor.
    /// </summary>
    [Serializable]
    public struct KoSlowMoFinale
    {
        public bool Active;
        public int LosingTeamIndex; // 0 = Team1 lost, 1 = Team2 lost
        public int LoserFacingSign;
        public float Elapsed;
        public float PosX;
        public float PosY;
        public float VelX;
        public float VelY;
        public bool HasBounced;
        public bool GroundedFinal;
        public float GroundedHoldTimer;
        public bool JustHitGroundThisStep;
        public KoFallPhase Phase;

        public const float FreezeDuration = 0.26f;
        public const float SlowMoTimeScale = 0.36f;
        public const float Gravity = -16.5f;
        public const float FinalHoldSeconds = 0.65f;
        public const float StageHalfBound = 8.4f;

        public void Begin(int losingTeamIdx, float startX, float startY, int loserFacingSign, float knockDirX)
        {
            Active = true;
            LosingTeamIndex = losingTeamIdx;
            LoserFacingSign = loserFacingSign >= 0 ? 1 : -1;
            Elapsed = 0f;
            PosX = startX;
            PosY = Mathf.Max(0.15f, startY);
            float dir = knockDirX != 0f ? Mathf.Sign(knockDirX) : -LoserFacingSign;
            VelX = dir * 5.4f;
            VelY = 6.0f;
            HasBounced = false;
            GroundedFinal = false;
            GroundedHoldTimer = 0f;
            JustHitGroundThisStep = false;
            Phase = KoFallPhase.ImpactFreeze;
        }

        /// <summary>Advances the slow-motion K.O. sequence by real unscaled deltaTime. Returns true when ready to show Victory Screen.</summary>
        public bool Step(float realDt)
        {
            JustHitGroundThisStep = false;
            if (!Active) return true;

            Elapsed += realDt;

            // Phase 1: Heavy Impact Freeze-Frame
            if (Elapsed < FreezeDuration)
            {
                Phase = KoFallPhase.ImpactFreeze;
                return false;
            }

            // Phase 2 & 3: Slow-Motion Airborne Back-Fall & Secondary Floor Bounce
            if (!GroundedFinal)
            {
                // Run slow-motion during the dramatic airborne arc, ramping smoothly toward real-time on the final ground settle
                float timeScale = HasBounced ? 0.55f : SlowMoTimeScale;
                float simDt = realDt * timeScale;

                VelY += Gravity * simDt;
                PosX = Mathf.Clamp(PosX + VelX * simDt, -StageHalfBound, StageHalfBound);
                PosY += VelY * simDt;

                if (PosY <= 0f)
                {
                    PosY = 0f;
                    JustHitGroundThisStep = true;
                    if (!HasBounced)
                    {
                        // First impact on back -> crisp arcade ground bounce!
                        HasBounced = true;
                        VelY = 2.65f;
                        VelX *= 0.44f;
                        Phase = KoFallPhase.GroundBounce;
                    }
                    else
                    {
                        // Second touchdown -> slide/settle flat on back!
                        VelY = 0f;
                        VelX = 0f;
                        GroundedFinal = true;
                        Phase = KoFallPhase.FlatOnBack;
                    }
                }
                else
                {
                    if (HasBounced)
                        Phase = KoFallPhase.GroundBounce;
                    else
                        Phase = VelY > 0.6f ? KoFallPhase.SlowMoAscent : KoFallPhase.SlowMoDescent;
                }
                return false;
            }

            // Phase 4: Hold flat on back on stage floor while winner poses before Victory Overlay appears
            Phase = KoFallPhase.FlatOnBack;
            GroundedHoldTimer += realDt;
            if (GroundedHoldTimer >= FinalHoldSeconds)
            {
                Active = false;
                return true;
            }
            return false;
        }
    }

    [Serializable]
    public class FighterSpriteBank
    {
        public Sprite Idle;
        public Sprite IdleB1;
        public Sprite IdleB2;
        public Sprite Anticipation;
        public Sprite Crouch;
        public Sprite AttackLight;
        public Sprite SmearLight;
        public Sprite AttackHeavy;
        public Sprite SmearHeavy;
        public Sprite Launcher;
        public Sprite SmearLauncher;
        public Sprite Special;
        public Sprite SmearSpecial;
        public Sprite Guard;
        public Sprite Hitstun;
        public Sprite Victory;

        [Header("Fluid Full-Body Keyframe & Inbetween Cycles (SF2 / Cody Reference Bank)")]
        public Sprite[] IdleCycle;          // 8 full-body multi-part breathing frames
        public Sprite[] WalkForwardCycle;   // 6 frames
        public Sprite[] WalkBackCycle;      // 6 frames
        public Sprite[] CrouchFrames;       // 3 frames (In, Hold, Breath)
        public Sprite[] DashFrames;         // 3 frames (Coil, Sprint Streaks, Brake)
        public Sprite[] AirFrames;          // 4 Neutral Jump frames (Rise, Tuck, Apex, Fall)
        public Sprite[] JumpForwardFrames;  // 6 Forward Diagonal Somersault frames
        public Sprite[] JumpBackFrames;     // 6 Back Diagonal Flip frames
        public Sprite[] RollFrames;         // 6 Evasive Ground Roll frames

        [Header("Attack Startup & Recovery Inbetweens")]
        public Sprite LightStart, LightRec1, LightRec2;
        public Sprite HeavyStart, HeavyRec1, HeavyRec2;
        public Sprite LaunchStart, LaunchRec1, LaunchRec2;
        public Sprite SpecStart, SpecRec1, SpecRec2;

        [Header("Defense, Hitstun, Knockdown, Wakeup & Victory")]
        public Sprite GuardIn, GuardPush;
        public Sprite Hit0, Hit2, Hit3;
        public Sprite KdFall, KdGround, Wakeup0, Wakeup1;
        public Sprite Vic0, Vic1;
    }

    /// <summary>
    /// Dan Root / Street Fighter Alpha style 2D Fighting Sprite Animator running inside 2.5D URP space.
    /// Implements stepped 12fps idle rhythm, Anticipation wind-up, painted Comic Smear strike frames,
    /// Active Strike holds, Hitstop micro-shake, Overshoot recovery, and 3D Hitbox/Hurtbox overlays.
    /// </summary>
    public class SpriteFighterAnimator25D : MonoBehaviour
    {
        public int CharacterId;
        public byte PaletteIndex;
        public Color TintColor = Color.white;
        public Color AuraColor = new Color(1f, 0.82f, 0.22f);

        private FighterSpriteBank _bank;
        private SpriteRenderer _sr;
        private SpriteRenderer _shadowSr;
        private MaterialPropertyBlock _mpb;
        private GameObject _hurtboxCube;
        private GameObject _hitboxCube;

        private bool _showcaseMode;
        private float _showcaseTimer;
        private float _entranceTimer = 1f;
        private float _afterimageCd;
        private const float WorldSpriteScale = 0.68f; // Heroic arcade scale (512px @102PPU -> ~3.40 world units tall)

        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
        private static readonly int HitFlashColId = Shader.PropertyToID("_HitFlashColor");
        private static readonly int AuraGlowId = Shader.PropertyToID("_AuraGlow");
        private static readonly int AuraColId = Shader.PropertyToID("_AuraColor");

        public static SpriteFighterAnimator25D Create(int charId, FighterSpriteBank bank, Color tint, Color aura, Transform parent, int sortingOrder, byte paletteIndex = 0)
        {
            var root = new GameObject($"HD2DFighter_{charId}_C{paletteIndex}");
            if (parent != null) root.transform.SetParent(parent, false);
            var ctrl = root.AddComponent<SpriteFighterAnimator25D>();
            ctrl.Initialize(charId, bank, tint, aura, sortingOrder, paletteIndex);
            return ctrl;
        }

        public void Initialize(int charId, FighterSpriteBank bank, Color tint, Color aura, int sortingOrder, byte paletteIndex = 0)
        {
            CharacterId = charId;
            PaletteIndex = (byte)(paletteIndex % FighterPaletteCatalog.PaletteCount);
            _bank = bank;
            TintColor = tint;
            var variant = FighterPaletteCatalog.GetVariant(charId, PaletteIndex);
            AuraColor = PaletteIndex == 0 ? aura : variant.RimColor;
            _mpb = new MaterialPropertyBlock();

            var bodyGo = new GameObject("SpriteBody");
            bodyGo.transform.SetParent(transform, false);
            _sr = bodyGo.AddComponent<SpriteRenderer>();
            _sr.sortingOrder = sortingOrder;
            _sr.sprite = bank != null ? bank.Idle : null;
            _sr.color = tint;

            Shader sh = Shader.Find("ClashOfPowers/ArcadeSprite25D");
            if (sh != null) _sr.sharedMaterial = new Material(sh);

            ApplyPaletteToRenderer();

            // Crisp grounded contact shadow disc anchored flat on floor beneath feet (Y = -0.02)!
            var shGo = new GameObject("GroundShadow");
            shGo.transform.SetParent(transform, false);
            _shadowSr = shGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = BuildShadowDisc(64);
            _shadowSr.color = new Color(0f, 0f, 0f, 0.62f);
            _shadowSr.sortingOrder = 2;
            shGo.transform.localRotation = Quaternion.identity;
            shGo.transform.localScale = new Vector3(2.35f, 0.44f, 1f);
        }

        public void ApplyPalette(byte paletteIndex)
        {
            PaletteIndex = (byte)(paletteIndex % FighterPaletteCatalog.PaletteCount);
            var variant = FighterPaletteCatalog.GetVariant(CharacterId, PaletteIndex);
            AuraColor = variant.RimColor;
            ApplyPaletteToRenderer();
        }

        private void ApplyPaletteToRenderer()
        {
            if (_sr == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _sr.GetPropertyBlock(_mpb);
            FighterPaletteCatalog.ApplyToPropertyBlock(_mpb, CharacterId, PaletteIndex);
            _sr.SetPropertyBlock(_mpb);
        }

        public void EnableShowcase(bool enable, int facingSign = 1, bool entrancePop = false)
        {
            _showcaseMode = enable;
            _showcaseTimer = 0f;
            _entranceTimer = entrancePop ? 0f : 1f;
            if (_sr != null)
                _sr.transform.localScale = new Vector3(facingSign * WorldSpriteScale, WorldSpriteScale, 1f);
        }

        private void Update()
        {
            if (!_showcaseMode || _bank == null || _sr == null) return;
            _showcaseTimer += Time.deltaTime;

            float sign = Mathf.Sign(_sr.transform.localScale.x);
            if (sign == 0f) sign = 1f;

            if (_entranceTimer < 1f)
            {
                _entranceTimer = Mathf.Clamp01(_entranceTimer + Time.deltaTime * 2.1f);
                float pop = CurveTween.EaseOutBack(_entranceTimer, 1.8f);
                if (_entranceTimer < 0.22f && _bank.SpecStart != null) _sr.sprite = _bank.SpecStart;
                else if (_entranceTimer < 0.48f) _sr.sprite = _bank.Special;
                else if (_entranceTimer < 0.72f && _bank.SpecRec1 != null) _sr.sprite = _bank.SpecRec1;
                else if (_entranceTimer < 0.88f && _bank.SpecRec2 != null) _sr.sprite = _bank.SpecRec2;
                else _sr.sprite = _bank.Idle;
                _sr.transform.localScale = new Vector3(sign * WorldSpriteScale * pop, WorldSpriteScale * pop, 1f);
                return;
            }

            // Fluid 6-frame stepped 2D idle breathing cycle (~10 fps arcade rhythm)
            if (_bank.IdleCycle != null && _bank.IdleCycle.Length >= 6)
            {
                int idx = Mathf.FloorToInt(_showcaseTimer * 10f) % _bank.IdleCycle.Length;
                _sr.sprite = _bank.IdleCycle[idx] != null ? _bank.IdleCycle[idx] : _bank.Idle;
            }
            else
            {
                int step = Mathf.FloorToInt(_showcaseTimer * 7.5f) % 4;
                _sr.sprite = step == 1 ? _bank.IdleB1 : (step == 3 ? _bank.IdleB2 : _bank.Idle);
            }
            _sr.transform.localScale = new Vector3(sign * WorldSpriteScale, WorldSpriteScale, 1f);
            _shadowSr.transform.position = new Vector3(transform.position.x, 0.03f, transform.position.z);
        }

        public void SyncFromSim(in FighterMemberState state, bool factorViral, bool hitstopFrozen, bool showHitboxes, FighterVfxPool vfx, bool visible = true)
        {
            _showcaseMode = false;
            gameObject.SetActive(visible);
            if (!visible || _bank == null || _sr == null) return;

            float wx = state.Position.X.ToFloat();
            float wy = state.Position.Y.ToFloat();

            // Arcade hitstop vibration micro-jitter on defender during impact freeze!
            float jitterX = (hitstopFrozen && state.FlashFrames > 0) ? (Mathf.Sin(Time.unscaledTime * 110f) * 0.09f) : 0f;
            transform.position = new Vector3(wx + jitterX, wy, 0f);

            // Ground contact shadow stays clamped directly on the walkable combat floor (Y = -0.02)!
            float airScale = Mathf.Clamp01(1f - wy * 0.14f);
            _shadowSr.transform.position = new Vector3(wx, -0.02f, 0.02f);
            _shadowSr.transform.localScale = new Vector3(2.40f * airScale, 0.45f * airScale, 1f);

            float sign = state.FacingSign >= 0 ? 1f : -1f;
            float sx = WorldSpriteScale;
            float sy = WorldSpriteScale;
            float rotZ = 0f;
            float offsetX = 0f;
            float offsetY = 0f;

            Sprite chosen = _bank.Idle;

            if (state.ActionState == FighterActionState.Attack || state.ActionState == FighterActionState.AssistActive)
            {
                ref readonly var spec = ref FighterRosterCatalog.Get(state.CharacterId);
                int startup = 6, active = 4, recovery = 10;
                if (spec.TryGetMove(state.ActiveMoveKind, out SimMoveSpec m))
                {
                    startup = m.StartupFrames;
                    active = m.ActiveFrames;
                    recovery = Mathf.Max(4, m.RecoveryFrames);
                }

                if (state.StateFrame < startup)
                {
                    // Phase 1: Two-stage ANTICIPATION wind-up (early coil -> tailored move startup inbetween)
                    bool lateStartup = state.StateFrame >= Mathf.Max(1, startup / 2);
                    chosen = lateStartup
                        ? PickStartupInbetween(state.ActiveMoveKind)
                        : (_bank.Anticipation != null ? _bank.Anticipation : _bank.Idle);
                    sx *= 0.96f;
                    sy *= 0.95f;
                    offsetX = -0.09f * sign;
                }
                else if (state.StateFrame <= startup + 1)
                {
                    // Phase 2: EXAGGERATED COMIC SMEAR FRAME!
                    chosen = PickSmearSprite(state.ActiveMoveKind);
                    sx *= 1.12f;
                    sy *= 0.97f;
                    offsetX = 0.15f * sign;
                }
                else if (state.StateFrame < startup + active + 1)
                {
                    // Phase 3: CRISP ACTIVE STRIKE HOLD
                    chosen = PickStrikeSprite(state.ActiveMoveKind);
                    sx *= 1.04f;
                    offsetX = 0.08f * sign;
                }
                else
                {
                    // Phase 4: Two-stage RECOVERY follow-through -> smooth stance settle
                    int recElapsed = state.StateFrame - (startup + active + 1);
                    chosen = recElapsed < Mathf.Max(2, recovery / 2)
                        ? PickRecoveryInbetween(state.ActiveMoveKind, firstStage: true)
                        : PickRecoveryInbetween(state.ActiveMoveKind, firstStage: false);
                    offsetX = (recElapsed < recovery / 2 ? 0.04f : 0.01f) * sign;
                }
            }
            else if (state.ActionState == FighterActionState.WalkForward)
            {
                chosen = PickCycle(_bank.WalkForwardCycle, (state.StateFrame / 4), _bank.Idle);
                rotZ = -2.0f * sign;
            }
            else if (state.ActionState == FighterActionState.WalkBack)
            {
                chosen = PickCycle(_bank.WalkBackCycle, (state.StateFrame / 4), _bank.Idle);
                rotZ = 1.8f * sign;
            }
            else if (state.ActionState == FighterActionState.RollForward || state.ActionState == FighterActionState.RollBack)
            {
                if (_bank.RollFrames != null && _bank.RollFrames.Length >= 6)
                {
                    int idx = Mathf.Clamp(state.StateFrame / 3, 0, _bank.RollFrames.Length - 1);
                    if (state.ActionState == FighterActionState.RollBack)
                        idx = (_bank.RollFrames.Length - 1) - idx;
                    chosen = _bank.RollFrames[idx] != null ? _bank.RollFrames[idx] : _bank.Crouch;
                }
                else
                {
                    chosen = _bank.Crouch != null ? _bank.Crouch : _bank.Guard;
                }
            }
            else if (state.ActionState == FighterActionState.DashForward || state.ActionState == FighterActionState.DashBack)
            {
                if (_bank.DashFrames != null && _bank.DashFrames.Length >= 3)
                {
                    int idx = state.StateFrame < 3 ? 0 : (state.StateFrame < 10 ? 1 : 2);
                    chosen = _bank.DashFrames[idx] != null ? _bank.DashFrames[idx] : _bank.Anticipation;
                }
                else
                {
                    chosen = _bank.Anticipation != null ? _bank.Anticipation : _bank.Idle;
                }
                sx *= 1.08f;
                sy *= 0.94f;
                rotZ = state.ActionState == FighterActionState.DashForward ? -6f * sign : 6f * sign;
            }
            else if (state.ActionState == FighterActionState.Crouch || state.ActionState == FighterActionState.GuardCrouch)
            {
                if (_bank.CrouchFrames != null && _bank.CrouchFrames.Length >= 3)
                {
                    int idx = state.StateFrame < 3 ? 0 : (((state.StateFrame / 10) % 2 == 0) ? 1 : 2);
                    chosen = _bank.CrouchFrames[idx] != null ? _bank.CrouchFrames[idx] : _bank.Crouch;
                }
                else
                {
                    chosen = _bank.Crouch != null ? _bank.Crouch : _bank.Guard;
                }
            }
            else if (state.ActionState == FighterActionState.GuardStand || state.ActionState == FighterActionState.GuardAir)
            {
                if (state.StateFrame < 3 && _bank.GuardIn != null)
                    chosen = _bank.GuardIn;
                else if ((state.FlashFrames > 0 || state.StateFrame < 7) && _bank.GuardPush != null)
                    chosen = _bank.GuardPush;
                else
                    chosen = _bank.Guard;
            }
            else if (state.ActionState == FighterActionState.Hitstun || state.ActionState == FighterActionState.GuardCrush)
            {
                if (state.StateFrame < 3 && _bank.Hit0 != null)
                    chosen = _bank.Hit0;
                else if (state.StateFrame < 9)
                    chosen = _bank.Hitstun;
                else if (state.StateFrame < 14 && _bank.Hit2 != null)
                    chosen = _bank.Hit2;
                else
                    chosen = _bank.Hit3 != null ? _bank.Hit3 : _bank.Hitstun;
                rotZ = 4f * sign;
            }
            else if (state.ActionState == FighterActionState.Launched || state.ActionState == FighterActionState.KO)
            {
                if (state.ActionState == FighterActionState.KO && state.Position.Y.Raw <= 0 && _bank.KdGround != null)
                {
                    chosen = _bank.KdGround;
                    rotZ = 0f;
                    offsetY = 0f;
                }
                else if (state.Velocity.Y.Raw < 0 && _bank.KdFall != null)
                {
                    chosen = _bank.KdFall;
                    rotZ = 0f;
                    offsetY = 0.14f;
                }
                else
                {
                    chosen = (state.StateFrame < 4 && _bank.Hit0 != null)
                        ? _bank.Hit0
                        : ((state.StateFrame > 10 && _bank.Hit2 != null) ? _bank.Hit2 : _bank.Hitstun);
                    rotZ = Mathf.Clamp(14f + state.StateFrame * 1.8f, 14f, 44f) * sign;
                    offsetY = 0.24f;
                }
            }
            else if (state.ActionState == FighterActionState.Knockdown)
            {
                chosen = (state.StateFrame < 4 && _bank.KdFall != null)
                    ? _bank.KdFall
                    : (_bank.KdGround != null ? _bank.KdGround : _bank.Hitstun);
                rotZ = 0f;
            }
            else if (state.ActionState == FighterActionState.Wakeup)
            {
                chosen = (state.StateFrame < 5 && _bank.Wakeup0 != null)
                    ? _bank.Wakeup0
                    : (_bank.Wakeup1 != null ? _bank.Wakeup1 : _bank.Idle);
                rotZ = 0f;
            }
            else if (state.ActionState == FighterActionState.Victory)
            {
                if (state.StateFrame < 6 && _bank.Vic0 != null) chosen = _bank.Vic0;
                else if (state.StateFrame < 14 && _bank.Vic1 != null) chosen = _bank.Vic1;
                else chosen = _bank.Victory;
            }
            else if (state.ActionState == FighterActionState.Airborne)
            {
                // True Directional Jump Animations (Ref: SF2 Ryu Neutral Jump vs Forward Somersault vs Backflip!)
                if (state.JumpDir > 0 && _bank.JumpForwardFrames != null && _bank.JumpForwardFrames.Length >= 6)
                {
                    int idx = Mathf.Clamp(state.StateFrame / 4, 0, _bank.JumpForwardFrames.Length - 1);
                    chosen = _bank.JumpForwardFrames[idx] ?? _bank.Idle;
                }
                else if (state.JumpDir < 0 && _bank.JumpBackFrames != null && _bank.JumpBackFrames.Length >= 6)
                {
                    int idx = Mathf.Clamp(state.StateFrame / 4, 0, _bank.JumpBackFrames.Length - 1);
                    chosen = _bank.JumpBackFrames[idx] ?? _bank.Idle;
                }
                else if (_bank.AirFrames != null && _bank.AirFrames.Length >= 4)
                {
                    float vy = state.Velocity.Y.ToFloat();
                    int idx = vy > 5.5f ? 0 : (vy > 1.2f ? 1 : (vy > -2.5f ? 2 : 3));
                    chosen = _bank.AirFrames[idx] != null ? _bank.AirFrames[idx] : _bank.Idle;
                }
                else
                {
                    chosen = state.Velocity.Y.Raw > 0 ? _bank.Launcher : _bank.IdleB2;
                }
            }
            else
            {
                // True Full-Body 8-Frame Multi-Part Breathing & Guard-Pump Idle Cycle (~10 fps)
                chosen = PickCycle(_bank.IdleCycle, (state.StateFrame / 6), _bank.Idle);
            }

            _sr.sprite = chosen;
            _sr.transform.localPosition = new Vector3(offsetX, offsetY, 0f);
            _sr.transform.localScale = new Vector3(sign * sx, sy, 1f);
            _sr.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            // Shader HitFlash, Alternate Palette & HDR Aura Glow (URP Bloom!)
            byte activePal = state.PaletteIndex;
            if (activePal != PaletteIndex)
            {
                PaletteIndex = (byte)(activePal % FighterPaletteCatalog.PaletteCount);
                AuraColor = FighterPaletteCatalog.GetVariant(CharacterId, PaletteIndex).RimColor;
            }
            float flash = state.FlashFrames > 0 ? 0.56f : 0f;
            float aura = factorViral ? 1.4f : (state.ActiveMoveKind >= MoveKind.HyperLv1A ? 1.6f : (state.ActiveMoveKind == MoveKind.SpecialCommand ? 0.95f : 0.15f));
            _sr.GetPropertyBlock(_mpb);
            FighterPaletteCatalog.ApplyToPropertyBlock(_mpb, CharacterId, PaletteIndex);
            _mpb.SetFloat(HitFlashId, flash);
            _mpb.SetColor(HitFlashColId, Color.white);
            _mpb.SetFloat(AuraGlowId, aura);
            _mpb.SetColor(AuraColId, factorViral ? new Color(1f, 0.22f, 0.25f) : AuraColor);
            _sr.SetPropertyBlock(_mpb);

            // Classic SFA3/MvC3 Afterimage ghost trails on Dash, Roll, Unique Signature Commands, Supers, and Factor Viral
            bool trailOn = factorViral ||
                           state.ActionState == FighterActionState.DashForward ||
                           state.ActionState == FighterActionState.DashBack ||
                           state.ActionState == FighterActionState.RollForward ||
                           state.ActionState == FighterActionState.RollBack ||
                           state.ActiveMoveKind == MoveKind.SpecialCommand ||
                           state.ActiveMoveKind == MoveKind.HyperLv1A ||
                           state.ActiveMoveKind == MoveKind.HyperLv1B ||
                           state.ActiveMoveKind == MoveKind.HyperLv3;
            _afterimageCd -= Time.deltaTime;
            if (trailOn && _afterimageCd <= 0f && vfx != null)
            {
                _afterimageCd = 0.045f;
                Color ghostCol = factorViral ? new Color(1f, 0.24f, 0.20f, 0.45f) : new Color(AuraColor.r, AuraColor.g, AuraColor.b, 0.48f);
                vfx.SpawnAfterimage(_sr.sprite, _sr.transform.position, _sr.transform.lossyScale, ghostCol);
            }

            UpdateDebugBoxes(state, showHitboxes);
        }

        /// <summary>
        /// Renders the dramatic slow-motion final K.O. back-fall animation directly from KoSlowMoFinale physics:
        /// ImpactFreeze (Hit_0 + vibration + white flash) -> SlowMoAscent (Hitstun arch) -> SlowMoDescent (KD_Fall back-first)
        /// -> GroundBounce (KD_Fall/KD_Ground) -> FlatOnBack (KD_Ground resting flat on floor at Y=0!).
        /// </summary>
        public void SyncKoSlowMoVisual(in KoSlowMoFinale ko, FighterVfxPool vfx)
        {
            _showcaseMode = false;
            gameObject.SetActive(true);
            if (_bank == null || _sr == null) return;

            float sign = ko.LoserFacingSign >= 0 ? 1f : -1f;
            float jitterX = ko.Phase == KoFallPhase.ImpactFreeze ? Mathf.Sin(Time.unscaledTime * 125f) * 0.13f : 0f;
            transform.position = new Vector3(ko.PosX + jitterX, ko.PosY, 0f);

            // Ground shadow scales tightly beneath the falling fighter on floor Y = -0.02!
            float airScale = Mathf.Clamp01(1f - ko.PosY * 0.14f);
            float flatWide = ko.Phase == KoFallPhase.FlatOnBack ? 1.28f : 1.0f;
            _shadowSr.transform.position = new Vector3(ko.PosX, -0.02f, 0.02f);
            _shadowSr.transform.localScale = new Vector3(2.40f * airScale * flatWide, 0.45f * airScale, 1f);

            Sprite chosen = _bank.Hitstun;
            float rotZ = 0f;
            float flash = 0f;
            float offsetY = 0f;

            switch (ko.Phase)
            {
                case KoFallPhase.ImpactFreeze:
                    chosen = _bank.Hit0 != null ? _bank.Hit0 : _bank.Hitstun;
                    rotZ = 8f * sign;
                    flash = 0.85f;
                    break;
                case KoFallPhase.SlowMoAscent:
                    chosen = _bank.Hit2 != null ? _bank.Hit2 : _bank.Hitstun;
                    rotZ = 22f * sign;
                    flash = 0.25f;
                    offsetY = 0.15f;
                    break;
                case KoFallPhase.SlowMoDescent:
                    chosen = _bank.KdFall != null ? _bank.KdFall : _bank.Hitstun;
                    rotZ = 0f; // KD_Fall is pre-angled back-first cleanly above floor!
                    offsetY = 0.10f;
                    break;
                case KoFallPhase.GroundBounce:
                    chosen = ko.PosY > 0.12f
                        ? (_bank.KdFall != null ? _bank.KdFall : _bank.Hitstun)
                        : (_bank.KdGround != null ? _bank.KdGround : _bank.Hitstun);
                    rotZ = 0f;
                    flash = ko.JustHitGroundThisStep ? 0.40f : 0f;
                    break;
                case KoFallPhase.FlatOnBack:
                    chosen = _bank.KdGround != null ? _bank.KdGround : _bank.Hitstun;
                    rotZ = 0f;
                    offsetY = 0f; // Back resting solidly on stage floor!
                    break;
            }

            _sr.sprite = chosen;
            _sr.transform.localPosition = new Vector3(0f, offsetY, 0f);
            _sr.transform.localScale = new Vector3(sign * WorldSpriteScale, WorldSpriteScale, 1f);
            _sr.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            _sr.GetPropertyBlock(_mpb);
            FighterPaletteCatalog.ApplyToPropertyBlock(_mpb, CharacterId, PaletteIndex);
            _mpb.SetFloat(HitFlashId, flash);
            _mpb.SetColor(HitFlashColId, Color.white);
            _mpb.SetFloat(AuraGlowId, ko.Phase == KoFallPhase.ImpactFreeze ? 1.2f : 0f);
            _mpb.SetColor(AuraColId, new Color(1f, 0.22f, 0.22f));
            _sr.SetPropertyBlock(_mpb);

            // Dramatic slow-motion crimson/gold afterimage trails while flying backward through the air!
            _afterimageCd -= Time.unscaledDeltaTime;
            if ((ko.Phase == KoFallPhase.SlowMoAscent || ko.Phase == KoFallPhase.SlowMoDescent) && _afterimageCd <= 0f && vfx != null)
            {
                _afterimageCd = 0.095f;
                vfx.SpawnAfterimage(_sr.sprite, _sr.transform.position, _sr.transform.lossyScale, new Color(1f, 0.30f, 0.24f, 0.44f));
            }
        }

        /// <summary>Plays the smooth 3-frame Victory pose sequence (Vic0 -> Vic1 -> Victory) during the KO slow-motion finale.</summary>
        public void SyncWinnerVictoryVisual(in FighterMemberState state, float koElapsed)
        {
            _showcaseMode = false;
            gameObject.SetActive(true);
            if (_bank == null || _sr == null) return;

            float wx = state.Position.X.ToFloat();
            transform.position = new Vector3(wx, 0f, 0f);
            _shadowSr.transform.position = new Vector3(wx, -0.02f, 0.02f);
            _shadowSr.transform.localScale = new Vector3(2.40f, 0.45f, 1f);

            Sprite chosen = koElapsed < 0.75f
                ? _bank.Idle
                : (koElapsed < 1.15f ? (_bank.Vic0 ?? _bank.Victory) : (koElapsed < 1.55f ? (_bank.Vic1 ?? _bank.Victory) : _bank.Victory));
            float sign = state.FacingSign >= 0 ? 1f : -1f;
            _sr.sprite = chosen;
            _sr.transform.localPosition = Vector3.zero;
            _sr.transform.localScale = new Vector3(sign * WorldSpriteScale, WorldSpriteScale, 1f);
            _sr.transform.localRotation = Quaternion.identity;

            _sr.GetPropertyBlock(_mpb);
            FighterPaletteCatalog.ApplyToPropertyBlock(_mpb, CharacterId, PaletteIndex);
            _mpb.SetFloat(HitFlashId, 0f);
            _mpb.SetFloat(AuraGlowId, 0.65f);
            _mpb.SetColor(AuraColId, AuraColor);
            _sr.SetPropertyBlock(_mpb);
        }

        private static Sprite PickCycle(Sprite[] cycle, int step, Sprite fallback)
        {
            if (cycle == null || cycle.Length == 0) return fallback;
            Sprite s = cycle[Mathf.Abs(step) % cycle.Length];
            return s != null ? s : fallback;
        }

        private Sprite PickStartupInbetween(MoveKind kind)
        {
            if (kind == MoveKind.Launcher || kind == MoveKind.SpecialAntiAir || kind == MoveKind.HyperLv3)
                return _bank.LaunchStart != null ? _bank.LaunchStart : _bank.Anticipation;
            if (kind == MoveKind.SpecialProjectile || kind == MoveKind.SpecialRush || kind == MoveKind.SpecialCommand || kind == MoveKind.HyperLv1A || kind == MoveKind.HyperLv1B)
                return _bank.SpecStart != null ? _bank.SpecStart : _bank.Anticipation;
            if (kind == MoveKind.Medium || kind == MoveKind.Heavy || kind == MoveKind.CrouchHeavy || kind == MoveKind.AirHeavy)
                return _bank.HeavyStart != null ? _bank.HeavyStart : _bank.Anticipation;
            return _bank.LightStart != null ? _bank.LightStart : _bank.Anticipation;
        }

        private Sprite PickRecoveryInbetween(MoveKind kind, bool firstStage)
        {
            if (kind == MoveKind.Launcher || kind == MoveKind.SpecialAntiAir || kind == MoveKind.HyperLv3)
                return firstStage ? (_bank.LaunchRec1 ?? _bank.Launcher) : (_bank.LaunchRec2 ?? _bank.Idle);
            if (kind == MoveKind.SpecialProjectile || kind == MoveKind.SpecialRush || kind == MoveKind.SpecialCommand || kind == MoveKind.HyperLv1A || kind == MoveKind.HyperLv1B)
                return firstStage ? (_bank.SpecRec1 ?? _bank.Special) : (_bank.SpecRec2 ?? _bank.Idle);
            if (kind == MoveKind.Medium || kind == MoveKind.Heavy || kind == MoveKind.CrouchHeavy || kind == MoveKind.AirHeavy)
                return firstStage ? (_bank.HeavyRec1 ?? _bank.AttackHeavy) : (_bank.HeavyRec2 ?? _bank.Idle);
            return firstStage ? (_bank.LightRec1 ?? _bank.AttackLight) : (_bank.LightRec2 ?? _bank.Idle);
        }

        private Sprite PickSmearSprite(MoveKind kind)
        {
            if (kind == MoveKind.Launcher || kind == MoveKind.SpecialAntiAir || kind == MoveKind.HyperLv3)
                return _bank.SmearLauncher != null ? _bank.SmearLauncher : _bank.Launcher;
            if (kind == MoveKind.SpecialProjectile || kind == MoveKind.SpecialRush || kind == MoveKind.SpecialCommand || kind == MoveKind.HyperLv1A || kind == MoveKind.HyperLv1B)
                return _bank.SmearSpecial != null ? _bank.SmearSpecial : _bank.Special;
            if (kind == MoveKind.Medium || kind == MoveKind.Heavy || kind == MoveKind.CrouchHeavy || kind == MoveKind.AirHeavy)
                return _bank.SmearHeavy != null ? _bank.SmearHeavy : _bank.AttackHeavy;
            return _bank.SmearLight != null ? _bank.SmearLight : _bank.AttackLight;
        }

        private Sprite PickStrikeSprite(MoveKind kind)
        {
            if (kind == MoveKind.Launcher || kind == MoveKind.SpecialAntiAir || kind == MoveKind.HyperLv3) return _bank.Launcher;
            if (kind == MoveKind.SpecialProjectile || kind == MoveKind.SpecialRush || kind == MoveKind.SpecialCommand || kind == MoveKind.HyperLv1A || kind == MoveKind.HyperLv1B) return _bank.Special;
            if (kind == MoveKind.Medium || kind == MoveKind.Heavy || kind == MoveKind.CrouchHeavy || kind == MoveKind.AirHeavy) return _bank.AttackHeavy;
            return _bank.AttackLight;
        }

        private void UpdateDebugBoxes(in FighterMemberState state, bool show)
        {
            if (!show)
            {
                if (_hurtboxCube != null) _hurtboxCube.SetActive(false);
                if (_hitboxCube != null) _hitboxCube.SetActive(false);
                return;
            }
            if (_hurtboxCube == null)
            {
                _hurtboxCube = CreateBox("HurtboxHD2D", new Color(0.12f, 0.96f, 0.36f, 0.25f));
                _hitboxCube = CreateBox("HitboxHD2D", new Color(1.00f, 0.14f, 0.14f, 0.40f));
            }
            PlaceBox(_hurtboxCube, state.GetWorldHurtbox());
            bool hitOn = false;
            if (state.ActionState == FighterActionState.Attack || state.ActionState == FighterActionState.AssistActive)
            {
                ref readonly var spec = ref FighterRosterCatalog.Get(state.CharacterId);
                if (spec.TryGetMove(state.ActiveMoveKind, out SimMoveSpec m) && m.IsActiveAt(state.StateFrame))
                {
                    FxRect loc = m.LocalHitbox;
                    FxRect wh = state.FacingSign >= 0
                        ? new FxRect(state.Position.X + loc.MinX, state.Position.Y + loc.MinY, state.Position.X + loc.MaxX, state.Position.Y + loc.MaxY)
                        : new FxRect(state.Position.X - loc.MaxX, state.Position.Y + loc.MinY, state.Position.X - loc.MinX, state.Position.Y + loc.MaxY);
                    PlaceBox(_hitboxCube, wh);
                    hitOn = true;
                }
            }
            _hitboxCube.SetActive(hitOn);
        }

        private GameObject CreateBox(string name, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            var r = go.GetComponent<Renderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = col;
            r.sharedMaterial = mat;
            go.SetActive(false);
            return go;
        }

        private static void PlaceBox(GameObject box, in FxRect r)
        {
            box.SetActive(true);
            float cx = (r.MinX.ToFloat() + r.MaxX.ToFloat()) * 0.5f;
            float cy = (r.MinY.ToFloat() + r.MaxY.ToFloat()) * 0.5f;
            box.transform.position = new Vector3(cx, cy, -0.15f);
            box.transform.rotation = Quaternion.identity;
            box.transform.localScale = new Vector3(Mathf.Max(0.1f, r.MaxX.ToFloat() - r.MinX.ToFloat()), Mathf.Max(0.1f, r.MaxY.ToFloat() - r.MinY.ToFloat()), 0.25f);
        }

        private static Sprite BuildShadowDisc(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float h = sz * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - h) / h, dy = (y - h) / h;
                    float a = Mathf.Clamp01(1f - (dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a * a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        }
    }
}
