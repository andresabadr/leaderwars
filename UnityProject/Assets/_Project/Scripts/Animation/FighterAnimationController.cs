using UnityEngine;
using Fighter.Core;
using Fighter.Simulation.Core;

namespace Fighter.Animation
{
    /// <summary>
    /// Fluid procedural + CurveTween keyframed animation controller for articulated 2.5D 3D fighter rigs.
    /// Delivers alive idle breathing, walk weight-shift, squash-and-stretch dashes, per-move attack
    /// choreography with limb ribbon trails, hitstop freeze, hit-reaction snap-back, and Training Hitbox visualization.
    /// </summary>
    public class FighterAnimationController : MonoBehaviour
    {
        public int CharacterId;
        public Color AccentColor = Color.yellow;

        private Transform _pelvis;
        private Transform _torso;
        private Transform _head;
        private Transform _shL, _armL;
        private Transform _shR, _armR;
        private Transform _legL, _shinL;
        private Transform _legR, _shinR;
        private Transform _prop;
        private TrailRenderer _trailL;
        private TrailRenderer _trailR;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private GameObject _hurtboxCube;
        private GameObject _hitboxCube;
        private float _showcaseTimer;
        private bool _showcaseMode;
        private bool _playEntrancePop;
        private float _entranceTimer;
        private Vector3 _baseScale = Vector3.one;

        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
        private static readonly int HitFlashColId = Shader.PropertyToID("_HitFlashColor");

        public void BindRig(
            Transform pelvis, Transform torso, Transform head,
            Transform shL, Transform armL, Transform shR, Transform armR,
            Transform legL, Transform shinL, Transform legR, Transform shinR,
            Transform prop, TrailRenderer trailL, TrailRenderer trailR, Renderer[] renderers)
        {
            _pelvis = pelvis;
            _torso = torso;
            _head = head;
            _shL = shL; _armL = armL;
            _shR = shR; _armR = armR;
            _legL = legL; _shinL = shinL;
            _legR = legR; _shinR = shinR;
            _prop = prop;
            _trailL = trailL;
            _trailR = trailR;
            _renderers = renderers;
            _mpb = new MaterialPropertyBlock();
            _baseScale = transform.localScale;
        }

        public void EnableShowcaseMode(bool enable, bool triggerEntrance = false)
        {
            _showcaseMode = enable;
            _showcaseTimer = 0f;
            if (triggerEntrance)
            {
                _playEntrancePop = true;
                _entranceTimer = 0f;
            }
        }

        public void EnsureDebugBoxes()
        {
            if (_hurtboxCube != null) return;
            _hurtboxCube = CreateTranslucentCube("Hurtbox3D", new Color(0.12f, 0.96f, 0.36f, 0.26f));
            _hitboxCube = CreateTranslucentCube("Hitbox3D", new Color(1.00f, 0.16f, 0.16f, 0.42f));
        }

        private GameObject CreateTranslucentCube(string name, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            var r = go.GetComponent<Renderer>();
            Shader sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            mat.color = col;
            r.sharedMaterial = mat;
            go.SetActive(false);
            return go;
        }

        private void Update()
        {
            if (!_showcaseMode || _pelvis == null) return;
            _showcaseTimer += Time.deltaTime;

            if (_playEntrancePop)
            {
                _entranceTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_entranceTimer / 0.52f);
                float ease = CurveTween.EaseOutBack(t, 1.9f);
                transform.localScale = Vector3.Lerp(_baseScale * 0.4f, _baseScale, ease);
                ApplyEntrancePose(t);
                if (t >= 1f) _playEntrancePop = false;
                return;
            }

            ApplyAliveIdlePose(_showcaseTimer, 1f);
        }

        public void SyncFromSim(in FighterMemberState state, bool factorViral, bool isHitstopFrozen, bool showHitboxes, bool visible = true)
        {
            _showcaseMode = false;
            gameObject.SetActive(visible);
            if (!visible || _pelvis == null) return;

            // Place on constrained 2.5D X/Y combat plane (Z = 0)
            float wx = state.Position.X.ToFloat();
            float wy = state.Position.Y.ToFloat();
            transform.position = new Vector3(wx, wy, 0f);

            // Smoothly orient fighter 3/4 toward opponent (+X = +82 deg Y, -X = -82 deg Y so face/chest read dynamically!)
            float targetYaw = state.FacingSign >= 0 ? 78f : -78f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, targetYaw, 0f), Time.deltaTime * 22f);

            // HitFlash shader impulse
            float flashVal = state.FlashFrames > 0 ? 0.85f : (factorViral ? 0.20f + 0.15f * Mathf.Sin(Time.time * 18f) : 0f);
            Color flashCol = state.FlashFrames > 0 ? Color.white : new Color(1f, 0.25f, 0.18f);
            ApplyShaderFlash(flashVal, flashCol);

            // Limb ribbon trails active during Attacks, Dashes, and Hypers!
            bool trailsOn = state.ActionState == FighterActionState.Attack ||
                            state.ActionState == FighterActionState.AssistActive ||
                            state.ActionState == FighterActionState.DashForward ||
                            factorViral;
            if (_trailL != null) _trailL.emitting = trailsOn;
            if (_trailR != null) _trailR.emitting = trailsOn;

            // Freeze procedural pose interpolation during Hitstop for genuine arcade impact feel!
            if (!isHitstopFrozen)
            {
                float t = state.StateFrame / 60f;
                switch (state.ActionState)
                {
                    case FighterActionState.WalkForward:
                        ApplyWalkPose(Time.time * 9.5f, true);
                        break;
                    case FighterActionState.WalkBack:
                        ApplyWalkPose(Time.time * 8.2f, false);
                        break;
                    case FighterActionState.Crouch:
                    case FighterActionState.GuardCrouch:
                        ApplyCrouchPose(state.ActionState == FighterActionState.GuardCrouch);
                        break;
                    case FighterActionState.GuardStand:
                    case FighterActionState.GuardAir:
                        ApplyGuardPose();
                        break;
                    case FighterActionState.DashForward:
                    case FighterActionState.DashBack:
                        ApplyDashPose(state.ActionState == FighterActionState.DashForward);
                        break;
                    case FighterActionState.Airborne:
                        ApplyAirPose(state.Velocity.Y.ToFloat());
                        break;
                    case FighterActionState.Attack:
                    case FighterActionState.AssistActive:
                        ApplyAttackChoreography(state.ActiveMoveKind, state.StateFrame);
                        break;
                    case FighterActionState.Hitstun:
                    case FighterActionState.GuardCrush:
                        ApplyHitReactionPose(t, false);
                        break;
                    case FighterActionState.Launched:
                    case FighterActionState.KO:
                        ApplyHitReactionPose(t, true);
                        break;
                    case FighterActionState.Victory:
                        ApplyVictoryPose(Time.time);
                        break;
                    default:
                        ApplyAliveIdlePose(Time.time, factorViral ? 1.35f : 1f);
                        break;
                }
            }

            // Optional 3D Hitbox / Hurtbox visualizer for Training Lab
            UpdateDebugBoxes(state, showHitboxes);
        }

        private void ApplyAliveIdlePose(float time, float tempo)
        {
            float breath = Mathf.Sin(time * 4.2f * tempo);
            float rhythm = Mathf.Sin(time * 8.4f * tempo);
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Time.deltaTime * 14f);

            _pelvis.localPosition = new Vector3(0f, 1.00f + breath * 0.035f, 0f);
            _pelvis.localRotation = Quaternion.Euler(0f, -12f + breath * 4f, 0f);

            _torso.localRotation = Quaternion.Euler(6f + breath * 3f, 8f, 0f);
            _torso.localScale = new Vector3(1f + breath * 0.025f, 1f + breath * 0.02f, 1f);
            _head.localRotation = Quaternion.Euler(-4f - breath * 2f, 6f, 0f);

            // Expressive arcade fighting guard stance
            _shL.localRotation = Quaternion.Euler(-58f + rhythm * 5f, 16f, -18f);
            _armL.localRotation = Quaternion.Euler(-76f - rhythm * 4f, 0f, 0f);
            _shR.localRotation = Quaternion.Euler(-48f - rhythm * 5f, -14f, 18f);
            _armR.localRotation = Quaternion.Euler(-88f + rhythm * 4f, 0f, 0f);

            _legL.localRotation = Quaternion.Euler(-16f - breath * 3f, 0f, -8f);
            _shinL.localRotation = Quaternion.Euler(22f + breath * 4f, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(14f + breath * 3f, 0f, 8f);
            _shinR.localRotation = Quaternion.Euler(16f + breath * 3f, 0f, 0f);

            if (_prop != null)
                _prop.localRotation = Quaternion.Euler(Mathf.Sin(time * 3.5f) * 8f, Mathf.Cos(time * 2.4f) * 10f, 0f);
        }

        private void ApplyWalkPose(float phase, bool forward)
        {
            float s = Mathf.Sin(phase);
            float c = Mathf.Cos(phase);
            float lean = forward ? 14f : -10f;
            _pelvis.localPosition = new Vector3(0f, 0.98f + Mathf.Abs(c) * 0.06f, 0f);
            _pelvis.localRotation = Quaternion.Euler(0f, s * 10f, 0f);
            _torso.localRotation = Quaternion.Euler(lean, -s * 8f, 0f);
            _head.localRotation = Quaternion.Euler(-lean * 0.6f, 0f, 0f);

            _legL.localRotation = Quaternion.Euler(s * 34f, 0f, 0f);
            _shinL.localRotation = Quaternion.Euler(Mathf.Max(0f, -s * 42f) + 10f, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-s * 34f, 0f, 0f);
            _shinR.localRotation = Quaternion.Euler(Mathf.Max(0f, s * 42f) + 10f, 0f, 0f);

            float guardLift = forward ? -55f : -75f;
            _shL.localRotation = Quaternion.Euler(guardLift - s * 16f, 12f, -12f);
            _armL.localRotation = Quaternion.Euler(-78f, 0f, 0f);
            _shR.localRotation = Quaternion.Euler(guardLift + s * 16f, -12f, 12f);
            _armR.localRotation = Quaternion.Euler(-85f, 0f, 0f);
        }

        private void ApplyCrouchPose(bool guarding)
        {
            _pelvis.localPosition = new Vector3(0f, 0.68f, 0f);
            _torso.localRotation = Quaternion.Euler(guarding ? 22f : 18f, 0f, 0f);
            _legL.localRotation = Quaternion.Euler(-58f, 0f, -10f);
            _shinL.localRotation = Quaternion.Euler(84f, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-52f, 0f, 10f);
            _shinR.localRotation = Quaternion.Euler(78f, 0f, 0f);
            _shL.localRotation = Quaternion.Euler(-78f, 22f, -10f);
            _armL.localRotation = Quaternion.Euler(-96f, 0f, 0f);
            _shR.localRotation = Quaternion.Euler(-74f, -22f, 10f);
            _armR.localRotation = Quaternion.Euler(-96f, 0f, 0f);
        }

        private void ApplyGuardPose()
        {
            _pelvis.localPosition = new Vector3(0f, 0.94f, 0f);
            _torso.localRotation = Quaternion.Euler(-10f, -16f, 0f);
            _shL.localRotation = Quaternion.Euler(-88f, 34f, -8f);
            _armL.localRotation = Quaternion.Euler(-102f, 0f, 0f);
            _shR.localRotation = Quaternion.Euler(-84f, -34f, 8f);
            _armR.localRotation = Quaternion.Euler(-102f, 0f, 0f);
        }

        private void ApplyDashPose(bool forward)
        {
            // Squash & stretch velocity deformation
            transform.localScale = new Vector3(_baseScale.x * 0.92f, _baseScale.y * 0.94f, _baseScale.z * 1.14f);
            _pelvis.localPosition = new Vector3(0f, 0.90f, 0f);
            _torso.localRotation = Quaternion.Euler(forward ? 34f : -26f, 0f, 0f);
            _shL.localRotation = Quaternion.Euler(forward ? 28f : -60f, 0f, -16f);
            _shR.localRotation = Quaternion.Euler(forward ? 32f : -55f, 0f, 16f);
            _legL.localRotation = Quaternion.Euler(forward ? -42f : 32f, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(forward ? 44f : -28f, 0f, 0f);
        }

        private void ApplyAirPose(float velY)
        {
            bool rising = velY > 0.05f;
            _pelvis.localPosition = new Vector3(0f, 1.04f, 0f);
            _torso.localRotation = Quaternion.Euler(rising ? -8f : 16f, 0f, 0f);
            _legL.localRotation = Quaternion.Euler(rising ? -52f : -24f, 0f, -8f);
            _shinL.localRotation = Quaternion.Euler(rising ? 72f : 40f, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(rising ? -28f : -46f, 0f, 8f);
            _shinR.localRotation = Quaternion.Euler(rising ? 45f : 65f, 0f, 0f);
            _shL.localRotation = Quaternion.Euler(-65f, 15f, -20f);
            _shR.localRotation = Quaternion.Euler(-65f, -15f, 20f);
        }

        private void ApplyAttackChoreography(MoveKind kind, int frame)
        {
            ref readonly var spec = ref FighterRosterCatalog.Get(CharacterId);
            float total = spec.TryGetMove(kind, out SimMoveSpec m) ? Mathf.Max(8f, m.TotalFrames) : 16f;
            float norm = Mathf.Clamp01(frame / total);
            // Fast EaseOutExpo snap into strike, smooth hermite recovery
            float strike = norm < 0.45f ? CurveTween.EaseOutExpo(norm / 0.45f) : (1f - CurveTween.SmoothHermite((norm - 0.45f) / 0.55f));

            // Squash & stretch punch pop on active strike
            float pop = 1f + strike * 0.09f;
            transform.localScale = new Vector3(_baseScale.x * (2f - pop), _baseScale.y * pop, _baseScale.z * pop);

            if (kind == MoveKind.Launcher || kind == MoveKind.SpecialAntiAir || kind == MoveKind.HyperLv3)
            {
                // Rising Uppercut / Launcher arc!
                _pelvis.localPosition = new Vector3(0f, 0.96f + strike * 0.28f, 0f);
                _torso.localRotation = Quaternion.Euler(-18f * strike, 32f * strike, 0f);
                _shR.localRotation = Quaternion.Euler(Mathf.Lerp(-30f, -162f, strike), -10f, 15f);
                _armR.localRotation = Quaternion.Euler(Mathf.Lerp(-90f, -12f, strike), 0f, 0f);
                _shL.localRotation = Quaternion.Euler(24f * strike, 0f, -24f);
            }
            else if (kind == MoveKind.Medium || kind == MoveKind.Heavy || kind == MoveKind.CrouchHeavy)
            {
                // High-impact spinning kick / heavy cleave
                _pelvis.localPosition = new Vector3(0f, 0.98f, strike * 0.22f);
                _torso.localRotation = Quaternion.Euler(14f * strike, -48f * strike, 0f);
                _legR.localRotation = Quaternion.Euler(Mathf.Lerp(10f, -96f, strike), 0f, 12f);
                _shinR.localRotation = Quaternion.Euler(Mathf.Lerp(30f, 5f, strike), 0f, 0f);
                _shR.localRotation = Quaternion.Euler(Mathf.Lerp(-40f, -95f, strike), -22f, 22f);
                _armR.localRotation = Quaternion.Euler(Mathf.Lerp(-80f, -10f, strike), 0f, 0f);
            }
            else if (kind == MoveKind.SpecialProjectile || kind == MoveKind.HyperLv1A)
            {
                // Dramatic two-handed / pointing energy blast cast!
                _pelvis.localPosition = new Vector3(0f, 0.92f, strike * 0.18f);
                _torso.localRotation = Quaternion.Euler(18f * strike, 20f * strike, 0f);
                _shL.localRotation = Quaternion.Euler(-90f * strike, 8f, -6f);
                _armL.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                _shR.localRotation = Quaternion.Euler(-92f * strike, -8f, 6f);
                _armR.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            }
            else
            {
                // Lightning fast Light Jab / Palm Strike
                _pelvis.localPosition = new Vector3(0f, 1.00f, strike * 0.14f);
                _torso.localRotation = Quaternion.Euler(10f * strike, 26f * strike, 0f);
                _shL.localRotation = Quaternion.Euler(Mathf.Lerp(-55f, -94f, strike), 10f, -8f);
                _armL.localRotation = Quaternion.Euler(Mathf.Lerp(-85f, -6f, strike), 0f, 0f);
            }
        }

        private void ApplyHitReactionPose(float t, bool airborneTumble)
        {
            float snap = CurveTween.EaseOutExpo(Mathf.Clamp01(t * 4f));
            transform.localScale = new Vector3(_baseScale.x * 1.12f, _baseScale.y * 0.88f, _baseScale.z);
            if (airborneTumble)
            {
                _pelvis.localPosition = new Vector3(0f, 1.05f, 0f);
                _pelvis.localRotation = Quaternion.Euler(-48f - t * 240f, 0f, 0f);
            }
            else
            {
                _pelvis.localPosition = new Vector3(0f, 0.96f, -0.14f * snap);
                _pelvis.localRotation = Quaternion.identity;
                _torso.localRotation = Quaternion.Euler(-34f * snap, 0f, 0f);
                _head.localRotation = Quaternion.Euler(-28f * snap, 0f, 0f);
            }
            _shL.localRotation = Quaternion.Euler(-20f, -25f, -45f);
            _shR.localRotation = Quaternion.Euler(-20f, 25f, 45f);
        }

        private void ApplyEntrancePose(float t)
        {
            float e = CurveTween.EaseOutBack(t, 1.6f);
            _pelvis.localPosition = new Vector3(0f, 0.98f + (1f - e) * 0.45f, 0f);
            _torso.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-35f, 8f, e), 0f);
            _shR.localRotation = Quaternion.Euler(Mathf.Lerp(-155f, -52f, e), -10f, 20f);
            _armR.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            _shL.localRotation = Quaternion.Euler(-60f, 14f, -18f);
        }

        private void ApplyVictoryPose(float time)
        {
            float pulse = Mathf.Sin(time * 5f);
            _pelvis.localPosition = new Vector3(0f, 1.04f, 0f);
            _pelvis.localRotation = Quaternion.Euler(0f, 0f, 0f);
            _torso.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            _shR.localRotation = Quaternion.Euler(-158f + pulse * 6f, 0f, 18f);
            _armR.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            _shL.localRotation = Quaternion.Euler(-24f, 25f, -35f);
            _armL.localRotation = Quaternion.Euler(-75f, 0f, 0f);
        }

        private void ApplyShaderFlash(float amount, Color col)
        {
            if (_renderers == null) return;
            _mpb.SetFloat(HitFlashId, amount);
            _mpb.SetColor(HitFlashColId, col);
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_mpb);
        }

        private void UpdateDebugBoxes(in FighterMemberState state, bool show)
        {
            if (!show)
            {
                if (_hurtboxCube != null) _hurtboxCube.SetActive(false);
                if (_hitboxCube != null) _hitboxCube.SetActive(false);
                return;
            }

            EnsureDebugBoxes();
            FxRect hurt = state.GetWorldHurtbox();
            PlaceBox(_hurtboxCube, hurt);

            bool hitActive = false;
            if (state.ActionState == FighterActionState.Attack || state.ActionState == FighterActionState.AssistActive)
            {
                ref readonly var spec = ref FighterRosterCatalog.Get(state.CharacterId);
                if (spec.TryGetMove(state.ActiveMoveKind, out SimMoveSpec move) && move.IsActiveAt(state.StateFrame))
                {
                    FxRect loc = move.LocalHitbox;
                    FxRect worldHit = state.FacingSign >= 0
                        ? new FxRect(state.Position.X + loc.MinX, state.Position.Y + loc.MinY, state.Position.X + loc.MaxX, state.Position.Y + loc.MaxY)
                        : new FxRect(state.Position.X - loc.MaxX, state.Position.Y + loc.MinY, state.Position.X - loc.MinX, state.Position.Y + loc.MaxY);
                    PlaceBox(_hitboxCube, worldHit);
                    hitActive = true;
                }
            }
            _hitboxCube.SetActive(hitActive);
        }

        private static void PlaceBox(GameObject cube, in FxRect rect)
        {
            cube.SetActive(true);
            float cx = (rect.MinX.ToFloat() + rect.MaxX.ToFloat()) * 0.5f;
            float cy = (rect.MinY.ToFloat() + rect.MaxY.ToFloat()) * 0.5f;
            float w = Mathf.Max(0.1f, rect.MaxX.ToFloat() - rect.MinX.ToFloat());
            float h = Mathf.Max(0.1f, rect.MaxY.ToFloat() - rect.MinY.ToFloat());
            cube.transform.position = new Vector3(cx, cy, 0f);
            cube.transform.rotation = Quaternion.identity;
            cube.transform.localScale = new Vector3(w, h, 0.9f);
        }
    }
}
